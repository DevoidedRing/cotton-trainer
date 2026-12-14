namespace CottonTrainer.Defense.Hooking;

public sealed record NativeExecutionTraceScopeData(ulong Pending, ulong Submitted, ulong GlobalPending, ulong Mask, ulong History, ulong Prefilters, ulong Candidates, uint StateFlags, uint Mode, float? Queued, float? LastClock, uint Getters);
