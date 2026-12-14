namespace CottonTrainer.Defense.Hooking;

public sealed record NativeCompletedPhysicalStatus(bool Bound, ulong Calls, ulong Hits, ulong Unavailable, ulong Epoch, ulong Source, ulong Collision, float? Fraction, uint Part, bool CurveBound = false, ulong CurveCalls = 0uL, ulong CurveCached = 0uL, ulong CurveUnavailable = 0uL);
