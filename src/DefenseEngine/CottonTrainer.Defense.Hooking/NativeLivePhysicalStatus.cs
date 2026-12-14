namespace CottonTrainer.Defense.Hooking;

public sealed record NativeLivePhysicalStatus(bool Bound, ulong Calls, ulong Rebuilt, ulong Unavailable, ulong Discovered, ulong Retired, ulong Epoch, ulong FreshMask, uint Visited, uint Reason);
