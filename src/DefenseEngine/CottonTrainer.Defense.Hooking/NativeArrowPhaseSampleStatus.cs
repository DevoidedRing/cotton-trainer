namespace CottonTrainer.Defense.Hooking;

public sealed record NativeArrowPhaseSampleStatus(ulong Epoch, ulong Arrow, ulong Handle, ulong Source, ulong Collision, float? ContactTime, float? BlockHorizon, float? DodgeHorizon, uint Generation, uint ForecastStatus, uint Action, uint Present)
{
	public string ForecastStatusName => ForecastStatus switch
	{
		0u => "unavailable", 
		1u => "miss", 
		2u => "hit_player", 
		3u => "occluded", 
		_ => $"status_{ForecastStatus}", 
	};

	public string PresenceName => Present switch
	{
		0u => "current_presence_unknown_cached_identity_only", 
		1u => "confirmed_in_complete_manager_scan", 
		2u => "observed_in_partial_manager_scan", 
		_ => $"present_{Present}", 
	};
}
