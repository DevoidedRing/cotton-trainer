namespace CottonTrainer.Defense.Hooking;

public sealed record NativeEarlyContactReceipt
{
	public int Slot { get; init; }

	public ulong Stamp { get; init; }

	public ulong Generation { get; init; }

	public ulong FirstEpoch { get; init; }

	public ulong LastEpoch { get; init; }

	public ulong Status2Epoch { get; init; }

	public ulong CandidateEpoch { get; init; }

	public ulong? AutoDefenseActionEpoch { get; init; }

	public ulong HitEpoch { get; init; }

	public ulong? Player { get; init; }

	public ulong? PlayerGameObject { get; init; }

	public ulong? Source { get; init; }

	public ulong? SourceGameObject { get; init; }

	public ulong? Collision { get; init; }

	public ulong? Target { get; init; }

	public ulong? Snapshot { get; init; }

	public ulong? MoveHash { get; init; }

	public ulong? PlayerState { get; init; }

	public ulong? PlayerMoveHash { get; init; }

	public ulong? Input { get; init; }

	public ulong? InputMask { get; init; }

	public ulong? InputHistory { get; init; }

	public ulong HitFlags { get; init; }

	public ulong? CandidateBranch { get; init; }

	public ulong? CandidateMoveHash { get; init; }

	public ulong? AutoDefenseActionMove { get; init; }

	public uint Sequence { get; init; }

	public uint? PlayerSequence { get; init; }

	public uint Quality { get; init; }

	public uint ContactStatus { get; init; }

	public uint Eligibility { get; init; }

	public uint? SourcePart { get; init; }

	public uint? TargetPart { get; init; }

	public uint? GuardQualification { get; init; }

	public bool CandidateObserved { get; init; }

	public uint? CandidateResult { get; init; }

	public bool AutoDefenseActionObserved { get; init; }

	public bool HitObserved { get; init; }

	public uint? HitEvadeResult { get; init; }

	public uint? HitBlocked { get; init; }

	public uint CollisionFlags { get; init; }

	public NativeEarlyReceiptNumber SourceOn { get; init; } = new NativeEarlyReceiptNumber(0u, null);

	public NativeEarlyReceiptNumber SourceOff { get; init; } = new NativeEarlyReceiptNumber(0u, null);

	public NativeEarlyReceiptNumber SecondsUntilOn { get; init; } = new NativeEarlyReceiptNumber(0u, null);

	public NativeEarlyReceiptNumber ContactRemaining { get; init; } = new NativeEarlyReceiptNumber(0u, null);

	public NativeEarlyReceiptNumber Separation { get; init; } = new NativeEarlyReceiptNumber(0u, null);

	public NativeNeutralMotionVector SourceWorld { get; init; } = new NativeNeutralMotionVector(new float?[4], new uint[4]);

	public NativeNeutralMotionVector TargetWorld { get; init; } = new NativeNeutralMotionVector(new float?[4], new uint[4]);

	public NativeNeutralMotionVector SourceVelocity { get; init; } = new NativeNeutralMotionVector(new float?[4], new uint[4]);

	public NativeNeutralMotionVector TargetVelocity { get; init; } = new NativeNeutralMotionVector(new float?[4], new uint[4]);

	public NativeEarlyReceiptNumber HitDamage { get; init; } = new NativeEarlyReceiptNumber(0u, null);

	public ulong[]? PlayerTimerRaw { get; init; }

	public ulong[]? HistoryWords { get; init; }

	public ulong? InputValues { get; init; }

	public uint? HistoryCapacity { get; init; }

	public uint? HistoryBegin { get; init; }

	public uint? HistoryEnd { get; init; }

	public uint? HistoryCount { get; init; }

	public uint? PlayerStateFlags { get; init; }

	public NativeEarlyReceiptNumber EvadeValue { get; init; } = new NativeEarlyReceiptNumber(0u, null);

	public NativeEarlyReceiptNumber GuardValue { get; init; } = new NativeEarlyReceiptNumber(0u, null);

	public ulong? TagsObject { get; init; }

	public uint? TagsLeft { get; init; }

	public uint? TagsRight { get; init; }

	public uint? TagsXor { get; init; }

	public ulong? ProgressReference { get; init; }

	public ulong? ProgressRoot { get; init; }

	public ulong? ProgressClip { get; init; }

	public NativeEarlyReceiptNumber ProgressElapsed { get; init; } = new NativeEarlyReceiptNumber(0u, null);

	public NativeEarlyReceiptNumber ProgressDuration { get; init; } = new NativeEarlyReceiptNumber(0u, null);

	public NativeEarlyReceiptNumber ProgressNormalized { get; init; } = new NativeEarlyReceiptNumber(0u, null);

	public uint? ProgressReverse { get; init; }

	public uint? ProgressRoute { get; init; }

	public ulong? ActorInterface { get; init; }

	public ulong? ActorObject { get; init; }

	public NativeEarlyReceiptNumber ActorStickRaw { get; init; } = new NativeEarlyReceiptNumber(0u, null);

	public NativeEarlyReceiptNumber ActorStickDamped { get; init; } = new NativeEarlyReceiptNumber(0u, null);

	public uint? ActorLock { get; init; }

	public uint? PlayerGameObjectKind { get; init; }

	public uint? ActorObjectFlag { get; init; }

	public string? ActorSliceHex { get; init; }

	public string? ActorObjectSliceHex { get; init; }

	public uint? ControlFlags { get; init; }

	public uint? BusyFlags { get; init; }

	public uint? SnapshotCount { get; init; }

	public uint? SnapshotFlagsKnown { get; init; }

	public ulong? PlayerPending { get; init; }

	public ulong? PlayerSubmitted { get; init; }

	public ulong? GlobalPending { get; init; }

	public NativeEarlyReceiptNumber QueuedTime { get; init; } = new NativeEarlyReceiptNumber(0u, null);

	public ulong[]? SnapshotPointers { get; init; }

	public uint[]? SnapshotFlags { get; init; }

	public uint BQuality { get; init; }

	public uint SnapshotDetailMask { get; init; }

	public ulong?[]? SnapshotDefinitions { get; init; }

	public ulong?[]? SnapshotHashes { get; init; }

	public string?[]? SnapshotClocksHex { get; init; }

	public string? InputRawHex { get; init; }

	public string? ValuesRawHex { get; init; }

	public ulong? ConfigPointer { get; init; }

	public ulong? ConfigArray { get; init; }

	public uint? ConfigCount { get; init; }

	public uint? ConfigStored { get; init; }

	public ulong[]? ConfigBranches { get; init; }

	public ulong? HoldSettingsPointer { get; init; }

	public NativeEarlyReceiptNumber GlobalHold { get; init; } = new NativeEarlyReceiptNumber(0u, null);

	public uint? NeutralRoll { get; init; }

	public bool HistoryTruncated => (Quality & 0x1000) != 0;

	public bool ProgressUnknown => (Quality & 0x100) != 0;

	public bool TagsUnknown => (Quality & 0x200) != 0;

	public bool GuardImpossible => (Quality & 0x80) != 0;

	public bool GuardUnknown => (Quality & 0x400) != 0;

	public bool ActorUnknown => (Quality & 0x10000) != 0;

	public bool SnapshotsUnknown => (Quality & 0x80000) != 0;

	public bool SnapshotDetailsComplete => (BQuality & 1) != 0;

	public bool ConfigListTruncated => (BQuality & 0x20) != 0;

	public bool ConfigGraphUnknown => true;

	public string CandidateObservation
	{
		get
		{
			if (!CandidateObserved)
			{
				return "not_observed";
			}
			return "observed";
		}
	}

	public string Status2Observation
	{
		get
		{
			if (Status2Epoch == 0L)
			{
				return "not_observed";
			}
			return "observed";
		}
	}

	public string AutoDefenseActionObservation
	{
		get
		{
			if (!AutoDefenseActionObserved)
			{
				return "not_observed";
			}
			return "observed";
		}
	}

	public string OtherActionObservation => "unknown";

	public string HitObservation
	{
		get
		{
			if (!HitObserved)
			{
				return "not_observed";
			}
			return "observed";
		}
	}

	public string GuardAssessment
	{
		get
		{
			if (!GuardImpossible)
			{
				return "unknown";
			}
			return "impossible";
		}
	}
}
