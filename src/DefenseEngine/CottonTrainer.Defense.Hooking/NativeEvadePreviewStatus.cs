using System.Collections.Generic;
using System.Linq;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeEvadePreviewStatus(ulong Queries, ulong Rejected, ulong Unavailable, ulong Reseeds, ulong LastEpoch, uint LastResult, uint LastTested, ulong LastSource, ulong LastCollision, IReadOnlyList<uint> Choices, bool Enabled, uint LastUnavailableFlags = 0u)
{
	public IReadOnlyList<string> UnavailableReasons => (from x in new(uint, string)[9]
		{
			(1u, "context_or_source_invalid"),
			(2u, "native_direction_unavailable"),
			(4u, "forecast_helpers_missing"),
			(8u, "player_action_system_missing"),
			(16u, "resource_walk_truncated"),
			(32u, "native_modifier_test_unavailable"),
			(64u, "no_eligible_dodge_window"),
			(128u, "no_modifier_tested"),
			(256u, "dodge_window_end_invalid")
		}
		where (LastUnavailableFlags & x.Item1) != 0
		select x.Item2).ToArray();
}
