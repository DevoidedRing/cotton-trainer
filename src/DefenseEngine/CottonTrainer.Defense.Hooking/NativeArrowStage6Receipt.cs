namespace CottonTrainer.Defense.Hooking;

public sealed record NativeArrowStage6Receipt(ulong RingSequence, ulong Epoch, ulong AttemptToken, ulong QueryToken, ulong Source, ulong RequestEpoch, ulong TargetGameObject, ulong Collision, ulong SourceSequence, ulong Arrow, ulong ArrowHandle, ulong ArrowGeneration, ulong SavedState, ulong SavedHash, ulong CurrentState, ulong CurrentHash, ulong Pending, ulong Submitted, ulong GlobalPending, ulong SelectedBranch, ulong SelectedWhen, uint DisplacementState, float? Eta, float? ProtectionOn, float? ProtectionOff, float? CurrentClock, uint SavedSequence, uint CurrentSequence, uint Event, uint Reason, int Changed, uint ScopeResult, int Committed, int Coverage, uint MotionPhase, uint LeaseResult, uint LeaseReason, uint EtaQuality, uint Event25Count, uint IdentityQuality, uint Flags)
{
	public bool FollowupPending => (Flags & 1) != 0;

	public bool FollowupConsumed => (Flags & 2) != 0;

	public bool GlobalScope => (Flags & 4) != 0;

	public bool Event25Reached => (Flags & 8) != 0;

	public bool InputEdgeWritten => (Flags & 0x10) != 0;

	public bool InputGetterSeen => (Flags & 0x20) != 0;

	public bool ScopeTraceValid => (Flags & 0x40) != 0;

	public bool PendingValid => (Flags & 0x80) != 0;

	public bool SubmittedValid => (Flags & 0x100) != 0;

	public bool GlobalPendingValid => (Flags & 0x200) != 0;

	public bool SavedStateValid => (Flags & 0x400) != 0;

	public bool CurrentStateValid => (Flags & 0x800) != 0;

	public bool CoverageValid => (Flags & 0x1000) != 0;

	public int? CoverageValue
	{
		get
		{
			if (!CoverageValid || (Coverage != 0 && Coverage != 1))
			{
				return null;
			}
			return Coverage;
		}
	}

	public bool? CoverageCovered => CoverageValue switch
	{
		0 => false, 
		1 => true, 
		_ => null, 
	};

	public bool EtaValid => (Flags & 0x2000) != 0;

	public bool ProtectionWindowValid => (Flags & 0x4000) != 0;

	public bool ArrowIdentityValid => (Flags & 0x8000) != 0;

	public bool ArrowIdentityAmbiguous => (Flags & 0x10000) != 0;

	public bool ManagerListClosed => (Flags & 0x20000) != 0;

	public bool ScopeMatched => (Flags & 0x40000) != 0;

	public bool ScopeNoMatch => (Flags & 0x80000) != 0;

	public bool CandidateOverflow => (Flags & 0x100000) != 0;

	public bool LogGap => (Flags & 0x200000) != 0;

	public bool LeaseValid => (Flags & 0x400000) != 0;

	public bool DisplacementValid => (Flags & 0x800000) != 0;

	public bool TargetGameObjectValid => (Flags & 0x1000000) != 0;

	public bool CurrentClockValid => (Flags & 0x2000000) != 0;

	public bool ProtectionWindowValuesKnown
	{
		get
		{
			if (ProtectionWindowValid && CurrentClockValid && ProtectionOn.HasValue && ProtectionOff.HasValue)
			{
				return CurrentClock.HasValue;
			}
			return false;
		}
	}

	public bool InputEdgeAvailable => (Flags & 0x4000000) != 0;

	public bool InputEdgeUnavailable => (Flags & 0x8000000) != 0;

	public bool ChangedValid => (Flags & 0x10000000) != 0;

	public bool CommittedValid => (Flags & 0x20000000) != 0;

	public bool AttemptTokenValid => (Flags & 0x40000000) != 0;

	public bool RequestEpochValid => (Flags & 0x80000000u) != 0;

	public byte ArrowIdentitySlot => (byte)(IdentityQuality >> 8);

	public byte ArrowIdentityQualityCode => (byte)IdentityQuality;

	public ulong? ParentAttemptToken
	{
		get
		{
			uint num = Event;
			bool flag = num - 3 <= 1;
			if (!flag || !AttemptTokenValid)
			{
				return null;
			}
			return AttemptToken;
		}
	}

	public ulong? CurrentScopeEpoch
	{
		get
		{
			if (Event != 3 || Epoch == 0L)
			{
				return null;
			}
			return Epoch;
		}
	}

	public ulong? CurrentScopeQueryToken
	{
		get
		{
			if (Event != 3 || QueryToken == 0L)
			{
				return null;
			}
			return QueryToken;
		}
	}

	public ulong? CurrentScopeRequestEpoch
	{
		get
		{
			if (Event != 3 || !RequestEpochValid)
			{
				return null;
			}
			return RequestEpoch;
		}
	}

	public string ArrowIdentityQualityName => ArrowIdentityQualityCode switch
	{
		0 => "unknown", 
		1 => "manager_roster_unavailable", 
		2 => "no_unique_valid_pointer_handle_generation", 
		3 => "ambiguous", 
		4 => "exact", 
		_ => $"quality_{ArrowIdentityQualityCode}", 
	};

	public bool HasCompleteArrowIdentity
	{
		get
		{
			if (ArrowIdentityValid && !ArrowIdentityAmbiguous && ArrowIdentityQualityCode == 4 && Arrow != 0L && ArrowHandle != 0L)
			{
				return ArrowGeneration != 0;
			}
			return false;
		}
	}

	public uint InvalidFlaggedFloatCount => (uint)(((EtaValid && !Eta.HasValue) ? 1 : 0) + ((ProtectionWindowValid && !ProtectionOn.HasValue) ? 1 : 0) + ((ProtectionWindowValid && !ProtectionOff.HasValue) ? 1 : 0) + ((CurrentClockValid && !CurrentClock.HasValue) ? 1 : 0));

	public bool ScopeEndCandidateReasonKnown
	{
		get
		{
			if (Event == 3)
			{
				return (ScopeResult & 0xFF) < 253;
			}
			return false;
		}
	}

	public byte? ScopeEndCandidateReasonCode
	{
		get
		{
			if (!ScopeEndCandidateReasonKnown)
			{
				return null;
			}
			return (byte)(ScopeResult & 0xFF);
		}
	}

	public ushort? ScopeEndTracePrefilters
	{
		get
		{
			if (Event != 3 || ((ScopeResult >> 8) & 0xFFF) == 4095)
			{
				return null;
			}
			return (ushort)((ScopeResult >> 8) & 0xFFF);
		}
	}

	public ushort? ScopeEndTraceCandidateCount
	{
		get
		{
			if (Event != 3 || ((ScopeResult >> 20) & 0xFFF) == 4095)
			{
				return null;
			}
			return (ushort)((ScopeResult >> 20) & 0xFFF);
		}
	}

	public int? ChangedValue
	{
		get
		{
			if (Event == 3 || !ChangedValid)
			{
				return null;
			}
			return Changed;
		}
	}

	public string EventName => Event switch
	{
		1u => "stage6_start", 
		2u => "stage6_replan", 
		3u => "natural_scope_end", 
		4u => "cleanup", 
		_ => $"event_{Event}", 
	};

	public string StateObservationTime
	{
		get
		{
			switch (Event)
			{
			case 1u:
			case 2u:
				return "stage6_transition_gate_epoch_snapshot";
			case 3u:
				return "natural_scope_snapshot";
			case 4u:
				return "inherited_previous_receipt_snapshot_time_unknown";
			default:
				return "unknown";
			}
		}
	}

	public string ReasonName => Reason switch
	{
		0u => "none", 
		1u => "covered", 
		2u => "coverage_zero", 
		3u => "coverage_unknown", 
		4u => "action_changed", 
		5u => "pending_lost", 
		6u => "contact_unknown", 
		7u => "displacement_active", 
		8u => "cleanup", 
		9u => "scope_no_match", 
		10u => "scope_reached", 
		11u => "event25_callback_missing", 
		12u => "event25_rejected", 
		13u => "event25_accepted", 
		14u => "event25_not_reached", 
		15u => "scope_trace_unknown", 
		_ => $"reason_{Reason}", 
	};
}
