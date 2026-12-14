using System;

namespace CottonTrainer.Defense;

internal sealed record ResolvedSignatureCheck(string Name, uint MatchRva, byte[] Pattern, string Mask)
{
	public bool Matches(ReadOnlySpan<byte> bytes)
	{
		if (bytes.Length != Pattern.Length)
		{
			return false;
		}
		for (int i = 0; i < Pattern.Length; i++)
		{
			if (Mask[i] == 'x' && bytes[i] != Pattern[i])
			{
				return false;
			}
		}
		return true;
	}
}
