namespace CottonTrainer.Defense.Hooking;

public sealed record NativeBlockRuleEvidence(ulong SnapshotMoveHash, uint SnapshotSequence, uint RuleIndex, ulong Rule, ulong HitFlags, ulong ExcludedHitFlags, ulong PartFlags, ulong ExposedSide, ulong Attributes);
