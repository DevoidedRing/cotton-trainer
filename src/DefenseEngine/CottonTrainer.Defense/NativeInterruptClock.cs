using System.Runtime.InteropServices;

namespace CottonTrainer.Defense;

public static class NativeInterruptClock
{
	public static ulong Read()
	{
		QueryInterruptTime(out var ticks);
		return ticks;
	}

	[DllImport("kernelbase.dll", ExactSpelling = true)]
	private static extern void QueryInterruptTime(out ulong ticks);
}
