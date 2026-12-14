namespace CottonTrainer.Defense.Hooking;

public sealed record NativeEvadeAttemptStatus(ulong PlayerState, ulong PlayerMoveHash, uint PlayerSequence, uint Stage)
{
	public string StageName => Stage switch
	{
		0u => "waiting_native_candidate", 
		1u => "offered_waiting_native_action", 
		2u => "native_action_changed_or_queued", 
		3u => "holding_for_native_candidate", 
		4u => "native_evade_queued_not_started", 
		6u => "native_evade_target_started", 
		_ => "unknown", 
	};
}
