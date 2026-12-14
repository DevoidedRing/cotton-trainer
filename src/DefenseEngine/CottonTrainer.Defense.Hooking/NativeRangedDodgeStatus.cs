namespace CottonTrainer.Defense.Hooking;

public sealed record NativeRangedDodgeStatus(ulong Requests, ulong RequestEpoch, ulong Arrow, ulong Handle, ulong SourceCreature, ulong SourceGameObject, ulong TargetGameObject, ulong Collision, float?[] DirectionSource, uint Phase, uint Reason);
