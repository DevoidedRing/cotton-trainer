namespace CottonTrainer.Defense.Hooking;

public sealed record NativeSpatialStatus(ulong BeamScans, ulong BeamQueries, ulong BeamCandidates, ulong BeamUnavailable, int BeamOrigins);
