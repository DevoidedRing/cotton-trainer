namespace CottonTrainer.Defense.Hooking;

public sealed record NativePreparedWaveEntry(int Slot, ulong Config, ulong Action, ulong Epoch, ulong PlayerGo, float? EmissionRemaining, float? ContactRemaining, uint Phase, uint Status, ulong PreparedEpoch, ulong EmittedInstance, uint SourceSequence = 0u)
{
	public string PhaseName => Phase switch
	{
		1u => "before_emission", 
		2u => "waiting_real_instance", 
		3u => "real_instance_received", 
		4u => "sleeping_after_observation_gap", 
		_ => "none", 
	};

	public string StatusName => Status switch
	{
		0u => "unavailable", 
		1u => "miss", 
		2u => "future", 
		3u => "current", 
		_ => $"status_{Status}", 
	};

	public bool IsActive(ulong currentEpoch)
	{
		uint phase = Phase;
		if (phase - 1 <= 1)
		{
			return Epoch == currentEpoch;
		}
		return false;
	}
}
