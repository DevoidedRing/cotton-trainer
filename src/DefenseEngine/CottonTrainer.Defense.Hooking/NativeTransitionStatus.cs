namespace CottonTrainer.Defense.Hooking;

public sealed record NativeTransitionStatus(bool Bound, ulong Calls, ulong Captured, ulong Rejected, ulong Generation, ulong Interference, ulong OwnerThread);
