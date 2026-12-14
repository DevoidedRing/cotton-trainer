using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace CottonTrainer.Defense;

public sealed class NaturalInputService : IDisposable
{
	private sealed class NativeInputBackend : IInputBackend
	{
		private struct INPUT
		{
			public uint type;

			public InputUnion U;
		}

		[StructLayout(LayoutKind.Explicit)]
		private struct InputUnion
		{
			[FieldOffset(0)]
			public KEYBDINPUT keyboard;

			[FieldOffset(0)]
			public MOUSEINPUT mouse;

			[FieldOffset(0)]
			public HARDWAREINPUT hardware;
		}

		private struct KEYBDINPUT
		{
			public ushort wVk;

			public ushort wScan;

			public uint dwFlags;

			public uint time;

			public nint dwExtraInfo;
		}

		private struct MOUSEINPUT
		{
			public int dx;

			public int dy;

			public uint mouseData;

			public uint dwFlags;

			public uint time;

			public nint dwExtraInfo;
		}

		private struct HARDWAREINPUT
		{
			public uint uMsg;

			public ushort wParamL;

			public ushort wParamH;
		}

		private const uint KeyEventExtendedKey = 1u;

		private const uint KeyEventKeyUp = 2u;

		private const uint KeyEventScanCode = 8u;

		private const uint MapVirtualKeyVirtualKeyToScanCode = 0u;

		public static int StructureSize => Marshal.SizeOf<INPUT>();

		public bool IsTargetForeground(int processId)
		{
			return ReadForegroundProcessId() == (uint)processId;
		}

		public static uint ReadForegroundProcessId()
		{
			nint foregroundWindow = GetForegroundWindow();
			if (foregroundWindow == IntPtr.Zero)
			{
				return 0u;
			}
			GetWindowThreadProcessId(foregroundWindow, out var processId);
			return processId;
		}

		public bool IsKeyDown(int virtualKey)
		{
			return (GetAsyncKeyState(virtualKey) & 0x8000) != 0;
		}

		public void KeyDown(int virtualKey)
		{
			Send(virtualKey, keyUp: false);
		}

		public void KeyUp(int virtualKey)
		{
			Send(virtualKey, keyUp: true);
		}

		private static void Send(int virtualKey, bool keyUp)
		{
			uint num = MapVirtualKey((uint)virtualKey, 0u);
			if (num == 0)
			{
				throw new InvalidOperationException($"Unable to map virtual key 0x{virtualKey:X2} to a keyboard scan code.");
			}
			uint num2 = (uint)((keyUp ? 2 : 0) | 8);
			if (IsExtendedVirtualKey(virtualKey))
			{
				num2 |= 1;
			}
			INPUT iNPUT = new INPUT
			{
				type = 1u,
				U = new InputUnion
				{
					keyboard = new KEYBDINPUT
					{
						wVk = 0,
						wScan = (ushort)num,
						dwFlags = num2,
						time = 0u,
						dwExtraInfo = IntPtr.Zero
					}
				}
			};
			if (SendInput(1u, new INPUT[1] { iNPUT }, Marshal.SizeOf<INPUT>()) != 1)
			{
				throw new Win32Exception(Marshal.GetLastWin32Error(), "SendInput failed.");
			}
		}

		private static bool IsExtendedVirtualKey(int virtualKey)
		{
			if ((uint)(virtualKey - 33) <= 7u || (uint)(virtualKey - 45) <= 1u)
			{
				return true;
			}
			return false;
		}

		[DllImport("user32.dll", SetLastError = true)]
		private static extern uint SendInput(uint numberOfInputs, INPUT[] inputs, int sizeOfInput);

		[DllImport("user32.dll")]
		private static extern uint MapVirtualKey(uint code, uint mapType);

		[DllImport("user32.dll")]
		private static extern short GetAsyncKeyState(int virtualKey);

		[DllImport("user32.dll")]
		private static extern nint GetForegroundWindow();

		[DllImport("user32.dll")]
		private static extern uint GetWindowThreadProcessId(nint window, out uint processId);
	}

	private const int ShieldStrikeHoldMilliseconds = 70;

	private const int ShieldStrikeGapMilliseconds = 55;

	private const int PollMilliseconds = 10;

	private readonly IInputBackend _backend;

	private int _busy;

	private int _disposed;

	private CancellationTokenSource? _activeCancellation;

	private readonly object _ownedGate = new object();

	private readonly HashSet<int> _ownedKeys = new HashSet<int>();

	public static uint ForegroundProcessId => NativeInputBackend.ReadForegroundProcessId();

	public static int NativeInputStructureSize => NativeInputBackend.StructureSize;

	public NaturalInputService()
		: this(new NativeInputBackend())
	{
	}

	public NaturalInputService(IInputBackend backend)
	{
		_backend = backend ?? throw new ArgumentNullException("backend");
	}

	public bool IsTargetForeground(int processId)
	{
		return _backend.IsTargetForeground(processId);
	}

	public async Task SendAsync(int processId, DefenseAction action, TrainerSettings settings, CancellationToken cancellationToken = default(CancellationToken))
	{
		ThrowIfDisposed();
		if (processId <= 0)
		{
			throw new ArgumentOutOfRangeException("processId");
		}
		ArgumentNullException.ThrowIfNull(settings, "settings");
		settings.Validate();
		TrainerSettings trainerSettings = settings.Clone();
		if (!Enum.IsDefined(action))
		{
			throw new ArgumentOutOfRangeException("action", action, "Unknown defense action.");
		}
		if (Interlocked.Exchange(ref _busy, 1) != 0)
		{
			throw new InvalidOperationException("已有防御输入动作正在执行。");
		}
		if (HasOwnedKeys())
		{
			Volatile.Write(ref _busy, 0);
			throw new InvalidOperationException("上一次按键释放失败，已拒绝新的输入动作；请先释放残留按键。");
		}
		using CancellationTokenSource actionCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		Volatile.Write(ref _activeCancellation, actionCancellation);
		try
		{
			actionCancellation.Token.ThrowIfCancellationRequested();
			switch (action)
			{
			case DefenseAction.Block:
				await PressAndHoldAsync(processId, trainerSettings.BlockVirtualKey, trainerSettings.BlockHoldMilliseconds, actionCancellation.Token).ConfigureAwait(continueOnCapturedContext: false);
				break;
			case DefenseAction.Dodge:
				await PressAndHoldAsync(processId, trainerSettings.DodgeVirtualKey, trainerSettings.DodgeHoldMilliseconds, actionCancellation.Token).ConfigureAwait(continueOnCapturedContext: false);
				break;
			case DefenseAction.ShieldStrike:
				await TapTwiceAsync(processId, trainerSettings.BlockVirtualKey, actionCancellation.Token).ConfigureAwait(continueOnCapturedContext: false);
				break;
			}
		}
		finally
		{
			Interlocked.CompareExchange(ref _activeCancellation, null, actionCancellation);
			actionCancellation.Dispose();
			Volatile.Write(ref _busy, 0);
		}
	}

	public void Cancel()
	{
		try
		{
			Volatile.Read(in _activeCancellation)?.Cancel();
		}
		catch (ObjectDisposedException)
		{
		}
	}

	public void ReleasePendingKeys()
	{
		ThrowIfDisposed();
		if (Volatile.Read(in _busy) != 0)
		{
			throw new InvalidOperationException("防御输入动作仍在执行，暂不能重试释放按键。");
		}
		Exception ex = null;
		int[] array = SnapshotOwnedKeys();
		foreach (int virtualKey in array)
		{
			try
			{
				ReleaseOwnedKey(virtualKey);
			}
			catch (Exception ex2)
			{
				if (ex == null)
				{
					ex = ex2;
				}
			}
		}
		if (ex != null)
		{
			throw new IOException("仍有服务拥有按键释放失败，请手动按下并松开配置键。", ex);
		}
	}

	public void Dispose()
	{
		if (Volatile.Read(in _busy) != 0)
		{
			Interlocked.Exchange(ref _disposed, 1);
			Cancel();
			return;
		}
		try
		{
			ReleasePendingKeys();
		}
		finally
		{
			Interlocked.Exchange(ref _disposed, 1);
		}
	}

	private async Task PressAndHoldAsync(int processId, int virtualKey, int holdMilliseconds, CancellationToken cancellationToken)
	{
		EnsureTargetAndUnpressed(processId, virtualKey);
		cancellationToken.ThrowIfCancellationRequested();
		bool owned = false;
		try
		{
			_backend.KeyDown(virtualKey);
			AddOwnedKey(virtualKey);
			owned = true;
			await WaitWhileTargetForegroundAsync(processId, holdMilliseconds, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		finally
		{
			if (owned)
			{
				ReleaseOwnedKey(virtualKey);
			}
		}
	}

	private async Task TapTwiceAsync(int processId, int virtualKey, CancellationToken cancellationToken)
	{
		await TapOnceAsync(processId, virtualKey, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		await WaitWhileTargetForegroundAsync(processId, 55, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		await TapOnceAsync(processId, virtualKey, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	private async Task TapOnceAsync(int processId, int virtualKey, CancellationToken cancellationToken)
	{
		EnsureTargetAndUnpressed(processId, virtualKey);
		cancellationToken.ThrowIfCancellationRequested();
		bool owned = false;
		try
		{
			_backend.KeyDown(virtualKey);
			AddOwnedKey(virtualKey);
			owned = true;
			await WaitWhileTargetForegroundAsync(processId, 70, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		}
		finally
		{
			if (owned)
			{
				ReleaseOwnedKey(virtualKey);
			}
		}
	}

	private void EnsureTargetAndUnpressed(int processId, int virtualKey)
	{
		ThrowIfDisposed();
		if (!_backend.IsTargetForeground(processId))
		{
			throw new InvalidOperationException("目标游戏不是当前前台窗口，未发送输入。");
		}
		if (_backend.IsKeyDown(virtualKey))
		{
			throw new InvalidOperationException("配置键当前已经按下，未注入输入。");
		}
	}

	private async Task WaitWhileTargetForegroundAsync(int processId, int milliseconds, CancellationToken cancellationToken)
	{
		int remaining = milliseconds;
		while (remaining > 0)
		{
			cancellationToken.ThrowIfCancellationRequested();
			if (!_backend.IsTargetForeground(processId))
			{
				throw new OperationCanceledException("Target game lost foreground; owned input was released.", cancellationToken);
			}
			int delay = Math.Min(10, remaining);
			await Task.Delay(delay, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
			remaining -= delay;
		}
		cancellationToken.ThrowIfCancellationRequested();
		if (!_backend.IsTargetForeground(processId))
		{
			throw new OperationCanceledException("Target game lost foreground; owned input was released.", cancellationToken);
		}
	}

	private void AddOwnedKey(int virtualKey)
	{
		lock (_ownedGate)
		{
			_ownedKeys.Add(virtualKey);
		}
	}

	private bool HasOwnedKeys()
	{
		lock (_ownedGate)
		{
			return _ownedKeys.Count != 0;
		}
	}

	private int[] SnapshotOwnedKeys()
	{
		lock (_ownedGate)
		{
			return _ownedKeys.ToArray();
		}
	}

	private void ReleaseOwnedKey(int virtualKey)
	{
		Exception innerException = null;
		for (int i = 0; i < 3; i++)
		{
			try
			{
				_backend.KeyUp(virtualKey);
				lock (_ownedGate)
				{
					_ownedKeys.Remove(virtualKey);
					return;
				}
			}
			catch (Exception ex)
			{
				innerException = ex;
			}
		}
		throw new IOException($"配置键 0x{virtualKey:X2} 释放失败，已重试三次。", innerException);
	}

	private void ThrowIfDisposed()
	{
		if (Volatile.Read(in _disposed) != 0)
		{
			throw new ObjectDisposedException("NaturalInputService");
		}
	}
}
