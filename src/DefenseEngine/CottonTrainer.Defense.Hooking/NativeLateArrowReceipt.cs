namespace CottonTrainer.Defense.Hooking;

public sealed record NativeLateArrowReceipt(ulong RingSequence, ulong Epoch, ulong Thread, ulong QueryToken, ulong Player, ulong PlayerGameObject, ulong Source, ulong SourceGameObject, ulong Collision, ulong Arrow, ulong ArrowHandle, ulong ArrowGeneration, ulong TargetGameObject, ulong ResponseSequence, ulong Selected, ulong Resolved, ulong When, ulong CommitReturnRaw, float CandidateEtaRaw, float ContactTimeRaw, uint Stage, uint Action, uint QueryResult, uint CurrentValidation, uint CandidateCount, uint SelectedCount, uint ResolvedCount, uint GuardProspect, uint GuardEstablished, uint GuardReason, uint GuardRecheck, uint NativeOffer, uint CommitAttempted, uint CommitReturn, uint InputEdge, uint QueueState, uint PrimaryResult, uint ReadQuality, uint SkipReason, uint ValidityFlags, uint SourceSlot, uint ArrowRosterCount, uint ManagerComplete, uint Reserved)
{
	public bool TimingValid
	{
		get
		{
			if ((ValidityFlags & 0x400) != 0 && float.IsFinite(CandidateEtaRaw))
			{
				return float.IsFinite(ContactTimeRaw);
			}
			return false;
		}
	}

	public bool TimingClaimedButUnknown
	{
		get
		{
			if ((ValidityFlags & 0x400) != 0)
			{
				if (float.IsFinite(CandidateEtaRaw))
				{
					return !float.IsFinite(ContactTimeRaw);
				}
				return true;
			}
			return false;
		}
	}

	public bool ImminentValidityFlag => (ValidityFlags & 0x800) != 0;

	public bool ImminentFlag => (ValidityFlags & 0x1000) != 0;

	public bool ImminentKnown
	{
		get
		{
			if (Stage == 1 && ImminentValidityFlag)
			{
				return TimingValid;
			}
			return false;
		}
	}

	public bool? Imminent
	{
		get
		{
			if (!ImminentKnown)
			{
				return null;
			}
			return ImminentFlag;
		}
	}

	public bool ImminentClaimedButUnknown
	{
		get
		{
			if (!ImminentFlag || (ImminentValidityFlag && Stage == 1))
			{
				if (ImminentValidityFlag)
				{
					return !ImminentKnown;
				}
				return false;
			}
			return true;
		}
	}

	public float? CandidateEta
	{
		get
		{
			if (!TimingValid)
			{
				return null;
			}
			return CandidateEtaRaw;
		}
	}

	public float? ContactTime
	{
		get
		{
			if (!TimingValid)
			{
				return null;
			}
			return ContactTimeRaw;
		}
	}

	public bool SourceValid => (ValidityFlags & 1) != 0;

	public bool ArrowValid => (ValidityFlags & 2) != 0;

	public bool TargetValid => (ValidityFlags & 4) != 0;

	public bool QueryScopeValid => (ValidityFlags & 8) != 0;

	public bool SelectedValid => (ValidityFlags & 0x10) != 0;

	public bool ResolvedValid => (ValidityFlags & 0x20) != 0;

	public bool WhenValid => (ValidityFlags & 0x40) != 0;

	public bool GuardReasonValid => (ValidityFlags & 0x80) != 0;

	public bool InputValid => (ValidityFlags & 0x100) != 0;

	public bool PrimaryValid => (ValidityFlags & 0x200) != 0;

	public bool HasArrowTuple
	{
		get
		{
			if (ArrowValid && ReadQuality == 1 && ManagerComplete == 1 && Arrow != 0L && ArrowHandle != 0L)
			{
				return ArrowGeneration != 0;
			}
			return false;
		}
	}

	public bool HasSourceTuple
	{
		get
		{
			if (SourceValid && Source != 0L && SourceGameObject != 0L && Collision != 0L)
			{
				return ResponseSequence != 0;
			}
			return false;
		}
	}

	public string StageName => NativeLateArrowReceiptNames.Stage(Stage);

	public string ActionName => NativeLateArrowReceiptNames.Action(Action);

	public uint? IntendedQueryEvent
	{
		get
		{
			uint stage = Stage;
			if (stage - 2 > 2)
			{
				return null;
			}
			return Action switch
			{
				1u => 28u, 
				2u => 25u, 
				_ => null, 
			};
		}
	}

	public string? IntendedQueryEventName => IntendedQueryEvent switch
	{
		25u => "Event25", 
		28u => "Event28", 
		_ => null, 
	};

	public bool? QueryExecuted
	{
		get
		{
			if (Stage != 3 || !QueryScopeValid || QueryToken == 0L)
			{
				return null;
			}
			switch (QueryResult)
			{
			case 0u:
				return false;
			case 1u:
			case 2u:
				return true;
			default:
				return null;
			}
		}
	}

	public string CandidateCountMeaningName
	{
		get
		{
			switch (Stage)
			{
			case 2u:
				return "not_captured_at_query_begin";
			case 3u:
				if (QueryExecuted == true)
				{
					return "native_commit_candidate_table_count_after_query_not_event_callback_count";
				}
				if (QueryExecuted == false)
				{
					return "not_captured_query_not_executed";
				}
				return "native_commit_candidate_count_query_execution_unknown";
			default:
				return "raw_stage_local_count_unknown";
			}
		}
	}

	public bool? ProductInputOwnerPresentAtSnapshot
	{
		get
		{
			if (!InputValid || (Stage != 1 && (Stage != 2 || Action != 1 || !QueryScopeValid || QueryToken == 0L)))
			{
				return null;
			}
			return InputEdge != 0;
		}
	}

	public bool? DodgeScopeInputEdgeWritten
	{
		get
		{
			uint stage = Stage;
			bool flag = stage - 3 <= 1;
			if (!flag || Action != 2 || !QueryScopeValid || QueryToken == 0L || !InputValid)
			{
				return null;
			}
			return InputEdge != 0;
		}
	}

	public string InputEdgeMeaningName
	{
		get
		{
			switch (Stage)
			{
			case 1u:
				return "product_input_owner_state_at_batch_filter";
			case 2u:
				if (Action == 1 && QueryScopeValid && QueryToken != 0L)
				{
					return "guard_product_input_owner_at_query_begin_not_new_action_edge";
				}
				if (Action == 2 && QueryScopeValid && QueryToken != 0L)
				{
					return "no_dodge_scope_edge_observation_at_query_begin";
				}
				break;
			case 3u:
			case 4u:
				if (Action == 2 && QueryScopeValid && QueryToken != 0L && InputValid && InputEdge != 0)
				{
					return "dodge_scope_input_edge_written";
				}
				if (Action == 2 && QueryScopeValid && QueryToken != 0L && InputValid)
				{
					return "valid_no_dodge_scope_input_edge_at_result_or_commit";
				}
				if (Action == 1 && QueryScopeValid && QueryToken != 0L && InputValid && InputEdge != 0)
				{
					return "guard_scope_edge_or_product_owner_ambiguous";
				}
				if (Action == 1 && QueryScopeValid && QueryToken != 0L && InputValid)
				{
					return "valid_no_guard_scope_edge_or_product_owner";
				}
				break;
			}
			return "input_edge_semantics_unknown_or_not_valid";
		}
	}

	public string QueryResultName => NativeLateArrowReceiptNames.QueryResult(QueryResult);

	public string CurrentValidationName => NativeLateArrowReceiptNames.CurrentValidation(CurrentValidation);

	public string GuardReasonName => NativeLateArrowReceiptNames.GuardReason(GuardReason);

	public string NativeOfferName => NativeLateArrowReceiptNames.NativeOffer(NativeOffer);

	public string ReadQualityName => NativeLateArrowReceiptNames.ReadQuality(ReadQuality);

	public string SkipReasonName => NativeLateArrowReceiptNames.SkipReason(SkipReason);
}
