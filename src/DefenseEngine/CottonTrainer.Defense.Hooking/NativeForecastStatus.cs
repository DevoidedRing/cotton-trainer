using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeForecastStatus(NativeForecastWindowStatus Window, ulong Queries, ulong Unavailable, IReadOnlyList<NativeForecastEntry> Entries, NativeForecastContactFilterStatus? ContactFilter = null)
{
	public string QueryStatusName(uint status)
	{
		return status switch
		{
			0u => "unavailable", 
			1u => "miss", 
			2u => "hit_player", 
			3u => "occluded", 
			_ => $"status_{status}", 
		};
	}
}
