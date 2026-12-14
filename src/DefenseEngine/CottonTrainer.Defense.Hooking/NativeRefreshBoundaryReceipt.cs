namespace CottonTrainer.Defense.Hooking;

public sealed record NativeRefreshBoundaryReceipt(ulong Revision, ulong Ordinal, ulong Epoch, ulong PriorEpoch, ulong Thread, ulong Player, ulong Input, uint Version, uint Slot, uint Reason, uint Stage, ulong Source, ulong SourceGameObject, ulong Collision, ulong Snapshot, ulong MoveHash, ulong Target, uint Sequence, uint SourceKind, ulong[] DynamicFacts, NativeRefreshContactWitness Before, NativeRefreshContactWitness Fresh, NativeRefreshHeadingWitness Heading, NativeRefreshPairWitness Pair, ulong PrimaryState, ulong PrimaryHash, uint PrimarySequence, uint QueueCount, ulong InputMask, ulong GateBits, uint WindowReason, ulong HitFlags, uint CollisionFlags, uint Flags)
{
	public string StageName => Stage switch
	{
		1u => "refresh", 
		2u => "filter", 
		3u => "candidate", 
		_ => "unknown", 
	};

	public string ReasonName => Reason switch
	{
		0u => "observed", 
		1u => "no_remaining", 
		2u => "source_invalid", 
		3u => "prepared_not_ready", 
		4u => "current_protection", 
		5u => "guard", 
		6u => "protected", 
		7u => "wait_evade", 
		8u => "lease", 
		9u => "heading", 
		10u => "feasible", 
		11u => "source_read", 
		12u => "input", 
		13u => "no_fresh", 
		_ => "unknown", 
	};

	public bool? Gate(int checkedBit)
	{
		if ((GateBits & (ulong)(1L << checkedBit)) != 0L)
		{
			return (GateBits & (ulong)(1L << checkedBit + 1)) != 0;
		}
		return null;
	}

	public object ToLogPayload()
	{
		return new
		{
			Ordinal = Ordinal,
			Epoch = Epoch,
			PriorEpoch = PriorEpoch,
			Thread = Thread,
			Player = Player,
			Input = Input,
			Version = Version,
			Slot = Slot,
			Reason = Reason,
			ReasonName = ReasonName,
			Stage = Stage,
			StageName = StageName,
			identity = new
			{
				Source = Source,
				SourceGameObject = SourceGameObject,
				Collision = Collision,
				Snapshot = Snapshot,
				MoveHash = MoveHash,
				Target = Target,
				Sequence = Sequence,
				SourceKind = SourceKind,
				DynamicFacts = DynamicFacts,
				claim = "observation_source_key_no_damage_join"
			},
			Before = Before,
			Fresh = Fresh,
			Heading = Heading,
			Pair = Pair,
			PrimaryState = PrimaryState,
			PrimaryHash = ((PrimaryHash == 0L) ? ((ulong?)null) : new ulong?(PrimaryHash)),
			PrimarySequence = PrimarySequence,
			QueueCount = ((QueueCount == uint.MaxValue) ? ((uint?)null) : new uint?(QueueCount)),
			InputMask = ((InputMask == ulong.MaxValue) ? ((ulong?)null) : new ulong?(InputMask)),
			GateBits = GateBits,
			gates = new
			{
				Contact = Gate(0),
				Source = Gate(2),
				Heading = Gate(4),
				Feasible = Gate(6),
				Input = Gate(8),
				Prepared = Gate(10),
				ProtectionClear = Gate(12)
			},
			WindowReason = ((WindowReason == uint.MaxValue) ? ((uint?)null) : new uint?(WindowReason)),
			HitFlags = HitFlags,
			CollisionFlags = CollisionFlags,
			Flags = Flags,
			claim = "refresh_and_rejection_observation_not_response_permission",
			protectionSuccessProven = false,
			spatialEscapeProven = false,
			safeProven = false
		};
	}
}
