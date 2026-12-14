using System;
using CottonTrainer.Defense.Features;

namespace CottonTrainer.Defense;

public sealed class TrainerSettings
{
	public int BlockVirtualKey { get; set; } = 81;

	public int DodgeVirtualKey { get; set; } = 32;

	public int BlockHoldMilliseconds { get; set; } = 250;

	public int DodgeHoldMilliseconds { get; set; } = 60;

	public int ReactionCooldownMilliseconds { get; set; } = 150;

	public int BlockReactionDelayMilliseconds { get; set; } = 50;

	public int DodgeReactionDelayMilliseconds { get; set; } = 120;

	public int ShieldStrikeReactionDelayMilliseconds { get; set; }

	public float SpeedMultiplier { get; set; } = 1f;

	public float FovOffsetDegrees { get; set; }

	public float CameraDistanceMultiplier { get; set; } = 1.5f;

	public TrainerSettings Clone()
	{
		return (TrainerSettings)MemberwiseClone();
	}

	public void Validate()
	{
		if (!IsSupportedKey(BlockVirtualKey) || !IsSupportedKey(DodgeVirtualKey) || BlockVirtualKey == DodgeVirtualKey)
		{
			throw new ArgumentException("格挡与闪避请使用不同的键盘键；不支持鼠标键、修饰键、F6–F9 或系统保留键");
		}
		int blockHoldMilliseconds = BlockHoldMilliseconds;
		bool flag = ((blockHoldMilliseconds < 20 || blockHoldMilliseconds > 1500) ? true : false);
		bool flag2 = flag;
		if (!flag2)
		{
			int dodgeHoldMilliseconds = DodgeHoldMilliseconds;
			bool flag3 = ((dodgeHoldMilliseconds < 20 || dodgeHoldMilliseconds > 500) ? true : false);
			flag2 = flag3;
		}
		bool flag4 = flag2;
		if (!flag4)
		{
			int dodgeHoldMilliseconds = ReactionCooldownMilliseconds;
			bool flag3 = ((dodgeHoldMilliseconds < 100 || dodgeHoldMilliseconds > 3000) ? true : false);
			flag4 = flag3;
		}
		if (flag4)
		{
			throw new ArgumentException("保持时间范围：格挡 20–1500 ms、闪避 20–500 ms；重复请求间隔 100–3000 ms");
		}
		blockHoldMilliseconds = BlockReactionDelayMilliseconds;
		flag4 = ((blockHoldMilliseconds < 0 || blockHoldMilliseconds > 2000) ? true : false);
		flag2 = flag4;
		if (!flag2)
		{
			int dodgeHoldMilliseconds = DodgeReactionDelayMilliseconds;
			bool flag3 = ((dodgeHoldMilliseconds < 0 || dodgeHoldMilliseconds > 2000) ? true : false);
			flag2 = flag3;
		}
		flag = flag2;
		if (!flag)
		{
			int dodgeHoldMilliseconds = ShieldStrikeReactionDelayMilliseconds;
			bool flag3 = ((dodgeHoldMilliseconds < 0 || dodgeHoldMilliseconds > 2000) ? true : false);
			flag = flag3;
		}
		if (flag)
		{
			throw new ArgumentException("自动响应延迟范围为 0–2000 ms");
		}
		FeatureValueRules.Validate(TrainerFeatureId.Speed, SpeedMultiplier);
		FeatureValueRules.Validate(TrainerFeatureId.Fov, FovOffsetDegrees);
		FeatureValueRules.Validate(TrainerFeatureId.CameraDistance, CameraDistanceMultiplier);
	}

	private static bool IsSupportedKey(int key)
	{
		bool flag = key == 32 || (key >= 48 && key <= 57) || (key >= 65 && key <= 90) || (key >= 96 && key <= 105) || (key >= 112 && key <= 116) || (key >= 121 && key <= 123) || (key >= 37 && key <= 40);
		if (!flag)
		{
			bool flag2 = (((uint)(key - 8) <= 1u || key == 13 || (uint)(key - 45) <= 1u) ? true : false);
			flag = flag2;
		}
		return flag;
	}
}
