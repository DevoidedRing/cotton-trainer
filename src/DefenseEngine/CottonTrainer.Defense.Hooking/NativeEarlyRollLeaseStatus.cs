namespace CottonTrainer.Defense.Hooking;

public sealed record NativeEarlyRollLeaseStatus(uint Revision, uint Stage, uint Reason, uint Attempts, ulong Generation, ulong FirstEpoch, ulong LastEpoch, ulong ActionEpoch, ulong Player, ulong PlayerGameObject, ulong Source, ulong SourceGameObject, ulong Collision, ulong Target, ulong Snapshot, ulong MoveHash, ulong Branch, ulong Resolved, ulong StartedMove, ulong Input, uint Sequence, uint Flags, uint NoRepeat, float? SecondsUntilOn, float? WarpOn, float? WarpOff, float? Separation, ulong ReaderUnstable = 0uL)
{
	public string StageName => Stage switch
	{
		0u => "idle", 
		1u => "eligible", 
		2u => "queried", 
		3u => "accepted", 
		4u => "committed", 
		5u => "started", 
		6u => "rejected", 
		7u => "retired", 
		_ => "unknown", 
	};

	public string ReasonName => Reason switch
	{
		0u => "none", 
		1u => "disabled", 
		2u => "source", 
		3u => "manual", 
		4u => "earlier_confirmed", 
		5u => "native_rejection", 
		6u => "changed", 
		7u => "queued", 
		_ => "unknown", 
	};

	public bool EligibleObserved => (Flags & 2) != 0;

	public bool QueryObserved => (Flags & 4) != 0;

	public bool AcceptedObserved => (Flags & 8) != 0;

	public bool CommitObserved => (Flags & 0x10) != 0;

	public bool StartedObserved => (Flags & 0x20) != 0;

	public bool RejectedObserved => (Flags & 0x40) != 0;

	public bool RetiredObserved => (Flags & 0x80) != 0;
}
