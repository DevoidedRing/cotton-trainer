namespace CottonTrainer.Defense.Hooking;

public sealed record NativeParryWindowReceipt(ulong RingSequence, ulong Epoch, ulong RequestEpoch, ulong Source, ulong Collision, ulong? Arrow, ulong? Handle, ulong Player, ulong Branch, ulong Resolved, ulong Move, ulong Animation, ulong EventBranch, ulong When, ulong LimitingStack, uint Sequence, uint Action, uint Selection, uint CandidateAccepted, uint FinalCommitKnown, uint FinalCommit, uint TraceReason, uint TraceQuality, uint TraceFlags, uint TraceVisited, uint Event66Count, uint WhenMatchCount, uint IntervalCount, uint ZeroOnCount, ushort RawOn, ushort RawOff, ushort StackRawOn, ushort StackRawOff, ushort RawSpeed, ushort SpeedKnown, float? Contact, float? BlockOn, float? BlockOff, float? Duration, float? DurationUpper, float? Rate, float? NormalizedOn, float? NormalizedOff, float? ConvertedOn, float? ConvertedOff, float? EffectiveOff, float? StackConvertedOn, float? StackConvertedOff)
{
	public bool NonArrowSource => (TraceFlags & 0x100) != 0;

	public string SourceFamily
	{
		get
		{
			if (!NonArrowSource && Arrow.HasValue)
			{
				return "arrow";
			}
			return "sourceFamily_unknown";
		}
	}

	public bool ResourceWindowPresent => (TraceFlags & 1) != 0;

	public bool TraceTruncated
	{
		get
		{
			if ((TraceFlags & 2) == 0)
			{
				return TraceReason == 4;
			}
			return true;
		}
	}

	public bool TraceAmbiguous => (TraceFlags & 4) != 0;

	public bool Type16ReplacementWindowAggregate => (TraceFlags & 0x80) != 0;

	public string ActualShieldLeaf => "unknown_not_resolved_by_this_receipt";

	public string ResourceWindowScope
	{
		get
		{
			if (!Type16ReplacementWindowAggregate)
			{
				return "resolved_candidate_resource_window_shield_leaf_not_confirmed";
			}
			return "type16_root_aggregate_minimum_over_when_passing_replacements";
		}
	}

	public bool ReactionPathUnknown
	{
		get
		{
			if ((TraceFlags & 0x40) == 0 && (TraceFlags & 0xFFFFFE00u) == 0 && ((TraceFlags & 0x10) == 0 || (TraceFlags & 0x20) == 0) && !TraceTruncated && !TraceAmbiguous)
			{
				return TraceQuality != 1;
			}
			return true;
		}
	}

	public string ReactionPath
	{
		get
		{
			if (ReactionPathUnknown)
			{
				return "unknown_or_incomplete";
			}
			bool flag = (TraceFlags & 0x10) != 0;
			bool flag2 = (TraceFlags & 0x20) != 0;
			if (flag && flag2)
			{
				return "conflicting_unknown";
			}
			if (flag)
			{
				return "may_produce_type3_event66_reaction";
			}
			if (flag2)
			{
				return "complete_tree_no_type3_may_block_or_no_report";
			}
			return "not_classified";
		}
	}

	public string GuardPreviewDisposition => CandidateAccepted switch
	{
		1u => "guard_protection_preview_accepted", 
		0u => "guard_protection_preview_not_confirmed", 
		_ => "unknown_candidate_preview_state", 
	};

	public string ResourceTraceAssessment
	{
		get
		{
			if (ReactionPathUnknown)
			{
				return "reaction_path_unknown_or_incomplete";
			}
			if ((TraceFlags & 8) != 0)
			{
				return "hit_context_marker_unexpected_for_resource_only_trace";
			}
			if (ResourceWindowPresent)
			{
				return "resource_window_present";
			}
			if ((TraceFlags & 0x10) != 0)
			{
				return "possible_type3_resource_path_window_unconfirmed";
			}
			switch (TraceReason)
			{
			case 1u:
				if (Event66Count == 0)
				{
					return "event66_not_found_in_this_resource_preview";
				}
				return "inconsistent_event66_count_unknown";
			case 2u:
				if (Event66Count != 0 && WhenMatchCount == 0)
				{
					return "event66_resource_when_did_not_match_preview_context";
				}
				return "inconsistent_resource_when_count_unknown";
			case 3u:
				if (IntervalCount != 0 && ZeroOnCount == 0)
				{
					return "no_zero_start_interval_in_this_preview";
				}
				return "inconsistent_interval_count_unknown";
			case 4u:
				return "truncated_unknown";
			case 5u:
				return "animation_clock_unavailable";
			case 6u:
				return "invalid_resource_window_unknown";
			case 7u:
				return "trace_unavailable_unknown";
			default:
				return "resource_window_not_confirmed_unknown";
			}
		}
	}
}
