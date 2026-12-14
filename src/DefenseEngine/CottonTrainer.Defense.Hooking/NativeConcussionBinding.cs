namespace CottonTrainer.Defense.Hooking;

public sealed record NativeConcussionBinding(ulong SphereOverlap, ulong GeometryTest, ulong RadiusLerp, ulong MatrixRead, ulong Worlds, ulong HandleFromGo = 0uL, ulong BuildMatrix = 0uL, ulong UpdateGeometry = 0uL);
