namespace CottonTrainer.Defense.Hooking;

public sealed record NativeSpatialBinding(ulong ResolveGameObject, ulong FactionHostile, ulong BeamFilterInit, ulong BeamQuery, ulong BeamFilter, ulong BeamInit, ulong BeamPose, ulong BeamIgnoredObject = 0uL, ulong BeamEmitterTransform = 0uL, ulong BeamFindArrow = 0uL, ulong BeamChaseInit = 0uL, ulong BeamChaseScriptInit = 0uL, ulong BeamChaseScriptUpdate = 0uL, ulong BeamChasePlayerScriptInit = 0uL, ulong BeamChasePlayerScriptUpdate = 0uL, ulong BeamContactResolve = 0uL);
