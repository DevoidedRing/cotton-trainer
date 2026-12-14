namespace CottonTrainer.Defense.Hooking;

public sealed record NativeExecutionTraceBindingData(ulong Registry, ulong KeyPointer, ulong Key, ulong Resolved, ulong Context, ulong Branch, ushort Event, byte Mode, byte Found);
