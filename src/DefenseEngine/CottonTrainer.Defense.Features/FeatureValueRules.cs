using System;

namespace CottonTrainer.Defense.Features;

public static class FeatureValueRules
{
	public static void Validate(TrainerFeatureId id, float value)
	{
		switch (id)
		{
		case TrainerFeatureId.Speed:
		{
			bool flag = !float.IsFinite(value);
			if (!flag)
			{
				bool flag2 = ((value < 0.25f || value > 5f) ? true : false);
				flag = flag2;
			}
			if (flag)
			{
				throw new ArgumentException("变速倍率范围为 0.25–5");
			}
			break;
		}
		case TrainerFeatureId.Fov:
		{
			bool flag = !float.IsFinite(value);
			if (!flag)
			{
				bool flag2 = ((value < -20f || value > 60f) ? true : false);
				flag = flag2;
			}
			if (flag)
			{
				throw new ArgumentException("FOV 偏移范围为 -20°–60°");
			}
			break;
		}
		case TrainerFeatureId.CameraDistance:
		{
			bool flag = !float.IsFinite(value);
			if (!flag)
			{
				bool flag2 = ((value < 0.5f || value > 3f) ? true : false);
				flag = flag2;
			}
			if (flag)
			{
				throw new ArgumentException("相机距离倍率范围为 0.5–3");
			}
			break;
		}
		default:
			throw new ArgumentException("此功能不接受数值", "id");
		}
	}
}
