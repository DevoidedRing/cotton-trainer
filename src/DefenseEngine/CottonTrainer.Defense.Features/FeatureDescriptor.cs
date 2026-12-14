namespace CottonTrainer.Defense.Features;

public sealed record FeatureDescriptor(TrainerFeatureId Id, string Key, int HotkeyId, FeatureCategory Category, FeatureBehavior Behavior);
