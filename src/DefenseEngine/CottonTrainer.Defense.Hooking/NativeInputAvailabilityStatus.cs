namespace CottonTrainer.Defense.Hooking;

public sealed record NativeInputAvailabilityStatus(ulong Epoch, ulong Source, ulong Collision, ulong LatestMask, float? Age, float? Threshold, uint Reason, uint Valid);
