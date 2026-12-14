using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;

namespace CottonTrainer.Defense;

internal static class ModulePatternScanner
{
	internal static List<int> FindOffsets(byte[] image, byte[] pattern, string mask, int anchorOffset, byte[] anchor)
	{
		List<int> list = new List<int>();
		if (pattern.Length == 0 || pattern.Length != mask.Length || anchor.Length != 3 || image.Length < pattern.Length)
		{
			return list;
		}
		int num;
		for (num = 0; num <= image.Length - anchor.Length; num++)
		{
			int num2 = ((ReadOnlySpan<byte>)image.AsSpan(num)).IndexOf((ReadOnlySpan<byte>)anchor);
			if (num2 < 0)
			{
				break;
			}
			num += num2;
			int num3 = num - anchorOffset;
			if (num3 >= 0 && num3 <= image.Length - pattern.Length && GameAddressResolver.Matches(image.AsSpan(num3, pattern.Length), pattern, mask))
			{
				list.Add(num3);
				if (list.Count == 2)
				{
					return list;
				}
			}
		}
		return list;
	}

	internal static long DecodeRelative32(uint instructionRva, byte[] bytes, int instructionOffset, int displacementOffset, int instructionLength)
	{
		int num = checked(instructionOffset + displacementOffset);
		if (instructionOffset < 0 || displacementOffset < 0 || instructionLength < 4 || num + 4 > bytes.Length || instructionOffset + instructionLength > bytes.Length)
		{
			throw new InvalidDataException("相对32位目标解码范围无效");
		}
		int num2 = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(num, 4));
		return checked(instructionRva + instructionOffset + instructionLength + num2);
	}
}
