namespace CottonTrainer.Defense.Features;

public sealed record TrainerFeatureCommand(TrainerFeatureId Id, bool Enabled, float? Value = null);
