using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;

namespace CottonTrainer.Defense.Hooking;

internal static class NativeRefreshBoundaryReader
{
	internal const int HeaderBytes = 64;

	internal const int RecordBytes = 512;

	internal const int Capacity = 32;

	internal const int StateBytes = 16448;

	private static ulong U64(byte[] b, int at)
	{
		return BinaryPrimitives.ReadUInt64LittleEndian(b.AsSpan(at));
	}

	private static uint U32(byte[] b, int at)
	{
		return BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(at));
	}

	private static float? F32(byte[] b, int at)
	{
		float num = BitConverter.ToSingle(b, at);
		if (!float.IsFinite(num))
		{
			return null;
		}
		return num;
	}

	internal static NativeRefreshBoundaryStatus Parse(byte[] raw, ulong revisionAfter)
	{
		if (raw.Length != 16448)
		{
			throw new ArgumentException("refresh boundary footer size", "raw");
		}
		ulong num = U64(raw, 0);
		ulong num2 = U64(raw, 8);
		uint num3 = U32(raw, 48);
		uint num4 = U32(raw, 52);
		uint num5 = U32(raw, 56);
		List<NativeRefreshBoundaryReceipt> list = new List<NativeRefreshBoundaryReceipt>(32);
		bool flag = (num & 1) != 0L || revisionAfter != num;
		uint num6 = 0u;
		if (!flag && num5 == 1 && num4 <= 32 && num3 < 32 && num == num2 * 2)
		{
			for (int i = 0; i < 32; i++)
			{
				int at = 64 + i * 512;
				ulong num7 = U64(raw, at);
				ulong num8 = U64(raw, at + 8);
				if (num7 == 0L && num8 == 0L)
				{
					continue;
				}
				if ((num7 & 1) != 0L)
				{
					flag = true;
					continue;
				}
				bool flag2 = num8 == 0L || num8 > num2 || num7 != num8 * 2 || U32(raw, at + 56) != 1 || U32(raw, at + 60) >= 64 || U32(raw, at + 64) > 13;
				uint num9;
				if (!flag2)
				{
					num9 = U32(raw, at + 68);
					bool flag3 = ((num9 < 1 || num9 > 3) ? true : false);
					flag2 = flag3;
				}
				if (flag2 || num2 - num8 >= 32)
				{
					num6++;
					continue;
				}
				uint num10 = U32(raw, at + 440);
				uint num11 = U32(raw, at + 444);
				bool flag4 = (U32(raw, at + 508) & 4) != 0;
				ulong epoch = U64(raw, at + 16);
				ulong priorEpoch = U64(raw, at + 24);
				ulong thread = U64(raw, at + 32);
				ulong player = U64(raw, at + 40);
				ulong input = U64(raw, at + 48);
				uint slot = U32(raw, at + 60);
				uint reason = U32(raw, at + 64);
				uint stage = U32(raw, at + 68);
				ulong source = U64(raw, at + 72);
				ulong sourceGameObject = U64(raw, at + 80);
				ulong collision = U64(raw, at + 88);
				ulong snapshot = U64(raw, at + 96);
				ulong moveHash = U64(raw, at + 104);
				ulong target = U64(raw, at + 112);
				uint sequence = U32(raw, at + 120);
				uint sourceKind = U32(raw, at + 124);
				ulong[] dynamicFacts = (from num12 in Enumerable.Range(0, 6)
					select U64(raw, at + 128 + num12 * 8)).ToArray();
				NativeRefreshContactWitness before = Contact(176);
				NativeRefreshContactWitness fresh = Contact(232);
				NativeRefreshHeadingWitness heading = new NativeRefreshHeadingWitness(U64(raw, at + 288), U64(raw, at + 296), U64(raw, at + 304), U64(raw, at + 312), U64(raw, at + 320), U64(raw, at + 328), U64(raw, at + 336), U64(raw, at + 344), U64(raw, at + 352), U32(raw, at + 360), U32(raw, at + 364));
				float?[] sourceCurrent = Vec(368, (num10 & 1) != 0);
				float?[] targetCurrent = Vec(380, (num10 & 4) != 0);
				float?[] sourcePrevious = Vec(392, (num10 & 2) != 0);
				float?[] targetPrevious = Vec(404, (num10 & 8) != 0);
				num9 = num11 & 0xFF;
				float?[] sourceVelocity = Vec(416, (num9 >= 1 && num9 <= 3) || (flag4 && (num10 & 1) != 0));
				num9 = (num11 >> 8) & 0xFF;
				list.Add(new NativeRefreshBoundaryReceipt(num7, num8, epoch, priorEpoch, thread, player, input, 1u, slot, reason, stage, source, sourceGameObject, collision, snapshot, moveHash, target, sequence, sourceKind, dynamicFacts, before, fresh, heading, new NativeRefreshPairWitness(sourceCurrent, targetCurrent, sourcePrevious, targetPrevious, sourceVelocity, Vec(428, (num9 >= 1 && num9 <= 3) || (flag4 && (num10 & 4) != 0)), num10, num11), U64(raw, at + 448), U64(raw, at + 456), U32(raw, at + 464), U32(raw, at + 468), U64(raw, at + 472), U64(raw, at + 480), U32(raw, at + 488), U64(raw, at + 496), U32(raw, at + 504), U32(raw, at + 508)));
				NativeRefreshContactWitness Contact(int offset)
				{
					return new NativeRefreshContactWitness(U64(raw, at + offset), U64(raw, at + offset + 8), U64(raw, at + offset + 16), F32(raw, at + offset + 24), F32(raw, at + offset + 28), F32(raw, at + offset + 32), F32(raw, at + offset + 36), U32(raw, at + offset + 40), U32(raw, at + offset + 44), U32(raw, at + offset + 48), U32(raw, at + offset + 52));
				}
				float?[] Vec(int offset, bool known)
				{
					if (known)
					{
						return new float?[3]
						{
							F32(raw, at + offset),
							F32(raw, at + offset + 4),
							F32(raw, at + offset + 8)
						};
					}
					return new float?[3];
				}
			}
		}
		else if (!flag && num5 != 0)
		{
			num6++;
		}
		return new NativeRefreshBoundaryStatus(num, num2, U64(raw, 16), U64(raw, 24), U64(raw, 32), U64(raw, 40), num3, num4, num5, list.OrderBy((NativeRefreshBoundaryReceipt x) => x.Ordinal).ToArray(), flag, num6);
	}
}
