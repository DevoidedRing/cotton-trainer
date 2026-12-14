namespace CottonTrainer.Defense.Hooking;

public sealed record NativeCandidateAuditEvent(ulong Sequence, ulong Epoch, ulong RequestEpoch, ulong PlayerState, ulong PlayerMoveHash, ulong Source, ulong Collision, ulong Branch, ulong MoveHash, ulong ResolvedBranch, ulong ResolvedMoveHash, ulong When, uint Reason, uint BranchFlags, uint ContextFlags, uint Priority, uint Selection, ushort Event, ushort On, ushort Off, byte Type, byte Mode, uint CaptureFlags = 0u)
{
	public bool IsPreEdgeNoDodge => (CaptureFlags & 1) != 0;

	public string ScopeTokenStatus
	{
		get
		{
			if (!IsPreEdgeNoDodge)
			{
				return "not_serialized";
			}
			return "unknown";
		}
	}

	public string ReasonName => Reason switch
	{
		0u => "qualification_passed_not_final_selection", 
		1u => "input_condition_failed", 
		2u => "branch_context_flags_mismatch", 
		3u => "event_condition_failed", 
		4u => "named_context_mismatch", 
		12u => "branch_resolution_failed", 
		21u => "required_input_failed", 
		26u => "excluded_input_failed", 
		33u => "when_failed", 
		_ => $"native_reason_{Reason}", 
	};
}
