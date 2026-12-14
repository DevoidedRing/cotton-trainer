using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace CottonTrainer.Defense.Hooking;

public sealed class WindowsHookMemory : IGameMemoryReader, IDisposable
{
	private sealed class Quiescence : IDisposable
	{
		private readonly List<SuspendedThread> _003Cthreads_003EP;

		private WindowsHookMemory? _owner;

		public Quiescence(WindowsHookMemory owner, List<SuspendedThread> threads)
		{
			_003Cthreads_003EP = threads;
			_owner = owner;
		}

		public void Dispose()
		{
			WindowsHookMemory owner = _owner;
			if (owner != null)
			{
				owner.ResumeAll(_003Cthreads_003EP);
				Interlocked.Exchange(ref _owner, null);
			}
		}
	}

	private readonly record struct HazardRange(ulong Start, ulong End);

	private sealed record SuspendedThread(uint Id, SafeThreadHandle Handle);

	internal readonly record struct ThreadSuspendAttempt(uint PreviousSuspendCount, int ErrorCode);

	[StructLayout(LayoutKind.Explicit, Size = 1232)]
	private struct X64Context
	{
		public const int SizeBytes = 1232;

		[FieldOffset(48)]
		public uint ContextFlags;

		[FieldOffset(120)]
		public ulong Rax;

		[FieldOffset(128)]
		public ulong Rcx;

		[FieldOffset(136)]
		public ulong Rdx;

		[FieldOffset(144)]
		public ulong Rbx;

		[FieldOffset(152)]
		public ulong Rsp;

		[FieldOffset(160)]
		public ulong Rbp;

		[FieldOffset(168)]
		public ulong Rsi;

		[FieldOffset(176)]
		public ulong Rdi;

		[FieldOffset(184)]
		public ulong R8;

		[FieldOffset(192)]
		public ulong R9;

		[FieldOffset(200)]
		public ulong R10;

		[FieldOffset(208)]
		public ulong R11;

		[FieldOffset(216)]
		public ulong R12;

		[FieldOffset(224)]
		public ulong R13;

		[FieldOffset(232)]
		public ulong R14;

		[FieldOffset(240)]
		public ulong R15;

		[FieldOffset(248)]
		public ulong Rip;

		public readonly IEnumerable<ulong> Registers()
		{
			return new _003C_003Ez__ReadOnlyArray<ulong>(new ulong[17]
			{
				Rax, Rcx, Rdx, Rbx, Rsp, Rbp, Rsi, Rdi, R8, R9,
				R10, R11, R12, R13, R14, R15, Rip
			});
		}
	}

	private struct MemoryBasicInformation
	{
		public nint BaseAddress;

		public nint AllocationBase;

		public uint AllocationProtect;

		public uint __pad1;

		public nuint RegionSize;

		public uint State;

		public uint Protect;

		public uint Type;
	}

	private sealed class SafeThreadHandle : SafeHandleZeroOrMinusOneIsInvalid
	{
		private SafeThreadHandle()
			: base(ownsHandle: true)
		{
		}

		protected override bool ReleaseHandle()
		{
			return CloseHandle(handle);
		}
	}

	private const uint ProcessVmOperation = 8u;

	private const uint ProcessCreateThread = 2u;

	private const uint ProcessQueryInformation = 1024u;

	private const uint ProcessVmRead = 16u;

	private const uint ProcessVmWrite = 32u;

	private const uint ProcessQueryLimitedInformation = 4096u;

	private const uint ThreadSuspendResume = 2u;

	private const uint ThreadGetContext = 8u;

	private const uint ThreadQueryInformation = 64u;

	private const uint StillActive = 259u;

	private const uint MemCommit = 4096u;

	private const uint MemReserve = 8192u;

	private const uint MemRelease = 32768u;

	private const uint PageReadWrite = 4u;

	private const uint PageExecuteRead = 32u;

	private const uint PageExecuteReadWrite = 64u;

	private const uint ContextControlAndInteger = 1048579u;

	private const ulong MaximumUserModeAddress = 140737488355327uL;

	internal const ulong SafeRel32AllocationRadius = 2147418112uL;

	private const ulong AllocationGranularity = 65536uL;

	private const int MaximumEnumerationPasses = 8;

	private const int StackProbeBytes = 1024;

	private readonly SafeProcessHandle _process;

	private readonly DateTime _expectedStartUtc;

	private readonly Func<Process, IEnumerable<uint>>? _threadSnapshot;

	private readonly Action<uint>? _beforeSuspend;

	private readonly Func<uint, ThreadSuspendAttempt?>? _suspendThreadOverride;

	private readonly object _gate = new object();

	private readonly Dictionary<ulong, nuint> _allocations = new Dictionary<ulong, nuint>();

	private readonly List<SuspendedThread> _pendingSuspensions = new List<SuspendedThread>();

	private bool _disposed;

	public int ProcessId { get; }

	public string? LastQuiescenceFailure { get; private set; }

	internal SafeProcessHandle ProcessHandle => _process;

	public bool IsAlive
	{
		get
		{
			if (!_disposed && !_process.IsClosed && GetExitCodeProcess(_process, out var code))
			{
				return code == 259;
			}
			return false;
		}
	}

	public WindowsHookMemory(int processId, DateTime expectedStartUtc)
		: this(processId, expectedStartUtc, null)
	{
	}

	internal WindowsHookMemory(int processId, DateTime expectedStartUtc, Func<Process, IEnumerable<uint>>? threadSnapshot, Action<uint>? beforeSuspend = null, Func<uint, ThreadSuspendAttempt?>? suspendThreadOverride = null)
	{
		_threadSnapshot = threadSnapshot;
		_beforeSuspend = beforeSuspend;
		_suspendThreadOverride = suspendThreadOverride;
		if (processId <= 0)
		{
			throw new ArgumentOutOfRangeException("processId");
		}
		_expectedStartUtc = ((expectedStartUtc.Kind == DateTimeKind.Utc) ? expectedStartUtc : expectedStartUtc.ToUniversalTime());
		_process = OpenProcess(5178u, inherit: false, processId);
		if (_process.IsInvalid)
		{
			int lastWin32Error = Marshal.GetLastWin32Error();
			_process.Dispose();
			throw new Win32Exception(lastWin32Error, "无法打开目标进程的读写内存句柄");
		}
		if (!TryGetCreationTime(_process, out var time) || time != _expectedStartUtc.ToFileTimeUtc())
		{
			_process.Dispose();
			throw new InvalidOperationException("目标进程创建时间与预期不一致，拒绝复用旧进程句柄。");
		}
		ProcessId = processId;
	}

	public unsafe bool TryRead(ulong address, Span<byte> destination)
	{
		destination.Clear();
		if (_disposed || destination.IsEmpty || !IsValidRange(address, destination.Length))
		{
			return false;
		}
		fixed (byte* buffer = destination)
		{
			if (ReadProcessMemory(_process, (nint)address, buffer, (nuint)destination.Length, out var read) && read == (nuint)destination.Length)
			{
				PatchedCodeView.Apply(address, destination);
				return true;
			}
		}
		return false;
	}

	public byte[] ReadExact(ulong address, int count)
	{
		if (count <= 0)
		{
			throw new ArgumentOutOfRangeException("count");
		}
		byte[] array = new byte[count];
		if (!TryRead(address, array))
		{
			throw LastError($"ReadProcessMemory 未完整读取 0x{address:X} ({count} bytes)");
		}
		return array;
	}

	public unsafe void WriteExact(ulong address, ReadOnlySpan<byte> source)
	{
		ThrowIfDisposed();
		if (source.IsEmpty)
		{
			throw new ArgumentException("写入范围不能为空", "source");
		}
		if (!IsValidRange(address, source.Length))
		{
			throw new ArgumentOutOfRangeException("address");
		}
		byte[] array = source.ToArray();
		fixed (byte* buffer = array)
		{
			if (!WriteProcessMemory(_process, (nint)address, buffer, (nuint)array.Length, out var written) || written != (nuint)array.Length)
			{
				throw LastError($"WriteProcessMemory 未完整写入 0x{address:X} ({written}/{array.Length} bytes)");
			}
		}
	}

	public ulong AllocateNear(ulong target, int bytes)
	{
		ThrowIfDisposed();
		if (target < 65536 || target > 140737488355327L || bytes <= 0)
		{
			throw new ArgumentOutOfRangeException("target");
		}
		ulong requested = checked((ulong)bytes);
		ulong num = ((target > 2147418112) ? (target - 2147418112) : 65536);
		ulong end = ((target > 140735340937215L) ? 140737488355327uL : (target + 2147418112));
		ulong num2 = AlignDown(target, 65536uL);
		if (TryAllocateNear(num2, end, num, target, requested, out var address) || TryAllocateNear(AlignUp(num, 65536uL), num2, num, target, requested, out address))
		{
			lock (_gate)
			{
				_allocations[address] = checked((nuint)bytes);
				return address;
			}
		}
		throw new Win32Exception(8, $"无法在目标地址 ±2GB 内分配 Hook 内存：0x{target:X}");
	}

	public void MakeExecutable(ulong address, int bytes)
	{
		ThrowIfDisposed();
		if (bytes <= 0 || !VirtualProtectEx(_process, (nint)address, (nuint)bytes, 32u, out var _))
		{
			throw LastError($"VirtualProtectEx 无法设置可执行权限：0x{address:X}");
		}
		Flush(address, bytes);
	}

	public void WriteCodeExact(ulong address, ReadOnlySpan<byte> source)
	{
		ThrowIfDisposed();
		if (source.IsEmpty)
		{
			throw new ArgumentException("代码写入范围不能为空", "source");
		}
		if (!VirtualProtectEx(_process, (nint)address, (nuint)source.Length, 64u, out var oldProtect))
		{
			throw LastError($"VirtualProtectEx 无法临时开放代码写入：0x{address:X}");
		}
		Exception ex = null;
		try
		{
			WriteExact(address, source);
		}
		catch (Exception ex2)
		{
			ex = ex2;
		}
		Exception ex3 = null;
		if (!VirtualProtectEx(_process, (nint)address, (nuint)source.Length, oldProtect, out var _))
		{
			ex3 = LastError($"VirtualProtectEx 无法恢复代码保护：0x{address:X}");
		}
		Exception ex4 = null;
		try
		{
			Flush(address, source.Length);
		}
		catch (Exception ex5)
		{
			ex4 = ex5;
		}
		Exception[] array = new Exception[3] { ex, ex3, ex4 }.Where((Exception e) => e != null).Cast<Exception>().ToArray();
		if (array.Length == 1)
		{
			throw array[0];
		}
		if (array.Length > 1)
		{
			throw new AggregateException("代码写入后的保护恢复或指令缓存刷新失败", array);
		}
	}

	public void Free(ulong address)
	{
		ThrowIfDisposed();
		nuint value;
		lock (_gate)
		{
			if (!_allocations.TryGetValue(address, out value))
			{
				throw new InvalidOperationException($"拒绝释放不属于当前 Hook 实例的地址：0x{address:X}");
			}
			_allocations.Remove(address);
		}
		if (!VirtualFreeEx(_process, (nint)address, 0u, 32768u))
		{
			lock (_gate)
			{
				_allocations[address] = value;
			}
			throw LastError($"VirtualFreeEx 释放 Hook 内存失败：0x{address:X}");
		}
	}

	public IDisposable? TryQuiesce(IReadOnlyList<(ulong Start, ulong End)> ranges, bool full = false)
	{
		LastQuiescenceFailure = null;
		ThrowIfDisposed();
		EnsureAliveIdentity();
		ArgumentNullException.ThrowIfNull(ranges, "ranges");
		if (ranges.Count == 0)
		{
			throw new ArgumentException("至少需要一个危险代码范围", "ranges");
		}
		HazardRange[] array = ranges.Select(((ulong Start, ulong End) r) => new HazardRange(r.Start, r.End)).ToArray();
		if (array.Any((HazardRange r) => r.Start >= r.End || r.End > 140737488355327L))
		{
			throw new ArgumentException("危险代码范围无效", "ranges");
		}
		List<SuspendedThread> list = new List<SuspendedThread>();
		HashSet<uint> known = new HashSet<uint>();
		try
		{
			bool flag = false;
			for (int num = 0; num < 8; num++)
			{
				using Process process = Process.GetProcessById(ProcessId);
				if (process.HasExited)
				{
					return CleanupFailure(list, "目标进程在排空期间退出");
				}
				uint[] array2 = (from id in (_threadSnapshot?.Invoke(process) ?? (from ProcessThread t in (IEnumerable)process.Threads
						select checked((uint)t.Id))).Distinct().Order().ToArray()
					where !known.Contains(id)
					select id).ToArray();
				if (array2.Length == 0)
				{
					flag = true;
					break;
				}
				uint[] array3 = array2;
				foreach (uint num3 in array3)
				{
					SafeThreadHandle safeThreadHandle = OpenThread(74u, inherit: false, num3);
					if (safeThreadHandle.IsInvalid)
					{
						int lastWin32Error = Marshal.GetLastWin32Error();
						safeThreadHandle.Dispose();
						if (lastWin32Error == 87)
						{
							return CleanupFailure(list, $"线程快照已过期，TID {num3}");
						}
						throw new Win32Exception(lastWin32Error, $"OpenThread 失败，TID {num3}");
					}
					if (GetProcessIdOfThread(safeThreadHandle) != (uint)ProcessId)
					{
						safeThreadHandle.Dispose();
						throw new InvalidOperationException($"TID {num3} 不再属于目标进程，拒绝操作复用线程句柄。");
					}
					_beforeSuspend?.Invoke(num3);
					ThreadSuspendAttempt? threadSuspendAttempt = _suspendThreadOverride?.Invoke(num3);
					uint num4 = threadSuspendAttempt?.PreviousSuspendCount ?? SuspendThread(safeThreadHandle);
					int num5 = ((num4 == uint.MaxValue) ? (threadSuspendAttempt?.ErrorCode ?? Marshal.GetLastWin32Error()) : 0);
					if (num4 == uint.MaxValue)
					{
						uint exitCode;
						bool exitCodeThread = GetExitCodeThread(safeThreadHandle, out exitCode);
						int value = ((!exitCodeThread) ? Marshal.GetLastWin32Error() : 0);
						safeThreadHandle.Dispose();
						if (exitCodeThread && exitCode != 259)
						{
							return CleanupFailure(list, $"暂停前线程已退出，放弃本次线程快照，TID {num3}，SuspendThread Win32={num5}，线程退出码={exitCode}");
						}
						string value2 = (exitCodeThread ? $"线程仍活动（GetExitCodeThread=STILL_ACTIVE {259}）" : $"无法核实线程是否已退出（GetExitCodeThread Win32={value}）");
						throw new Win32Exception(num5, $"SuspendThread 失败，TID {num3}，Win32={num5}；{value2}");
					}
					list.Add(new SuspendedThread(num3, safeThreadHandle));
					known.Add(num3);
				}
			}
			if (!flag)
			{
				return CleanupFailure(list, "目标线程枚举在 8 轮内未稳定");
			}
			foreach (SuspendedThread item in list)
			{
				X64Context x64Context = ReadContext(item.Handle);
				if (Contains(x64Context.Rip, array))
				{
					return CleanupFailure(list, $"TID {item.Id} 的 RIP 仍位于危险范围");
				}
				if (!full)
				{
					continue;
				}
				foreach (ulong item2 in x64Context.Registers())
				{
					if (Contains(item2, array))
					{
						return CleanupFailure(list, $"TID {item.Id} 寄存器仍引用危险范围");
					}
				}
				if (!TryReadStack(x64Context.Rsp, out byte[] bytes))
				{
					return CleanupFailure(list, $"TID {item.Id} 栈无法完整读取");
				}
				for (int num6 = 0; num6 + 8 <= bytes.Length; num6 += 8)
				{
					if (Contains(BitConverter.ToUInt64(bytes, num6), array))
					{
						return CleanupFailure(list, $"TID {item.Id} 栈仍引用危险范围");
					}
				}
			}
			return new Quiescence(this, list);
		}
		catch
		{
			ResumeAll(list);
			throw;
		}
	}

	public void RetryResumePending()
	{
		List<SuspendedThread> list;
		lock (_gate)
		{
			list = new List<SuspendedThread>(_pendingSuspensions);
			_pendingSuspensions.Clear();
		}
		if (list.Count == 0)
		{
			return;
		}
		try
		{
			ResumeAll(list);
		}
		catch
		{
			throw;
		}
	}

	public void Dispose()
	{
		if (!_disposed)
		{
			RetryResumePending();
			_disposed = true;
			_process.Dispose();
			GC.SuppressFinalize(this);
		}
	}

	private IDisposable? CleanupFailure(List<SuspendedThread> suspended, string reason)
	{
		LastQuiescenceFailure = reason;
		ResumeAll(suspended);
		return null;
	}

	private void ResumeAll(List<SuspendedThread> threads)
	{
		List<Exception> list = null;
		for (int num = threads.Count - 1; num >= 0; num--)
		{
			SuspendedThread suspendedThread = threads[num];
			if (TryResume(suspendedThread, out string detail))
			{
				suspendedThread.Handle.Dispose();
				threads.RemoveAt(num);
			}
			else
			{
				if (list == null)
				{
					list = new List<Exception>();
				}
				list.Add(new InvalidOperationException(detail));
			}
		}
		if (threads.Count != 0)
		{
			lock (_gate)
			{
				foreach (SuspendedThread item in threads.Where((SuspendedThread item) => !_pendingSuspensions.Contains(item)))
				{
					_pendingSuspensions.Add(item);
				}
			}
		}
		if (list != null)
		{
			throw new AggregateException("恢复目标线程失败，存在未解除的挂起借据；可调用 RetryResumePending 重试", list);
		}
	}

	private bool TryResume(SuspendedThread item, out string detail)
	{
		detail = $"ResumeThread 失败，TID {item.Id}；目标可能仍被本实例挂起";
		if (ResumeThread(item.Handle) != uint.MaxValue)
		{
			return true;
		}
		int lastWin32Error = Marshal.GetLastWin32Error();
		uint processIdOfThread = GetProcessIdOfThread(item.Handle);
		if (processIdOfThread == 0)
		{
			int lastWin32Error2 = Marshal.GetLastWin32Error();
			if ((lastWin32Error2 == 6 || lastWin32Error2 == 87) ? true : false)
			{
				return true;
			}
			detail = $"原句柄 ResumeThread 失败，TID {item.Id}，Win32={lastWin32Error}，无法验证线程归属（Win32={lastWin32Error2}）";
			return false;
		}
		if (processIdOfThread != (uint)ProcessId)
		{
			detail = $"原句柄 ResumeThread 失败，TID {item.Id}，句柄已指向其他进程（PID={processIdOfThread}）";
			return false;
		}
		SafeThreadHandle safeThreadHandle = OpenThread(66u, inherit: false, item.Id);
		if (safeThreadHandle.IsInvalid)
		{
			detail = $"原句柄 ResumeThread 失败，TID {item.Id}，备用句柄打开失败（Win32={Marshal.GetLastWin32Error()}）";
			return false;
		}
		try
		{
			if (GetProcessIdOfThread(safeThreadHandle) != (uint)ProcessId)
			{
				detail = $"备用线程句柄归属校验失败，TID {item.Id}";
				return false;
			}
			if (ResumeThread(safeThreadHandle) != uint.MaxValue)
			{
				return true;
			}
			detail = $"原句柄及备用句柄 ResumeThread 均失败，TID {item.Id}，备用 Win32={Marshal.GetLastWin32Error()}";
			return false;
		}
		finally
		{
			safeThreadHandle.Dispose();
		}
	}

	private void EnsureAliveIdentity()
	{
		ThrowIfDisposed();
		if (!IsAlive || !TryGetCreationTime(_process, out var time) || time != _expectedStartUtc.ToFileTimeUtc())
		{
			throw new InvalidOperationException("目标进程已退出或创建时间发生变化，拒绝继续排空 Hook 线程。");
		}
	}

	private static X64Context ReadContext(SafeThreadHandle handle)
	{
		X64Context structure = new X64Context
		{
			ContextFlags = 1048579u
		};
		nint num = Marshal.AllocHGlobal(1247);
		try
		{
			nint num2 = new IntPtr(((long)num + 15L) & -16);
			Marshal.StructureToPtr(structure, num2, fDeleteOld: false);
			if (!GetThreadContext(handle, num2))
			{
				throw LastError("GetThreadContext 失败");
			}
			return Marshal.PtrToStructure<X64Context>(num2);
		}
		finally
		{
			Marshal.FreeHGlobal(num);
		}
	}

	private bool TryReadStack(ulong rsp, out byte[] bytes)
	{
		bytes = Array.Empty<byte>();
		if (VirtualQueryEx(_process, (nint)rsp, out var info, (nuint)Marshal.SizeOf<MemoryBasicInformation>()) == 0 || info.State != 4096 || info.RegionSize == 0)
		{
			return false;
		}
		ulong num = checked((ulong)info.BaseAddress + info.RegionSize);
		if (rsp >= num)
		{
			return false;
		}
		int num2 = (int)Math.Min(1024uL, num - rsp);
		num2 -= num2 % 8;
		if (num2 < 8)
		{
			return false;
		}
		bytes = new byte[num2];
		return TryRead(rsp, bytes);
	}

	private static bool Contains(ulong value, IReadOnlyList<HazardRange> ranges)
	{
		return ranges.Any((HazardRange r) => value >= r.Start && value < r.End);
	}

	private static bool IsValidRange(ulong address, int length)
	{
		if (length > 0 && address >= 65536 && address <= 140737488355327L)
		{
			return (ulong)length <= 140737488355327L - address + 1;
		}
		return false;
	}

	private static ulong AlignDown(ulong value, ulong alignment)
	{
		return value & ~(alignment - 1);
	}

	private static ulong AlignUp(ulong value, ulong alignment)
	{
		if (value <= (ulong)(-1L - (long)alignment + 1))
		{
			return (value + alignment - 1) & ~(alignment - 1);
		}
		return ulong.MaxValue;
	}

	private static bool TryGetCreationTime(SafeProcessHandle handle, out long time)
	{
		long exit;
		long kernel;
		long user;
		return GetProcessTimes(handle, out time, out exit, out kernel, out user);
	}

	private static Win32Exception LastError(string message)
	{
		return new Win32Exception(Marshal.GetLastWin32Error(), message);
	}

	private void Flush(ulong address, int length)
	{
		if (!FlushInstructionCache(_process, (nint)address, (nuint)length))
		{
			throw LastError($"FlushInstructionCache 失败：0x{address:X}");
		}
	}

	private void ThrowIfDisposed()
	{
		if (_disposed)
		{
			throw new ObjectDisposedException("WindowsHookMemory");
		}
	}

	private bool TryAllocateNear(ulong cursor, ulong end, ulong lower, ulong target, ulong requested, out ulong address)
	{
		address = 0uL;
		while (cursor <= end)
		{
			if (VirtualQueryEx(_process, (nint)cursor, out var info, (nuint)Marshal.SizeOf<MemoryBasicInformation>()) == 0)
			{
				return false;
			}
			ulong num = (ulong)info.BaseAddress;
			ulong num2 = info.RegionSize;
			ulong num3 = ((num > 140737488355327L - Math.Min(num2, 140737488355327uL)) ? 140737488355327uL : (num + num2));
			if (info.State == 65536)
			{
				ulong num4 = AlignUp(Math.Max(num, cursor), 65536uL);
				if (num4 >= lower && num4 <= end && num4 < num3 && requested <= num3 - num4)
				{
					nint num5 = VirtualAllocEx(_process, (nint)num4, (nuint)requested, 12288u, 4u);
					if (num5 != IntPtr.Zero)
					{
						address = (ulong)num5;
						ulong num6 = ((address >= target) ? (address - target) : (target - address));
						if (address >= lower && address <= 140737488355327L && requested <= 140737488355327L - address + 1 && num6 <= 2147418112)
						{
							return true;
						}
						VirtualFreeEx(_process, num5, 0u, 32768u);
					}
				}
			}
			if (num3 <= cursor || num3 > end)
			{
				break;
			}
			cursor = AlignUp(num3, 65536uL);
		}
		return false;
	}

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern SafeProcessHandle OpenProcess(uint access, bool inherit, int processId);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern SafeThreadHandle OpenThread(uint access, bool inherit, uint threadId);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern uint SuspendThread(SafeThreadHandle handle);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool GetExitCodeThread(SafeThreadHandle handle, out uint exitCode);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern uint ResumeThread(SafeThreadHandle handle);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern uint GetProcessIdOfThread(SafeThreadHandle handle);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool GetThreadContext(SafeThreadHandle handle, nint context);

	[DllImport("kernel32.dll", SetLastError = true)]
	private unsafe static extern bool ReadProcessMemory(SafeProcessHandle process, nint address, byte* buffer, nuint size, out nuint read);

	[DllImport("kernel32.dll", SetLastError = true)]
	private unsafe static extern bool WriteProcessMemory(SafeProcessHandle process, nint address, byte* buffer, nuint size, out nuint written);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern nint VirtualAllocEx(SafeProcessHandle process, nint address, nuint size, uint type, uint protect);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool VirtualFreeEx(SafeProcessHandle process, nint address, nuint size, uint type);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool VirtualProtectEx(SafeProcessHandle process, nint address, nuint size, uint protect, out uint oldProtect);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool FlushInstructionCache(SafeProcessHandle process, nint address, nuint size);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern nuint VirtualQueryEx(SafeProcessHandle process, nint address, out MemoryBasicInformation info, nuint length);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool GetExitCodeProcess(SafeProcessHandle process, out uint code);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool GetProcessTimes(SafeProcessHandle process, out long creation, out long exit, out long kernel, out long user);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool CloseHandle(nint handle);
}
