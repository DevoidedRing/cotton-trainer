namespace CottonTrainer.Defense.Hooking;

public sealed record NativeForecastEntry(ulong Arrow, ulong Handle, ulong Body, ulong Object, ulong Part, float? Fraction, float? ContactTime, float? WindowOn, float? WindowOff, uint Status, uint Action)
{
	public string StatusName => Status switch
	{
		0u => "unavailable", 
		1u => "miss", 
		2u => "hit_player", 
		3u => "occluded", 
		_ => $"status_{Status}", 
	};
}
