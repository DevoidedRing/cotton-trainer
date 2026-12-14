namespace CottonTrainer.Defense.Hooking;

public sealed record NativeForceParryCoverageStatus(bool Bound, ulong Generation, ulong Calls, ulong Overrides, ulong RedSkips, ulong BlueSkips, ulong ContextSkips, ulong CueDropped);
