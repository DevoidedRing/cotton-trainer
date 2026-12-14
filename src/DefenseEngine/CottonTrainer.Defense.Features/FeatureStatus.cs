namespace CottonTrainer.Defense.Features;

public sealed record FeatureStatus(TrainerFeatureId Id, bool? Requested, bool? Available, bool? Running, bool Unknown);
