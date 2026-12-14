namespace CottonTrainer.Defense.Hooking;

public sealed record NativeRangedThreat(ulong Arrow, ulong Handle, ulong SourceCreature, ulong SourceGameObject, ulong TargetGameObject, ulong Collision, ulong Epoch, float?[] World, ulong HitFlags, uint CollisionFlags, uint Phase, uint Qualification, uint Reason, ulong Side)
{
	public string PhaseName => Phase switch
	{
		1u => "ready", 
		2u => "suppressed", 
		3u => "holding", 
		4u => "waiting_contact_window", 
		5u => "waiting_player_qualification", 
		6u => "dodge_requested", 
		_ => "none", 
	};

	public string ReasonName => Reason switch
	{
		19u => "waiting_contact", 
		27u => "window_unavailable", 
		28u => "contact_miss", 
		29u => "occluded", 
		30u => "waiting_contact", 
		_ => $"reason_{Reason}", 
	};
}
