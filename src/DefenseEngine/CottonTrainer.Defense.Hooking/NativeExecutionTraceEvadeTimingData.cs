namespace CottonTrainer.Defense.Hooking;

public sealed record NativeExecutionTraceEvadeTimingData(ulong Branch, ulong Target, ulong Snapshot, ulong When, float? ParentOn, float? ParentOff, float? Now, float? Duration, float? Rate, float? Wait, float? ProtectionOn, float? ProtectionOff, float? Contact, uint Tags, uint Reason, uint Paths, uint Mode, float? StickIntent)
{
	public string ResponseKind
	{
		get
		{
			if (Reason != 12)
			{
				return "native_protection";
			}
			return "displacement_without_iframe_claim";
		}
	}

	public string ReasonText => Reason switch
	{
		11u => "source_specific_protection_window_rejected", 
		13u => "source_world_unavailable_before_window_query", 
		15u => "current_native_heading_unavailable_before_window_query", 
		_ => "other_native_evade_timing_reason", 
	};
}
