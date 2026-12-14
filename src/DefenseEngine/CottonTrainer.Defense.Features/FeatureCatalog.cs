using System;
using System.Collections.Generic;

namespace CottonTrainer.Defense.Features;

public static class FeatureCatalog
{
	public static IReadOnlyList<FeatureDescriptor> All { get; } = Array.AsReadOnly(new FeatureDescriptor[12]
	{
		new FeatureDescriptor(TrainerFeatureId.FreezeHealth, "freeze_health", 1, FeatureCategory.Convenience, FeatureBehavior.Patch),
		new FeatureDescriptor(TrainerFeatureId.AutoBlock, "auto_block", 2, FeatureCategory.Defense, FeatureBehavior.DefenseMask),
		new FeatureDescriptor(TrainerFeatureId.ForceParry, "force_parry", 3, FeatureCategory.Defense, FeatureBehavior.DefenseMask),
		new FeatureDescriptor(TrainerFeatureId.AutoDodge, "auto_dodge", 4, FeatureCategory.Defense, FeatureBehavior.DefenseMask),
		new FeatureDescriptor(TrainerFeatureId.ForceEvade, "force_evade", 5, FeatureCategory.Defense, FeatureBehavior.DefenseMask),
		new FeatureDescriptor(TrainerFeatureId.EarlyRoll, "early_roll", 6, FeatureCategory.Defense, FeatureBehavior.DefenseMask),
		new FeatureDescriptor(TrainerFeatureId.ShieldStrike, "shield_strike", 7, FeatureCategory.Defense, FeatureBehavior.DefenseMask),
		new FeatureDescriptor(TrainerFeatureId.Speed, "speed", 8, FeatureCategory.Convenience, FeatureBehavior.Patch),
		new FeatureDescriptor(TrainerFeatureId.CameraDistance, "camera_distance", 9, FeatureCategory.Convenience, FeatureBehavior.Patch),
		new FeatureDescriptor(TrainerFeatureId.Fov, "fov", 10, FeatureCategory.Convenience, FeatureBehavior.Patch),
		new FeatureDescriptor(TrainerFeatureId.AutoQte, "auto_qte", 11, FeatureCategory.Convenience, FeatureBehavior.InputAdapter),
		new FeatureDescriptor(TrainerFeatureId.AutoExecute, "auto_execute", 12, FeatureCategory.Convenience, FeatureBehavior.InputAdapter)
	});
}
