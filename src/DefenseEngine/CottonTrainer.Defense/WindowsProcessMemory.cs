using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace CottonTrainer.Defense;

public sealed class WindowsProcessMemory : IGameMemoryReader, IDisposable
{
	private readonly SafeProcessHandle _handle;

	public bool IsAlive
	{
		get
		{
			if (!_handle.IsClosed && GetExitCodeProcess(_handle, out var exitCode))
			{
				return exitCode == 259;
			}
			return false;
		}
	}

	public WindowsProcessMemory(int processId)
	{
		_handle = OpenProcess(4112u, inherit: false, processId);
		if (_handle.IsInvalid)
		{
			int lastWin32Error = Marshal.GetLastWin32Error();
			_handle.Dispose();
			throw new Win32Exception(lastWin32Error, "无法以只读方式连接游戏进程");
		}
	}

	public bool HasCreationTime(DateTime utc)
	{
		if (GetProcessTimes(_handle, out var creation, out var _, out var _, out var _))
		{
			return creation == utc.ToFileTimeUtc();
		}
		return false;
	}

	public unsafe bool TryRead(ulong address, Span<byte> destination)
	{
		destination.Clear();
		if (_handle.IsClosed || destination.IsEmpty || address < 65536 || address > (ulong)(140737488289791L - destination.Length))
		{
			return false;
		}
		fixed (byte* buffer = destination)
		{
			if (ReadProcessMemory(_handle, (nint)address, buffer, (nuint)destination.Length, out var read) && read == (nuint)destination.Length)
			{
				PatchedCodeView.Apply(address, destination);
				return true;
			}
		}
		destination.Clear();
		return false;
	}

	public void Dispose()
	{
		_handle.Dispose();
	}

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern SafeProcessHandle OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, int processId);

	[DllImport("kernel32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private unsafe static extern bool ReadProcessMemory(SafeProcessHandle process, nint address, byte* buffer, nuint size, out nuint read);

	[DllImport("kernel32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool GetExitCodeProcess(SafeProcessHandle process, out uint exitCode);

	[DllImport("kernel32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool GetProcessTimes(SafeProcessHandle process, out long creation, out long exit, out long kernel, out long user);
}
