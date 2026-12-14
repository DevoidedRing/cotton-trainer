namespace CottonTrainer.Defense.Hooking;

internal static class NativeLateArrowReceiptNames
{
	internal static string Stage(uint value)
	{
		return value switch
		{
			1u => "batch_filter", 
			2u => "query_begin", 
			3u => "query_result", 
			4u => "commit", 
			_ => $"unknown_stage_{value}", 
		};
	}

	internal static string Action(uint value)
	{
		return value switch
		{
			1u => "guard", 
			2u => "evade", 
			_ => $"unknown_action_{value}", 
		};
	}

	internal static string QueryResult(uint value)
	{
		return value switch
		{
			0u => "not_executed", 
			1u => "candidate_selected", 
			2u => "no_candidate", 
			_ => $"unknown_query_result_{value}", 
		};
	}

	internal static string CurrentValidation(uint value)
	{
		return $"current_validation_{value}";
	}

	internal static string GuardReason(uint value)
	{
		return $"guard_reason_{value}";
	}

	internal static string NativeOffer(uint value)
	{
		return $"native_offer_{value}";
	}

	internal static string ReadQuality(uint value)
	{
		return value switch
		{
			0u => "unknown", 
			1u => "complete", 
			2u => "ambiguous", 
			3u => "incomplete", 
			_ => $"unknown_read_quality_{value}", 
		};
	}

	internal static string SkipReason(uint value)
	{
		return value switch
		{
			0u => "none", 
			1u => "no_remaining", 
			2u => "source_invalid", 
			3u => "guard_established", 
			4u => "protected", 
			5u => "wait_evade", 
			6u => "lease_precedes", 
			7u => "rules_exclude", 
			8u => "query_gate", 
			9u => "event_no_candidate", 
			10u => "current_changed", 
			11u => "queue", 
			12u => "commit_gate", 
			13u => "ring_busy", 
			_ => $"unknown_skip_reason_{value}", 
		};
	}
}
