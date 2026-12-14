namespace CottonTrainer.Defense.Hooking;

public sealed record NativeNeutralMotionSample(uint ReceiptOrdinal, ulong Epoch, ulong InputUpdate, ulong Source, ulong Collision, ulong ManualAppliedEpoch, uint Sequence, uint Phase, uint Flags, float? ProcessedStickMagnitude, uint ProcessedStickMagnitudeBits, NativeNeutralMotionVector OriginalProducerTag, NativeNeutralMotionVector EffectiveProducerTag, NativeNeutralMotionVector PostA60, NativeNeutralMotionVector PostA70, ulong PlayerMoveHash, uint PlayerMoveSequence, uint PlayerCombatFlags, uint CollisionFlags, uint Quality)
{
	public object ToLogPayload(uint revision, ulong dropped)
	{
		return new
		{
			Revision = revision,
			ReceiptOrdinal = ReceiptOrdinal,
			Epoch = Epoch,
			InputUpdate = InputUpdate,
			Source = Source,
			Collision = Collision,
			Sequence = Sequence,
			Phase = Phase,
			ProcessedStickMagnitude = ProcessedStickMagnitude,
			ProcessedStickMagnitudeBits = ProcessedStickMagnitudeBits,
			ManualAppliedEpoch = ManualAppliedEpoch,
			ManualValid = ((Flags & 0x20) != 0),
			ManualCurrent = ((Flags & 0x40) != 0),
			ManualApplied = ((Flags & 0x80) != 0),
			SeededModelCleanup = ((Flags & 0x1000) != 0),
			UserMovementReturned = ((Flags & 0x2000) != 0),
			SourceIdentityClaim = (((Flags & 0x1000) != 0) ? "historical_seed_source_key_current_source_unproven" : "direction_lease_source_key"),
			PostVectorClaim = (((Flags & 0x400) != 0) ? "outputs_not_node_or_world_motion" : "legacy_unspecified_publication"),
			OriginalProducerTag = OriginalProducerTag,
			EffectiveProducerTag = EffectiveProducerTag,
			PostA60 = (((Flags & 2) != 0) ? PostA60 : null),
			PostA70 = (((Flags & 2) != 0) ? PostA70 : null),
			PlayerMoveHash = (((Quality & 1) != 0) ? new ulong?(PlayerMoveHash) : ((ulong?)null)),
			PlayerMoveSequence = (((Quality & 1) != 0) ? new uint?(PlayerMoveSequence) : ((uint?)null)),
			PlayerCombatFlags = (((Quality & 1) != 0) ? new uint?(PlayerCombatFlags) : ((uint?)null)),
			CollisionFlags = (((Quality & 2) != 0) ? new uint?(CollisionFlags) : ((uint?)null)),
			CollisionIgnoreInvulnerable = (((Quality & 2) != 0) ? new bool?((CollisionFlags & 0x10) != 0) : ((bool?)null)),
			Flags = Flags,
			Quality = Quality,
			Dropped = dropped
		};
	}
}
