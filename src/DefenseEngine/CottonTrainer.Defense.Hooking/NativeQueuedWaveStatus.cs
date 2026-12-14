namespace CottonTrainer.Defense.Hooking;

public sealed record NativeQueuedWaveStatus(bool Bound, ulong Scans, ulong Accepted, ulong Born, ulong Rejected, ulong Retired, float? PhysicsStep);
