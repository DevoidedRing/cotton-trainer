using CottonTrainer.Defense.Features;

namespace CottonTrainer.Defense;

public sealed record ConvenienceSettings
{
	public bool FreezeHealth { get; init; }

	public bool AutoQte { get; init; }

	public bool AutoExecute { get; init; }

	public bool AutoExecuteAvailable { get; init; } = true;

	public bool SpeedAvailable { get; init; } = true;

	public bool SpeedEnabled { get; init; }

	public float SpeedMultiplier { get; init; } = 1f;

	public bool FovEnabled { get; init; }

	public float FovOffsetDegrees { get; init; }

	public bool CameraDistanceEnabled { get; init; }

	public float CameraDistanceMultiplier { get; init; } = 1.5f;

	public void Validate()
	{
		FeatureValueRules.Validate(TrainerFeatureId.Speed, SpeedMultiplier);
		FeatureValueRules.Validate(TrainerFeatureId.Fov, FovOffsetDegrees);
		FeatureValueRules.Validate(TrainerFeatureId.CameraDistance, CameraDistanceMultiplier);
	}
}
