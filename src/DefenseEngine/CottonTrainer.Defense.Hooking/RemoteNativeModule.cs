using System;
using System.Buffers.Binary;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace CottonTrainer.Defense.Hooking;

internal sealed class RemoteNativeModule
{
	private readonly WindowsHookMemory _memory;

	private readonly Dictionary<string, uint> _exports = new Dictionary<string, uint>();

	private readonly string _path;

	private SafeWaitHandle? _thread;

	private ulong _argument;

	private bool _unloading;

	private bool _loadCompleted;

	public ulong Address { get; private set; }

	public int ImageSize { get; }

	public bool Pending => _thread != null;

	public RemoteNativeModule(WindowsHookMemory memory, string? cacheDirectory = null)
	{
		_memory = memory;
		using Stream stream = typeof(RemoteNativeModule).Assembly.GetManifestResourceStream("CottonTrainer.Defense.NativeDefensePayload") ?? throw new InvalidDataException("缺少内置原生防御组件");
		using MemoryStream memoryStream = new MemoryStream();
		stream.CopyTo(memoryStream);
		byte[] array = memoryStream.ToArray();
		using PEReader pEReader = new PEReader(new MemoryStream(array, writable: false));
		PEHeader pEHeader = pEReader.PEHeaders.PEHeader ?? throw new InvalidDataException("原生组件不是PE映像");
		if (pEHeader.Magic != PEMagic.PE32Plus || pEReader.PEHeaders.CoffHeader.Machine != Machine.Amd64 || pEHeader.ImportTableDirectory.Size != 0 || pEHeader.ThreadLocalStorageTableDirectory.Size != 0)
		{
			throw new InvalidDataException("原生组件不符合无外部依赖的x64配置");
		}
		ImageSize = pEHeader.SizeOfImage;
		ImmutableArray<byte> content = pEReader.GetSectionData(pEHeader.ExportTableDirectory.RelativeVirtualAddress).GetContent(0, 40);
		ReadOnlySpan<byte> readOnlySpan = content.AsSpan();
		int num = BinaryPrimitives.ReadInt32LittleEndian(readOnlySpan.Slice(24));
		if ((num < 7 || num > 65535) ? true : false)
		{
			throw new InvalidDataException("原生组件导出表无效");
		}
		int num2 = BinaryPrimitives.ReadInt32LittleEndian(readOnlySpan.Slice(28));
		int num3 = BinaryPrimitives.ReadInt32LittleEndian(readOnlySpan.Slice(32));
		int num4 = BinaryPrimitives.ReadInt32LittleEndian(readOnlySpan.Slice(36));
		for (int i = 0; i < num; i++)
		{
			uint relativeVirtualAddress = Read32(pEReader, num3 + 4 * i);
			content = pEReader.GetSectionData((int)relativeVirtualAddress).GetContent();
			ReadOnlySpan<byte> span = content.AsSpan();
			int num5 = span.IndexOf<byte>(0);
			if (num5 < 1)
			{
				throw new InvalidDataException("原生导出名无效");
			}
			string key = Encoding.ASCII.GetString(span.Slice(0, num5));
			content = pEReader.GetSectionData(num4 + 2 * i).GetContent(0, 2);
			ushort num6 = BinaryPrimitives.ReadUInt16LittleEndian(content.AsSpan());
			_exports.Add(key, Read32(pEReader, num2 + 4 * num6));
		}
		content = pEReader.GetSectionData((int)_exports["NativeAbi"]).GetContent(0, 32);
		ReadOnlySpan<byte> readOnlySpan2 = content.AsSpan();
		uint[] array2 = new uint[8] { 1196905025u, 1u, 765776u, 64u, 64u, 232u, 264u, 176u };
		for (int j = 0; j < array2.Length; j++)
		{
			if (BinaryPrimitives.ReadUInt32LittleEndian(readOnlySpan2.Slice(4 * j)) != array2[j])
			{
				throw new InvalidDataException("原生防御布局与控制器不一致");
			}
		}
		string text = cacheDirectory ?? Path.Combine(TrainerStorage.Root, "native");
		Directory.CreateDirectory(text);
		_path = Path.Combine(text, "CottonTrainerEngine-" + typeof(RemoteNativeModule).Assembly.ManifestModule.ModuleVersionId.ToString("N") + ".dll");
		if (!File.Exists(_path))
		{
			try
			{
				using FileStream fileStream = new FileStream(_path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
				fileStream.Write(array);
			}
			catch (IOException) when (File.Exists(_path))
			{
			}
		}
		if (!((ReadOnlySpan<byte>)File.ReadAllBytes(_path).AsSpan()).SequenceEqual((ReadOnlySpan<byte>)array))
		{
			throw new IOException("已有原生组件缓存与当前EXE不一致，拒绝覆盖或加载");
		}
	}

	public ulong Export(string name)
	{
		if (Address != 0L)
		{
			return checked(Address + _exports[name]);
		}
		throw new InvalidOperationException("原生组件未加载");
	}

	public void Load()
	{
		if (Address != 0L)
		{
			return;
		}
		if (_loadCompleted)
		{
			ResolveLoadedModule();
			return;
		}
		if (_thread == null)
		{
			byte[] bytes = Encoding.Unicode.GetBytes(_path + "\0");
			_argument = _memory.AllocateNear(SystemExport("LoadLibraryW"), bytes.Length);
			_memory.WriteExact(_argument, bytes);
			try
			{
				_thread = StartThread(SystemExport("LoadLibraryW"), _argument);
			}
			catch
			{
				_memory.Free(_argument);
				_argument = 0uL;
				throw;
			}
			_unloading = false;
		}
		FinishThread(15000u);
	}

	public void Unload()
	{
		if (!_memory.IsAlive)
		{
			_thread?.Dispose();
			_thread = null;
			_argument = 0uL;
			Address = 0uL;
			_loadCompleted = false;
			return;
		}
		if (_thread != null)
		{
			FinishThread(15000u);
		}
		if (_loadCompleted && Address == 0L)
		{
			ResolveLoadedModule();
		}
		if (Address != 0L)
		{
			_thread = StartThread(SystemExport("FreeLibrary"), Address);
			_unloading = true;
			FinishThread(15000u);
		}
	}

	private void FinishThread(uint milliseconds)
	{
		if (_thread == null)
		{
			return;
		}
		switch (WaitForSingleObject(_thread, milliseconds))
		{
		case 258u:
			throw new IOException("Windows原生组件加载/卸载尚未完成，保留线程和内存，停止连接可重试");
		default:
			throw new Win32Exception(Marshal.GetLastWin32Error(), "等待原生组件线程失败");
		case 0u:
		{
			if (!GetExitCodeThread(_thread, out var code))
			{
				throw new Win32Exception(Marshal.GetLastWin32Error());
			}
			_thread.Dispose();
			_thread = null;
			if (_argument != 0L)
			{
				_memory.Free(_argument);
				_argument = 0uL;
			}
			if (_unloading)
			{
				if (code == 0)
				{
					throw new IOException("Windows未卸载原生组件，保留模块所有权");
				}
				Address = 0uL;
				_loadCompleted = false;
				break;
			}
			_loadCompleted = true;
			ResolveLoadedModule();
			if (Address != 0L)
			{
				break;
			}
			throw new IOException($"原生组件加载失败（线程结果{code}）");
		}
		}
	}

	private void ResolveLoadedModule()
	{
		using Process process = Process.GetProcessById(_memory.ProcessId);
		ProcessModule processModule = ((IEnumerable)process.Modules).Cast<ProcessModule>().SingleOrDefault((ProcessModule m) => string.Equals(m.FileName, _path, StringComparison.OrdinalIgnoreCase));
		Address = (ulong)((processModule == null) ? 0 : processModule.BaseAddress);
		_loadCompleted = processModule != null;
	}

	internal ulong RemoteSystemExport(string name)
	{
		if (!string.Equals(name, "ReadProcessMemory", StringComparison.Ordinal))
		{
			throw new ArgumentOutOfRangeException("name", "Only the verified Arrow sampler safe-copy API is exposed here");
		}
		return ResolveRemoteSystemExport(name);
	}

	internal static ulong RequireRemoteSystemExport(Func<ulong> resolve)
	{
		ArgumentNullException.ThrowIfNull(resolve, "resolve");
		ulong num = resolve();
		if (num == 0L)
		{
			throw new IOException("Arrow sampler ReadProcessMemory export resolved to null");
		}
		return num;
	}

	private ulong SystemExport(string name)
	{
		return ResolveRemoteSystemExport(name);
	}

	private ulong ResolveRemoteSystemExport(string name)
	{
		nint export = NativeLibrary.GetExport(GetModuleHandleW("kernel32.dll"), name);
		using Process process = Process.GetCurrentProcess();
		ProcessModule owner = ((IEnumerable)process.Modules).Cast<ProcessModule>().First((ProcessModule m) => (ulong)export >= (ulong)m.BaseAddress && (ulong)export < (ulong)((long)m.BaseAddress + (long)m.ModuleMemorySize));
		using Process process2 = Process.GetProcessById(_memory.ProcessId);
		ProcessModule processModule = ((IEnumerable)process2.Modules).Cast<ProcessModule>().Single((ProcessModule m) => string.Equals(m.ModuleName, owner.ModuleName, StringComparison.OrdinalIgnoreCase));
		if (!string.Equals(Path.GetFullPath(processModule.FileName), Path.GetFullPath(owner.FileName), StringComparison.OrdinalIgnoreCase))
		{
			throw new IOException("目标进程中的" + owner.ModuleName + "与本机导出所属模块不匹配");
		}
		ulong num = (ulong)export - (ulong)owner.BaseAddress;
		if (processModule.ModuleMemorySize <= 0 || num >= (ulong)processModule.ModuleMemorySize)
		{
			throw new IOException("目标进程中的" + owner.ModuleName + "导出范围无效");
		}
		ulong num2 = checked((ulong)processModule.BaseAddress + num);
		Span<byte> destination = stackalloc byte[1];
		if (!_memory.TryRead(num2, destination))
		{
			throw new IOException($"无法验证目标进程{owner.ModuleName}!{name}地址");
		}
		return num2;
	}

	private SafeWaitHandle StartThread(ulong start, ulong argument)
	{
		uint threadId;
		SafeWaitHandle safeWaitHandle = CreateRemoteThread(_memory.ProcessHandle, 0, 0u, (nint)start, (nint)argument, 0u, out threadId);
		if (safeWaitHandle.IsInvalid)
		{
			safeWaitHandle.Dispose();
			throw new Win32Exception(Marshal.GetLastWin32Error(), "无法创建原生组件加载线程");
		}
		return safeWaitHandle;
	}

	private static uint Read32(PEReader pe, int rva)
	{
		return BinaryPrimitives.ReadUInt32LittleEndian(pe.GetSectionData(rva).GetContent(0, 4).AsSpan());
	}

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern SafeWaitHandle CreateRemoteThread(SafeProcessHandle process, nint attributes, nuint stackSize, nint start, nint parameter, uint flags, out uint threadId);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern nint GetModuleHandleW(string name);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern uint WaitForSingleObject(SafeWaitHandle handle, uint milliseconds);

	[DllImport("kernel32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool GetExitCodeThread(SafeWaitHandle handle, out uint code);
}
