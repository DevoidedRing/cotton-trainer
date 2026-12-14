namespace CottonTrainer.Defense.Hooking;

public sealed record NativeProtectionStartStatus(bool Bound, ulong Calls, ulong Attempts, ulong Started, ulong Pending, ulong Rejected, ulong PlayerState, ulong Epoch, uint Reason, bool Active);
