using System;
using System.Collections.Generic;
using System.Linq;

namespace CottonTrainer.Defense;

public static class PatchedCodeView
{
	private static (ulong Address, byte[] Original)[] _ranges = Array.Empty<(ulong, byte[])>();

	public static void Set(IEnumerable<(ulong Address, byte[] Original)> ranges)
	{
		_ranges = ranges.Where(r => r.Address != 0 && r.Original != null && r.Original.Length > 0).ToArray();
	}

	public static IReadOnlyList<(ulong Address, byte[] Original)> Ranges => _ranges;

	internal static void Apply(ulong address, Span<byte> destination)
	{
		(ulong Address, byte[] Original)[] ranges = _ranges;
		if (ranges.Length == 0 || destination.IsEmpty) return;
		ulong end = address + (ulong)destination.Length;
		foreach ((ulong a, byte[] b) in ranges)
		{
			ulong rEnd = a + (ulong)b.Length;
			if (a >= end || rEnd <= address) continue;
			ulong from = Math.Max(a, address), to = Math.Min(rEnd, end);
			for (ulong x = from; x < to; x++) destination[(int)(x - address)] = b[(int)(x - a)];
		}
	}
}