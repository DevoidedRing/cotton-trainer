namespace CottonTrainer.Defense.Hooking;

public sealed record NativeEarlyRollGateReceipt(int Slot, ulong Stamp, ulong Ordinal, ulong SourceGeneration, ulong AttemptId, ulong Epoch, ulong Thread, ulong? Player, ulong? PlayerGameObject, ulong? Primary, ulong? Definition, ulong? PlayerMoveHash, ulong? Pending, ulong? Submitted, ulong? GlobalPending, ulong? Branch, uint? PlayerSequence, uint Reason, uint Quality, uint Stages, float? ProcessedStick, float? SecondsUntilOn, ulong Source, ulong SourceGameObject, ulong Collision, ulong Target, ulong Snapshot, ulong SourceMoveHash, ulong? Input, ulong? Physical, uint SourceSequence, uint? QueueCount, uint? Busy)
{
	public string ReasonName => Reason switch
	{
		0u => "none", 
		1u => "disabled", 
		2u => "source", 
		3u => "manual_or_owned_input_not_clear", 
		4u => "earlier_confirmed", 
		5u => "native_rejection", 
		6u => "changed", 
		7u => "queued", 
		8u => "source_budget_already_accepted", 
		9u => "continuity_unknown", 
		10u => "capacity_full", 
		11u => "current_read_unknown", 
		12u => "heading_not_ready", 
		13u => "source_invalid", 
		14u => "timing_invalid", 
		16u => "focus_unknown", 
		17u => "focus_other", 
		18u => "prospective_witness_changed", 
		19u => "actual_source_clock_unknown", 
		20u => "actual_On_window_invalid", 
		21u => "guard_unconfirmed_prospective", 
		_ => "unknown", 
	};

	public bool ProspectiveAuthoredAttemptDomain => (Quality & 0x10) != 0;

	public bool UnknownGuardProspective => (Quality & 0x20) != 0;

	public string OpportunityClaim
	{
		get
		{
			if (!ProspectiveAuthoredAttemptDomain)
			{
				return "prospective_path_not_marked_overlap_unproven";
			}
			if (!UnknownGuardProspective)
			{
				return "authored_native_on_attempt_domain_not_eligibility_hit_or_safe";
			}
			return "authored_native_on_with_guard_unconfirmed_prospective_not_hit_or_safe";
		}
	}

	public bool CurrentIdentityKnown => (Quality & 1) != 0;

	public bool ProcessedStickKnown
	{
		get
		{
			if ((Quality & 2) != 0)
			{
				return ProcessedStick.HasValue;
			}
			return false;
		}
	}

	public bool QueuesKnown => (Quality & 4) != 0;

	public bool CurrentTimingKnown
	{
		get
		{
			if ((Quality & 8) != 0)
			{
				return SecondsUntilOn.HasValue;
			}
			return false;
		}
	}

	public bool EligibleObserved => (Stages & 2) != 0;

	public bool CandidateQueried => (Stages & 4) != 0;

	public bool CandidateAccepted => (Stages & 8) != 0;

	public bool Committed => (Stages & 0x10) != 0;

	public bool StartedObserved => (Stages & 0x20) != 0;

	public bool Rejected => (Stages & 0x40) != 0;

	public bool Retired => (Stages & 0x80) != 0;
}
