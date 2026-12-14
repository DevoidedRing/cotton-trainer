namespace CottonTrainer.Defense.Hooking;

public sealed record NativeFinalResponseStatus(bool Bound, ulong Calls, ulong Refreshes, ulong Physical, ulong Arrow, ulong Queued, ulong Wave, ulong Beam, ulong Epoch, uint Reason, uint Families);
