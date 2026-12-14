namespace CottonTrainer.Defense.Hooking;

public sealed record NativeBlueTargetStatus(ulong Calls, ulong Confirmed, ulong Rejected, ulong Epoch, ulong Source, ulong Handle, ulong Actual);
