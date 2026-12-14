using System.Runtime.InteropServices;

namespace CottonTrainer.Defense;

internal static class ForegroundProcess
{
	internal static uint ReadId()
	{
		nint foregroundWindow = GetForegroundWindow();
		if (foregroundWindow == 0)
		{
			return 0u;
		}
		GetWindowThreadProcessId(foregroundWindow, out var processId);
		return processId;
	}

	[DllImport("user32.dll")]
	private static extern nint GetForegroundWindow();

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(nint window, out uint processId);
}
