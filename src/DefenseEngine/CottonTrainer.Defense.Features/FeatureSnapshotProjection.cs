using System;
using System.Collections.Generic;
using System.Linq;

namespace CottonTrainer.Defense.Features;

public static class FeatureSnapshotProjection
{
	public static IReadOnlyList<FeatureStatus> Project(TrainerSnapshot snapshot)
	{
		return Array.AsReadOnly(FeatureCatalog.All.Select((FeatureDescriptor d) => Project(snapshot, d)).ToArray());
	}

	private unsafe static FeatureStatus Project(TrainerSnapshot s, FeatureDescriptor d)
	{
		if (d.Category == FeatureCategory.Defense)
		{
			object obj = d.Id switch
			{
				TrainerFeatureId.AutoBlock => (s.AutomaticBlock, 1u), 
				TrainerFeatureId.AutoDodge => (s.AutomaticDodge, 2u), 
				TrainerFeatureId.ShieldStrike => (s.AutomaticShieldStrike, 4u), 
				TrainerFeatureId.EarlyRoll => (s.EarlyNoEvadeRollExperiment, 8u), 
				TrainerFeatureId.ForceEvade => (s.ForceNoEvadeCoverage, 16u), 
				TrainerFeatureId.ForceParry => (s.ForceParryCoverage, 32u), 
				_ => throw new ArgumentOutOfRangeException(), 
			};
			bool item = ((ValueTuple<bool, uint>*)(&obj))->Item1;
			uint item2 = ((ValueTuple<bool, uint>*)(&obj))->Item2;
			DefenseActivationStatus defenseActivation = s.DefenseActivation;
			bool? running = (((object)defenseActivation != null) ? new bool?((defenseActivation.ObservedMask & item2) != 0) : ((bool?)null));
			if (d.Id == TrainerFeatureId.EarlyRoll && s.EarlyNoEvadeRollStateUnknown)
			{
				running = null;
			}
			return new FeatureStatus(d.Id, item, s.CanEnableFeatures, running, !running.HasValue);
		}
		ConvenienceSettings convenience = s.Convenience;
		bool? flag = (((object)convenience != null) ? new bool?(d.Id switch
		{
			TrainerFeatureId.Speed => s.CanEnableFeatures && convenience.SpeedAvailable, 
			TrainerFeatureId.AutoExecute => s.CanEnableFeatures && convenience.AutoExecuteAvailable, 
			_ => s.CanEnableFeatures, 
		}) : ((bool?)null));
		bool? available = flag;
		flag = (((object)convenience != null) ? new bool?(d.Id switch
		{
			TrainerFeatureId.FreezeHealth => convenience.FreezeHealth, 
			TrainerFeatureId.Speed => convenience.SpeedEnabled, 
			TrainerFeatureId.CameraDistance => convenience.CameraDistanceEnabled, 
			TrainerFeatureId.Fov => convenience.FovEnabled, 
			TrainerFeatureId.AutoQte => convenience.AutoQte, 
			TrainerFeatureId.AutoExecute => convenience.AutoExecute, 
			_ => throw new ArgumentOutOfRangeException(), 
		}) : ((bool?)null));
		bool? running2 = flag;
		return new FeatureStatus(d.Id, null, available, running2, !running2.HasValue);
	}
}
