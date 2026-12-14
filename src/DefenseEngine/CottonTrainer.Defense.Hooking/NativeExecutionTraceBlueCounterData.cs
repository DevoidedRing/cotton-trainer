namespace CottonTrainer.Defense.Hooking;

public sealed record NativeExecutionTraceBlueCounterData(uint Stage, uint Quality, ulong? Effect, ulong? SourceGameObject, ulong? CurrentTarget, ulong? TargetHandle, ulong? Branch, ulong? ResolvedMove, ulong? WhenResource, ulong? PlayerMove, ulong? PlayerMoveHash, ulong? InputMask, ulong? InputHistory, ulong? OriginalCandidateResult, float?[] PlayerWorld, float?[] SourceWorld, float?[] PlayerFacing, float?[] SourceFacing, uint? CandidateEvent, uint? CandidateMode, uint? Selection, bool? ResolvedShield, bool? WhenPreviewPassed, uint? PlayerMoveSequence, uint? OpportunityKind = null)
{
	public string StageName => Stage switch
	{
		1u => "second_tap_published", 
		2u => "accepted_candidate", 
		3u => "action_started", 
		_ => "unknown", 
	};

	public string Opportunity
	{
		get
		{
			switch (OpportunityKind)
			{
			case null:
			case 1u:
				return "blue_cue";
			case 2u:
				return "enemy_guard";
			default:
				return "unknown";
			}
		}
	}

	public string Claim
	{
		get
		{
			if (OpportunityKind != 2)
			{
				return "native_blue_stage_observed_not_reach_or_interrupt_proof";
			}
			return "native_shield_stage_observed_not_hit_or_guard_break_proof";
		}
	}
}
