using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense.Logging;

internal sealed record NativeProductThreatDecision(ulong Source, ulong Collision, uint Sequence, ulong ThreatEpoch, uint BlockPhase, uint Qualification, uint Consumed, ulong MoveHash, ulong SourceGameObject, ulong TargetHandle, string SourceKind, NativeDecisionAudit? Decision, NativeEvadeAttemptStatus? EvadeAttempt);
