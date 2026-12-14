namespace CottonTrainer.Defense.Hooking;

public sealed record NativeArbitrationIdentity(ulong Source, ulong SourceGameObject, ulong Collision, ulong Snapshot, ulong MoveHash, ulong Target, ulong SourceGeneration, uint Sequence, uint Slot);
