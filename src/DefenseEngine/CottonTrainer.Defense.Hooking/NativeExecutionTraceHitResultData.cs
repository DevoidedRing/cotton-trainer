using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeExecutionTraceHitResultData(ulong HitFlags, ulong HitContext, ulong AttackerHash, ulong AfterHash, ulong LastRequestEpoch, uint CollisionFlags, uint EvadeResult, uint InitialBlocked, uint FinalBlocked, uint RuleCount, uint ContextCount, float? Damage, IReadOnlyList<ulong> Contexts, NativeHitModifierSnapshot? ModifierSnapshot = null, ulong? TargetPartFlags = null, ulong? SourceGameObject = null, ulong? PrimaryModifierPointer = null, uint? PrimaryModifierSlotIndex = null, uint? PrimaryModifierSlotMatchCount = null, NativeStatusPayload? StatusPayload = null)
{
	public string PrimaryModifierSlotStatus
	{
		get
		{
			switch (PrimaryModifierSlotMatchCount)
			{
			case null:
				return "unknown_unavailable_or_legacy_event";
			case 0u:
				return "no_registered_slot_match";
			case 1u:
				if (PrimaryModifierSlotIndex.HasValue)
				{
					return "unique_registered_slot_match";
				}
				return "unknown_inconsistent_slot_index";
			default:
				return "ambiguous_multiple_registered_slot_matches";
			}
		}
	}
}
