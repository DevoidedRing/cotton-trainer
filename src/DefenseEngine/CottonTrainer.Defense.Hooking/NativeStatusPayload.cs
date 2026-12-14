using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeStatusPayload(uint BaseTotal, uint ConditionalTotal, uint Captured, uint Quality, IReadOnlyList<NativeStatusPayloadEntry> Entries)
{
	public bool HasObservedEntry => Entries.Count != 0;

	public string Claim => "payload_observed_not_application_proof";

	public const uint Present = 1u;

	public const uint HeaderRead = 2u;

	public const uint ReadFailed = 4u;

	public const uint Truncated = 8u;

	public const uint Nonfinite = 16u;

	public const uint ConditionalUnevaluated = 32u;

	public const uint NoSafeRead = 64u;

	public const uint BadCount = 128u;

	[CompilerGenerated]
	private NativeStatusPayload(NativeStatusPayload original)
	{
		BaseTotal = original.BaseTotal;
		ConditionalTotal = original.ConditionalTotal;
		Captured = original.Captured;
		Quality = original.Quality;
		Entries = original.Entries;
	}
}
