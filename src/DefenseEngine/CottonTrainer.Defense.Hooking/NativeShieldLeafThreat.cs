namespace CottonTrainer.Defense.Hooking;

public sealed record NativeShieldLeafThreat(ulong Owner, ulong GameObject, ulong Target, ulong Collision, ulong Snapshot, uint Sequence, uint Consumed, ulong Epoch, ulong MoveHash);
