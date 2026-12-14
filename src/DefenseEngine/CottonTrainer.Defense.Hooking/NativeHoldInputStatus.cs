using System;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeHoldInputStatus(ulong Samples, ulong Epoch, ulong Input, ulong Branch, float? Age, float? DefaultThreshold, float? Value, ushort HoldHalf, byte Valid, uint NativeReason)
{
	public float? EffectiveThreshold
	{
		get
		{
			float num = (float)BitConverter.UInt16BitsToHalf(HoldHalf);
			if (num != -1f)
			{
				if (!float.IsFinite(num))
				{
					return null;
				}
				return num;
			}
			if ((Valid & 2) == 0)
			{
				return null;
			}
			return DefaultThreshold;
		}
	}
}
