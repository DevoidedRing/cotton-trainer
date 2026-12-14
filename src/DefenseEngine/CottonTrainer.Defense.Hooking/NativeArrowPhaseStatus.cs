using System.Collections.Generic;
using System.Linq;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeArrowPhaseStatus(ulong Calls, ulong Manager, ulong Epoch, ulong RangedScansBefore, ulong RangedScansAfter, ulong FilterCallsBefore, ulong FilterCallsAfter, ulong FilterRejectedBefore, ulong FilterRejectedAfter, ulong LateCalls, ulong LateQueries, ulong LateCommits, ulong LateRejected, ulong LateSource, ulong LateCollision, ulong LateSelection, ulong RejectedHandle, ulong RejectedBody, ulong RejectedPart, float? RejectedFraction, uint Stage, uint SkipReason, uint LateMatchCount, IReadOnlyList<NativeArrowPhaseEntryStatus> Entries, uint RosterEntryCount = 0u, uint RosterCapacity = 64u, bool SnapshotStable = false, uint ManagerListFlags = 0u)
{
	public string StageName => Stage switch
	{
		1u => "before_existing_scan", 
		2u => "manager_scan_returned", 
		3u => "scan_skipped", 
		_ => $"stage_{Stage}", 
	};

	public string SkipReasonName => SkipReason switch
	{
		1u => "wrong_or_missing_manager", 
		2u => "no_active_sources", 
		3u => "scan_binding_unavailable", 
		_ => "none", 
	};

	public string LateAssociationName => LateMatchCount switch
	{
		0u => "prior_response_no_source_collision_match", 
		1u => "prior_response_unique_source_collision_match_only", 
		_ => "prior_response_ambiguous_source_collision_match", 
	};

	public string LateResponseTiming => "previous_response_snapshot_at_next_pre_original_refresh_before_current_candidate_queries";

	public bool ManagerListClosed => (ManagerListFlags & 1) != 0;

	public bool RangedScanComplete => (ManagerListFlags & 2) != 0;

	public uint RosterCount => ManagerListFlags >> 16;

	public bool CompleteManagerRoster
	{
		get
		{
			if (SnapshotStable && Stage == 2 && ManagerListClosed && RangedScanComplete && RosterCount < RosterCapacity)
			{
				return Entries.All((NativeArrowPhaseEntryStatus e) => e.CurrentPreOriginalManagerScan.Present == 1 || e.CurrentPreOriginalManagerScan.Arrow == 0);
			}
			return false;
		}
	}
}
