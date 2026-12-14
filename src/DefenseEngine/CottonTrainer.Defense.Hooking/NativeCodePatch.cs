using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Threading;

namespace CottonTrainer.Defense.Hooking;

public sealed class NativeCodePatch
{
	private readonly WindowsHookMemory _memory;

	private readonly ulong _address;

	private readonly byte[] _expected;

	private readonly byte[]? _fixedReplacement;

	private readonly Func<ulong, ulong, ulong, byte[]>? _build;

	private readonly bool _callSite;

	private byte[]? _replacement;

	private ulong _remote;

	private bool _needsRestore;

	public bool Installed { get; private set; }

	public bool RetainedMemory
	{
		get
		{
			if (_remote != 0L)
			{
				return !Installed;
			}
			return false;
		}
	}

	internal (ulong Start, ulong End)? AllocationRange
	{
		get
		{
			if (_remote != 0L)
			{
				return (_remote, _remote + 8192);
			}
			return null;
		}
	}

	public NativeCodePatch(WindowsHookMemory memory, ulong address, byte[] expected, byte[] replacement)
	{
		if (expected.Length != replacement.Length || expected.Length == 0)
		{
			throw new ArgumentException("Patch lengths differ");
		}
		_memory = memory;
		_address = address;
		_expected = expected.ToArray();
		_fixedReplacement = replacement.ToArray();
	}

	public NativeCodePatch(WindowsHookMemory memory, ulong address, byte[] expected, Func<ulong, ulong, ulong, byte[]> build, bool callSite = false)
	{
		if (expected.Length < 5)
		{
			throw new ArgumentException("Inline patch needs at least 5 complete instruction bytes");
		}
		_memory = memory;
		_address = address;
		_expected = expected.ToArray();
		_build = build;
		_callSite = callSite;
	}

	public void Install(float parameter = 1f)
	{
		if (Installed)
		{
			SetParameter(parameter);
			return;
		}
		if (_needsRestore)
		{
			throw new InvalidOperationException("旧补丁尚未恢复，先停止连接再重试");
		}
		Check(_expected);
		try
		{
			if (_build != null)
			{
				if (_remote == 0L)
				{
					_remote = _memory.AllocateNear(_address, 8192);
					byte[] array = _build(_remote, _remote + 4096, _address + (ulong)_expected.Length);
					if (array.Length > 4096)
					{
						throw new InvalidOperationException("Feature stub exceeds its executable page");
					}
					_memory.WriteExact(_remote, array);
					if (!((ReadOnlySpan<byte>)_memory.ReadExact(_remote, array.Length).AsSpan()).SequenceEqual((ReadOnlySpan<byte>)array))
					{
						throw new IOException("辅助功能代码回读不一致");
					}
					_memory.MakeExecutable(_remote, 4096);
				}
				SetParameter(parameter);
				_replacement = Enumerable.Repeat((byte)144, _expected.Length).ToArray();
				int num = (_callSite ? (_expected.Length - 5) : 0);
				byte[] array2 = Jump(_address + (ulong)num, _remote);
				if (_callSite)
				{
					array2[0] = 232;
				}
				array2.CopyTo(_replacement, num);
			}
			else
			{
				_replacement = _fixedReplacement;
			}
			using (Quiesce(new(ulong, ulong)[1] { (_address, _address + (ulong)_expected.Length) }, full: false) ?? throw new IOException("功能调用点暂时繁忙，请重试"))
			{
				Check(_expected);
				_needsRestore = true;
				_memory.WriteCodeExact(_address, _replacement);
				Check(_replacement);
				Installed = true;
			}
		}
		catch (Exception ex)
		{
			try
			{
				Restore(allowPartialOwnWrite: true);
			}
			catch (Exception ex2)
			{
				throw new AggregateException("功能安装失败且恢复未完成，已保留调用代码", ex, ex2);
			}
			throw;
		}
	}

	public void SetParameter(float parameter)
	{
		if (!float.IsFinite(parameter))
		{
			throw new ArgumentOutOfRangeException("parameter");
		}
		if (_remote != 0L)
		{
			_memory.WriteExact(_remote + 4096, BitConverter.GetBytes(parameter));
		}
	}

	internal byte[] ReadDiagnosticData(int offset, int length)
	{
		if (offset < 4 || length < 0 || offset + length > 4096)
		{
			throw new ArgumentOutOfRangeException("offset");
		}
		ulong remote = _remote;
		if (remote == 0L || !Installed)
		{
			return new byte[length];
		}
		try
		{
			return _memory.ReadExact(remote + 4096 + (uint)offset, length);
		}
		catch when (_remote != remote || !Installed)
		{
			return new byte[length];
		}
	}

	public void Restore(bool allowPartialOwnWrite = false, bool releaseAllocation = true)
	{
		if (!_memory.IsAlive)
		{
			_needsRestore = false;
			_remote = 0uL;
			Installed = false;
			return;
		}
		if (_needsRestore)
		{
			using (Quiesce(new(ulong, ulong)[1] { (_address, _address + (ulong)_expected.Length) }, full: false) ?? throw new IOException("功能调用点尚未进入恢复窗口"))
			{
				byte[] array = _memory.ReadExact(_address, _expected.Length);
				if (!((ReadOnlySpan<byte>)array.AsSpan()).SequenceEqual((ReadOnlySpan<byte>)_expected))
				{
					if (!allowPartialOwnWrite && !((ReadOnlySpan<byte>)array.AsSpan()).SequenceEqual((ReadOnlySpan<byte>)_replacement))
					{
						throw new IOException($"功能补丁被其他写入改变，保留现场：0x{_address:X}");
					}
					_memory.WriteCodeExact(_address, _expected);
					Check(_expected);
				}
				_needsRestore = false;
				Installed = false;
			}
		}
		if (!(_remote != 0 && releaseAllocation))
		{
			return;
		}
		using IDisposable disposable = Quiesce(new(ulong, ulong)[1] { (_remote, _remote + 8192) }, full: true);
		if (disposable != null)
		{
			_memory.Free(_remote);
			_remote = 0uL;
		}
	}

	private void Check(byte[] expected)
	{
		if (!((ReadOnlySpan<byte>)_memory.ReadExact(_address, expected.Length).AsSpan()).SequenceEqual((ReadOnlySpan<byte>)expected))
		{
			throw new IOException($"功能特征不匹配：0x{_address:X}");
		}
	}

	private IDisposable? Quiesce((ulong Start, ulong End)[] ranges, bool full)
	{
		for (int i = 0; i < 8; i++)
		{
			IDisposable disposable = _memory.TryQuiesce(ranges, full);
			if (disposable != null)
			{
				return disposable;
			}
			Thread.Sleep(5);
		}
		return null;
	}

	internal static byte[] Jump(ulong origin, ulong target)
	{
		byte[] obj = new byte[5] { 233, 0, 0, 0, 0 };
		long num = (long)(target - origin - 5);
		if (num < int.MinValue || num > int.MaxValue)
		{
			throw new IOException($"Hook relay is outside rel32 range: origin=0x{origin:X}, target=0x{target:X}");
		}
		BinaryPrimitives.WriteInt32LittleEndian(obj.AsSpan(1), (int)num);
		return obj;
	}
}
