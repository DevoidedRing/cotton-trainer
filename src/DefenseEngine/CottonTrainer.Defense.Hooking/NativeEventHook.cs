using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace CottonTrainer.Defense.Hooking;

public sealed class NativeEventHook : IDisposable
{
	private sealed record InstalledSite(HookCallSite Definition, ulong Address, ulong StubAddress, int StubLength, byte[] Redirect);

	private readonly WindowsHookMemory _memory;

	private readonly ulong _moduleBase;

	private readonly HookCallSite[] _sites;

	private readonly List<InstalledSite> _prepared = new List<InstalledSite>();

	private readonly HashSet<ulong> _attemptedWrites = new HashSet<ulong>();

	private ulong _ring;

	private ulong _lastRead;

	private bool _entriesRestored = true;

	private bool _disposed;

	private ulong _overruns;

	public bool IsInstalled { get; private set; }

	public bool RetainedMemory { get; private set; }

	public ulong DroppedEvents => _overruns + ((_ring == 0L || !_memory.IsAlive) ? 0 : U64(_memory.ReadExact(_ring + 16, 8)));

	public NativeEventHook(WindowsHookMemory memory, ulong moduleBase, IReadOnlyList<HookCallSite> sites)
	{
		_memory = memory;
		_moduleBase = moduleBase;
		_sites = sites.Select((HookCallSite s) => s with
		{
			ExpectedBytes = s.ExpectedBytes.ToArray()
		}).ToArray();
		if (_sites.Length == 0 || _sites.Select((HookCallSite s) => s.SiteRva).Distinct().Count() != _sites.Length)
		{
			throw new ArgumentException("Hook 调用点必须非空且不能重复");
		}
	}

	public void SetEnabled(bool enabled)
	{
		if (_ring != 0L && _memory.IsAlive)
		{
			_memory.WriteExact(_ring, BitConverter.GetBytes(enabled ? 1 : 0));
		}
	}

	public void Install()
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		if (IsInstalled)
		{
			return;
		}
		if (_ring != 0L)
		{
			throw new InvalidOperationException("旧 Hook 尚未完全回收");
		}
		ValidateOriginals();
		checked
		{
			try
			{
				_ring = _memory.AllocateNear(_moduleBase, 16448);
				_memory.WriteExact(_ring, new byte[16448]);
				HookCallSite[] sites = _sites;
				foreach (HookCallSite hookCallSite in sites)
				{
					ulong num = _moduleBase + hookCallSite.SiteRva;
					byte[] array = NativeEventStub.Build(_ring, _moduleBase + hookCallSite.TargetRva, hookCallSite.Kind);
					ulong num2 = _memory.AllocateNear(num, array.Length);
					InstalledSite item = new InstalledSite(hookCallSite, num, num2, array.Length, Redirect(num, num2, hookCallSite.IsCall));
					_prepared.Add(item);
					_memory.WriteExact(num2, array);
					if (!((ReadOnlySpan<byte>)_memory.ReadExact(num2, array.Length).AsSpan()).SequenceEqual((ReadOnlySpan<byte>)array))
					{
						throw new IOException("Hook 代码回读不一致");
					}
					_memory.MakeExecutable(num2, array.Length);
				}
				using (Quiesce(SiteRanges(), full: false) ?? throw new InvalidOperationException("暂时无法暂停调用点以安装 Hook"))
				{
					ValidateOriginals();
					foreach (InstalledSite item2 in _prepared)
					{
						_entriesRestored = false;
						_attemptedWrites.Add(item2.Address);
						_memory.WriteCodeExact(item2.Address, item2.Redirect);
						if (!((ReadOnlySpan<byte>)_memory.ReadExact(item2.Address, 5).AsSpan()).SequenceEqual((ReadOnlySpan<byte>)item2.Redirect))
						{
							throw new IOException("Hook 调用点回读不一致");
						}
					}
				}
				SetEnabled(enabled: true);
				IsInstalled = true;
				RetainedMemory = false;
			}
			catch (Exception ex)
			{
				try
				{
					SetEnabled(enabled: false);
					if (!_entriesRestored)
					{
						RestoreEntries(allowOwnPartialWrite: true);
					}
					if (_entriesRestored && _attemptedWrites.Count == 0)
					{
						FreePrepared();
					}
					else
					{
						TryReleaseRestored();
					}
				}
				catch (Exception ex2)
				{
					RetainedMemory = _ring != 0;
					throw new AggregateException("Hook 安装失败且回退未完成；保留远程代码以避免悬空跳转", ex, ex2);
				}
				throw;
			}
		}
	}

	public IReadOnlyList<NativeHookEvent> ReadEvents()
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		if (_ring == 0L || !_memory.IsAlive)
		{
			return Array.Empty<NativeHookEvent>();
		}
		ulong num = U64(_memory.ReadExact(_ring + 8, 8));
		if (num < _lastRead)
		{
			throw new IOException("Hook 事件序号回退");
		}
		if (num == _lastRead)
		{
			return Array.Empty<NativeHookEvent>();
		}
		ulong num2 = _lastRead + 1;
		if (num - _lastRead > 256)
		{
			ulong num3 = num - 256 + 1;
			_overruns += num3 - num2;
			num2 = num3;
		}
		byte[] array = _memory.ReadExact(_ring + 64, 16384);
		List<NativeHookEvent> list = new List<NativeHookEvent>();
		for (ulong num4 = num2; num4 <= num; num4++)
		{
			int num5 = (int)((num4 - 1) & 0xFF);
			Span<byte> span = array.AsSpan(num5 * 64, 64);
			ulong address = _ring + 64 + (ulong)(num5 * 64);
			if (U64(span) != num4 || U64(_memory.ReadExact(address, 8)) != num4)
			{
				_overruns++;
				continue;
			}
			ulong num6 = U64(span.Slice(8));
			bool flag = ((num6 < 1 || num6 > 3) ? true : false);
			if (!flag && U64(span.Slice(56)) != 0L)
			{
				list.Add(new NativeHookEvent(num4, (NativeEventKind)num6, U64(span.Slice(16)), U64(span.Slice(24)), U64(span.Slice(32)), U64(span.Slice(40)), U64(span.Slice(48)), U64(span.Slice(56))));
			}
		}
		_lastRead = num;
		return list;
	}

	public void Detach()
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		if (_ring == 0L)
		{
			return;
		}
		if (!_memory.IsAlive)
		{
			_prepared.Clear();
			_ring = 0uL;
			_entriesRestored = true;
			IsInstalled = false;
			RetainedMemory = false;
			return;
		}
		SetEnabled(enabled: false);
		if (!_entriesRestored)
		{
			RestoreEntries(allowOwnPartialWrite: false);
		}
		IsInstalled = false;
		TryReleaseRestored();
	}

	private void RestoreEntries(bool allowOwnPartialWrite)
	{
		using (Quiesce(SiteRanges(), full: false) ?? throw new InvalidOperationException("调用点暂未进入安全恢复窗口"))
		{
			foreach (InstalledSite item in _prepared)
			{
				byte[] array = _memory.ReadExact(item.Address, 5);
				if (!((ReadOnlySpan<byte>)array.AsSpan()).SequenceEqual((ReadOnlySpan<byte>)item.Definition.ExpectedBytes))
				{
					if (!((ReadOnlySpan<byte>)array.AsSpan()).SequenceEqual((ReadOnlySpan<byte>)item.Redirect) && (!allowOwnPartialWrite || !_attemptedWrites.Contains(item.Address)))
					{
						throw new IOException($"调用点已被其他写入改变，保留 Hook 内存：0x{item.Address:X}");
					}
					_memory.WriteCodeExact(item.Address, item.Definition.ExpectedBytes);
					if (!((ReadOnlySpan<byte>)_memory.ReadExact(item.Address, 5).AsSpan()).SequenceEqual((ReadOnlySpan<byte>)item.Definition.ExpectedBytes))
					{
						throw new IOException($"调用点原字节恢复未确认：0x{item.Address:X}");
					}
				}
			}
			_entriesRestored = true;
		}
	}

	private void TryReleaseRestored()
	{
		if (!_entriesRestored)
		{
			RetainedMemory = true;
			return;
		}
		(ulong, ulong)[] ranges = _prepared.Select((InstalledSite p) => (StubAddress: p.StubAddress, p.StubAddress + (ulong)p.StubLength)).Append((_ring, _ring + 16448)).ToArray();
		using IDisposable disposable = Quiesce(ranges, full: true);
		if (disposable == null)
		{
			RetainedMemory = true;
			return;
		}
		FreePrepared();
		RetainedMemory = false;
	}

	private void FreePrepared()
	{
		if (!_entriesRestored)
		{
			throw new InvalidOperationException("原始调用点未恢复，禁止释放代码");
		}
		for (int num = _prepared.Count - 1; num >= 0; num--)
		{
			_memory.Free(_prepared[num].StubAddress);
			_prepared.RemoveAt(num);
		}
		if (_ring != 0L)
		{
			_memory.Free(_ring);
			_ring = 0uL;
		}
	}

	private void ValidateOriginals()
	{
		HookCallSite[] sites = _sites;
		checked
		{
			foreach (HookCallSite hookCallSite in sites)
			{
				byte[] expectedBytes = hookCallSite.ExpectedBytes;
				if (expectedBytes.Length != 5 || expectedBytes[0] != (hookCallSite.IsCall ? 232 : 233))
				{
					throw new ArgumentException("需要完整五字节 CALL/JMP 特征");
				}
				ulong num = _moduleBase + hookCallSite.SiteRva;
				if (!((ReadOnlySpan<byte>)_memory.ReadExact(num, 5).AsSpan()).SequenceEqual((ReadOnlySpan<byte>)expectedBytes))
				{
					throw new IOException($"调用点特征不匹配：0x{num:X}");
				}
				if ((ulong)((long)num + 5 + BinaryPrimitives.ReadInt32LittleEndian(expectedBytes.AsSpan(1))) != _moduleBase + hookCallSite.TargetRva)
				{
					throw new IOException("调用点目标与当前构建不符");
				}
			}
		}
	}

	private (ulong Start, ulong End)[] SiteRanges()
	{
		return _prepared.Select((InstalledSite p) => (Address: p.Address, p.Address + 5)).ToArray();
	}

	private IDisposable? Quiesce(IReadOnlyList<(ulong Start, ulong End)> ranges, bool full)
	{
		for (int i = 0; i < 6; i++)
		{
			IDisposable disposable = _memory.TryQuiesce(ranges, full);
			if (disposable != null)
			{
				return disposable;
			}
			if (i != 5)
			{
				Thread.Sleep(5);
			}
		}
		return null;
	}

	private static ulong U64(ReadOnlySpan<byte> data)
	{
		return BinaryPrimitives.ReadUInt64LittleEndian(data);
	}

	private static byte[] Redirect(ulong source, ulong destination, bool call)
	{
		byte[] obj = new byte[5]
		{
			(byte)(call ? 232 : 233),
			0,
			0,
			0,
			0
		};
		BinaryPrimitives.WriteInt32LittleEndian(obj.AsSpan(1), checked((int)((long)destination - (long)source - 5)));
		return obj;
	}

	public void Dispose()
	{
		if (!_disposed)
		{
			Detach();
			_disposed = true;
		}
	}
}
