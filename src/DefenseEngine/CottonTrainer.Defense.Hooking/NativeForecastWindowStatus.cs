namespace CottonTrainer.Defense.Hooking;

public sealed record NativeForecastWindowStatus(ulong Epoch, ulong Player, ulong BlockMove, ulong DodgeMove, float? BlockOn, float? BlockOff, float? DodgeOn, float? DodgeOff, uint BlockCount, uint DodgeCount, uint Status, uint Visited)
{
	public string StatusName => Status switch
	{
		0u => "unavailable", 
		1u => "ready", 
		2u => "truncated", 
		_ => $"status_{Status}", 
	};
}
