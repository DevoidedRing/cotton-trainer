using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeDodgeStatus(ulong InputUpdates, ulong StickSamples, ulong BlockRequests, ulong DodgeRequests, uint LastAction, ulong DirectionRestores, ulong DirectionDeferrals, ulong QualificationQueries, bool OwnedDirection, float? DirectionX, float? DirectionY, ulong ActiveMoveHash, uint LastHitEvadeResult, IReadOnlyList<NativeDodgeThreat> Threats, NativeMotionStatus? Motion = null, ulong DecisionChanges = 0uL, NativeActionUpdateStatus? ActionUpdate = null);
