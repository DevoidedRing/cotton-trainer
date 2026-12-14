namespace CottonTrainer.Defense;

public sealed record PlayerMeterObservation(ulong Player, ulong Creature, ulong Hash, float? Value, string Quality, int Visited)
{
	public bool Known
	{
		get
		{
			if (Quality == "closed_stable_unique")
			{
				return Value.HasValue;
			}
			return false;
		}
	}
}
