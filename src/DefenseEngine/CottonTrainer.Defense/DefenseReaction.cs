namespace CottonTrainer.Defense;

public sealed record DefenseReaction(DefenseAction Action, ulong EnemyCreature, ulong OwnerHandle, ulong MoveSequence, string Reason, ulong MoveHash = 0uL, ulong CueEffect = 0uL, string? Cue = null, ulong TriggerTime100ns = 0uL);
