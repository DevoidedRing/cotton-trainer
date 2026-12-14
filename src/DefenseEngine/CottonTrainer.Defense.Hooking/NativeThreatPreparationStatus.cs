namespace CottonTrainer.Defense.Hooking;

public sealed record NativeThreatPreparationStatus(bool Active, ulong Calls, ulong MeleeObserved, ulong WaveObserved, ulong Epoch, ulong Player, ulong Source, ulong Target, ulong Collision, ulong MoveHash, uint Sequence, uint Kinds, float? SecondsUntilEvent, float? HoldThreshold, ulong HoldEpoch, ulong HoldPreparations);
