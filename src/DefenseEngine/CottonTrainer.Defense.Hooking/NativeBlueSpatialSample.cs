namespace CottonTrainer.Defense.Hooking;

public sealed record NativeBlueSpatialSample(ulong Epoch, ulong Effect, ulong Source, ulong SourceGameObject, ulong Player, float[] PlayerWorld, float[] SourceWorld, float? ReferenceDistance, uint Quality);
