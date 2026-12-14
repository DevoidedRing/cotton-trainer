using System.Text.Json.Serialization;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeDecisionAudit(ulong QualificationEpoch, ulong InputEpoch, uint QualificationReason, uint InputReason, uint Action, uint SystemCount, uint SnapshotCount, uint SnapshotRules, uint DynamicRules, uint MatchingRules, ulong Profile, ulong FallbackOwner, ulong ActiveMoveHash, ulong BlockRequestEpoch, ulong FirstConsumerEpoch = 0uL, ulong FirstConsumerMask = 0uL, ulong FirstConsumerPreviousMask = 0uL, float FirstConsumerValue = 0f, uint FirstConsumerFlags = 0u, uint BlockContinuations = 0u, uint BlockContinuationState = 0u, ulong MoveEvaluationEpoch = 0uL, ulong MoveEvaluationState = 0uL, ulong MoveEvaluationHash = 0uL, ulong MoveEvaluationPending = 0uL, uint MoveEvaluationStatus = 0u, uint MoveEvaluationCalls = 0u)
{
	[JsonIgnore]
	public bool FirstConsumerObserved => (FirstConsumerFlags & 1) != 0;

	[JsonIgnore]
	public bool FirstConsumerHistoryValid => (FirstConsumerFlags & 2) != 0;

	[JsonIgnore]
	public bool FirstConsumerButtonDown => (FirstConsumerFlags & 4) != 0;

	[JsonIgnore]
	public bool FirstConsumerPreviousButtonDown => (FirstConsumerFlags & 8) != 0;

	[JsonIgnore]
	public bool FirstConsumerAnalogFinite => (FirstConsumerFlags & 0x10) != 0;

	[JsonIgnore]
	public bool FirstConsumerClosed => (FirstConsumerFlags & 0x100) != 0;

	[JsonIgnore]
	public bool FirstConsumerActionScope => (FirstConsumerFlags & 0x200) != 0;

	[JsonIgnore]
	public bool FirstConsumerCandidateScope => (FirstConsumerFlags & 0x400) != 0;

	[JsonIgnore]
	public bool BlockContinuationActive => BlockContinuationState == 1;

	[JsonIgnore]
	public bool BlockContinuationClosed => BlockContinuationState == 2;

	public string QualificationReasonName => QualificationReason switch
	{
		0u => "not_evaluated", 
		1u => "collision_unblockable", 
		2u => "context_unavailable", 
		3u => "owner_changed", 
		4u => "action_system_missing", 
		5u => "side_reference_missing", 
		6u => "profile_missing", 
		7u => "profile_lookup_missing", 
		8u => "side_set_missing", 
		9u => "side_item_missing", 
		10u => "side_set_empty", 
		11u => "system_count_invalid", 
		12u => "system_missing", 
		13u => "snapshot_count_invalid", 
		14u => "snapshot_missing", 
		15u => "rule_count_invalid", 
		16u => "rule_missing", 
		17u => "attribute_query_missing", 
		18u => "dynamic_count_invalid", 
		19u => "dynamic_rule_missing", 
		20u => "dynamic_attribute_query_missing", 
		21u => "rule_may_block", 
		22u => "no_active_rules", 
		23u => "fallback_owner_mismatch", 
		24u => "fallback_actor_present", 
		25u => "rules_exclude_block", 
		26u => "prospective_rules_exclude_block", 
		27u => "no_parry_dodge_policy", 
		28u => "native_guard_admitted", 
		29u => "native_guard_unconfirmed", 
		30u => "native_guard_contact_unavailable", 
		31u => "native_guard_basis_unconfirmed", 
		_ => "unknown", 
	};

	public string InputReasonName => InputReason switch
	{
		0u => "not_evaluated", 
		1u => "protected", 
		2u => "waiting_block_qualification", 
		3u => "values_unavailable", 
		4u => "user_preserved", 
		5u => "block_history_unavailable", 
		6u => "evade_history_unavailable", 
		7u => "world_unavailable", 
		8u => "direction_unavailable", 
		9u => "motion_preparing", 
		10u => "block_requested", 
		11u => "dodge_requested", 
		12u => "candidate_ready", 
		13u => "block_pending_hold", 
		14u => "block_continuation_ended", 
		15u => "block_evaluated_no_transition", 
		16u => "block_history_invalid", 
		17u => "block_previous_down", 
		18u => "block_doubletap_window", 
		19u => "age_evade_requested", 
		20u => "waiting_melee_window", 
		21u => "evade_direction_rejected", 
		22u => "evade_direction_unavailable", 
		23u => "dodge_scope_pending", 
		24u => "dodge_scope_unavailable", 
		25u => "waiting_native_evade_candidate", 
		26u => "waiting_native_evade_action", 
		27u => "native_evade_action_changed", 
		28u => "native_evade_hold_superseded", 
		29u => "native_evade_replan", 
		30u => "native_guard_rules_active", 
		31u => "waiting_native_guard_transition", 
		32u => "prefer_dodge_no_parry", 
		33u => "prefer_dodge_block_only", 
		34u => "prefer_legal_dodge_parry_unknown", 
		35u => "native_parry_attempt", 
		36u => "blue_started_shield_priority", 
		65u => "direction_receipt_busy_or_invalid", 
		66u => "direction_binding_changed", 
		67u => "direction_stick_disabled", 
		68u => "direction_deadzone_invalid", 
		69u => "direction_raw_input_invalid", 
		70u => "direction_magnitude_invalid", 
		71u => "direction_deadzone_unobserved", 
		72u => "direction_outside_input_update", 
		73u => "direction_source_nonfinite", 
		74u => "direction_player_or_camera_unavailable", 
		75u => "direction_player_nonfinite", 
		76u => "direction_camera_projection_invalid", 
		77u => "direction_length_invalid", 
		78u => "direction_native_processor_missing", 
		79u => "direction_native_processed_neutral_or_invalid", 
		80u => "direction_choice_invalid", 
		81u => "direction_lateral_player_unavailable", 
		82u => "direction_lateral_points_nonfinite", 
		83u => "direction_lateral_axis_degenerate", 
		84u => "direction_continuation_player_unavailable", 
		85u => "direction_incoming_unavailable", 
		86u => "direction_incoming_player_unavailable", 
		_ => "unknown", 
	};

	public string MoveEvaluationStatusName => MoveEvaluationStatus switch
	{
		0u => "not_evaluated", 
		1u => "evaluated_no_transition", 
		2u => "transition_pending", 
		3u => "input_not_observed", 
		4u => "scope_changed", 
		5u => "dodge_scope_epoch_expired", 
		6u => "dodge_scope_identity_changed", 
		7u => "waiting_native_evade_candidate", 
		8u => "native_evade_candidate_rejected", 
		_ => "unknown", 
	};
}
