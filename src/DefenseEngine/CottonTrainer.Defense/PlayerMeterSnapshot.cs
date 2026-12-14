using System.Collections.Generic;

namespace CottonTrainer.Defense;

public sealed record PlayerMeterSnapshot(ulong Player, ulong Creature, string Quality, int Visited, IReadOnlyList<PlayerMeterValue> Meters)
{
	public bool Known => Quality == "closed_stable_unique";
}
