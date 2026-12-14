namespace CottonTrainer.Defense.Hooking;

public sealed record NativeExecutionTraceEvent(NativeExecutionTraceEventHeader Header, object Data)
{
	public string KindName => Header.Kind switch
	{
		1u => "scope_enter", 
		2u => "scope_leave", 
		3u => "prefilter", 
		4u => "candidate", 
		5u => "binding", 
		6u => "clock", 
		7u => "motion_update", 
		8u => "evade_timing", 
		9u => "hit_result", 
		10u => "defense_commit", 
		11u => "defense_window", 
		12u => "blue_counter_stage", 
		13u => "contact_state", 
		14u => "evade_intent_candidate", 
		15u => "hit_selection_receipt", 
		16u => "hit_source_snapshot", 
		_ => $"kind_{Header.Kind}", 
	};
}
