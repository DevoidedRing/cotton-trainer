namespace CottonTrainer.Defense.Hooking;

public sealed record NativeWaveRequestStatus(bool Bound, ulong Calls, ulong Built, ulong Unavailable, ulong ForeignSource);
