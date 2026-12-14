namespace CottonTrainer.Defense.Hooking;

public sealed record NativeAuthoredSourceStatus(bool Bound, ulong Calls, ulong UnknownBranches, ulong Rejected, ulong Unavailable);
