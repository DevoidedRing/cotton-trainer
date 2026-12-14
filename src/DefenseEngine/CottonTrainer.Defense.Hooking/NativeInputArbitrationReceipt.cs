using System.Runtime.CompilerServices;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeInputArbitrationReceipt(ulong Ordinal, ulong Epoch, ulong InputUpdate, ulong SelectionId, ulong Player, ulong PlayerGameObject, ulong Input, ulong QueryToken, NativeArbitrationIdentity? Incumbent, NativeArbitrationIdentity? Response, NativeArbitrationIdentity? Prepare, NativeArbitrationIdentity? Rejected, float? NextTime, float? IncumbentTime, float? ProcessedStick, uint MotionPhase, uint LeaseResult, uint RejectedReason, uint Action, uint Disposition, uint Flags, uint StickQuality)
{
	public string DispositionName => Disposition switch
	{
		0u => "none", 
		1u => "response", 
		2u => "prepare", 
		3u => "continue", 
		4u => "deferred", 
		5u => "lease_precedes", 
		6u => "lease_unknown", 
		7u => "no_owner", 
		_ => "unknown", 
	};

	public string LeaseResultName => LeaseResult switch
	{
		0u => "not_checked", 
		1u => "clear", 
		2u => "protected", 
		3u => "unknown", 
		_ => "unknown", 
	};

	public string ActionName => Action switch
	{
		0u => "none", 
		1u => "block", 
		2u => "dodge", 
		_ => "unknown", 
	};

	public string RejectedReasonName => RejectedReason switch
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
		18u => "block_double_tap_window", 
		19u => "age_evade_requested", 
		20u => "waiting_melee_window", 
		21u => "evade_direction_rejected", 
		22u => "evade_direction_unavailable", 
		23u => "dodge_scope_pending", 
		24u => "dodge_scope_unavailable", 
		25u => "waiting_evade_candidate", 
		26u => "waiting_evade_action", 
		27u => "evade_action_changed", 
		28u => "evade_hold_superseded", 
		29u => "evade_replan", 
		30u => "guard_rules_active", 
		31u => "guard_transition_pending", 
		_ => "unknown", 
	};

	public bool NewEpoch => (Flags & 1) != 0;

	public bool ResponseDue => (Flags & 2) != 0;

	public bool PrepareOnly => (Flags & 4) != 0;

	public bool EdgeWritten => (Flags & 8) != 0;

	public bool OwnerChanged => (Flags & 0x10) != 0;

	public bool NextTimeKnown
	{
		get
		{
			if ((Flags & 0x80) != 0)
			{
				return NextTime.HasValue;
			}
			return false;
		}
	}

	public bool IncumbentTimeKnown
	{
		get
		{
			if ((Flags & 0x100) != 0)
			{
				return IncumbentTime.HasValue;
			}
			return false;
		}
	}

	public string StickStatus => StickQuality switch
	{
		1u => "known_neutral", 
		2u => "known_non_neutral", 
		_ => "unknown", 
	};

	private const uint NextTimeKnownFlag = 128u;

	private const uint IncumbentTimeKnownFlag = 256u;

	public object ToLogPayload()
	{
		return new
		{
			Ordinal = Ordinal,
			Epoch = Epoch,
			InputUpdate = InputUpdate,
			SelectionId = SelectionId,
			Player = Player,
			PlayerGameObject = PlayerGameObject,
			Input = Input,
			QueryToken = QueryToken,
			Incumbent = Incumbent,
			Response = Response,
			Prepare = Prepare,
			Rejected = Rejected,
			NextTime = NextTime,
			NextTimeKnown = NextTimeKnown,
			IncumbentTime = IncumbentTime,
			IncumbentTimeKnown = IncumbentTimeKnown,
			ProcessedStick = ProcessedStick,
			MotionPhase = MotionPhase,
			LeaseResult = LeaseResult,
			LeaseResultName = LeaseResultName,
			RejectedReason = RejectedReason,
			RejectedReasonName = RejectedReasonName,
			Action = Action,
			ActionName = ActionName,
			Disposition = Disposition,
			DispositionName = DispositionName,
			Flags = Flags,
			NewEpoch = NewEpoch,
			ResponseDue = ResponseDue,
			PrepareOnly = PrepareOnly,
			EdgeWritten = EdgeWritten,
			OwnerChanged = OwnerChanged,
			StickQuality = StickQuality,
			StickStatus = StickStatus,
			claim = "bounded_input_arbitration_observation_not_action_or_damage_proof"
		};
	}

	[CompilerGenerated]
	private NativeInputArbitrationReceipt(NativeInputArbitrationReceipt original)
	{
		Ordinal = original.Ordinal;
		Epoch = original.Epoch;
		InputUpdate = original.InputUpdate;
		SelectionId = original.SelectionId;
		Player = original.Player;
		PlayerGameObject = original.PlayerGameObject;
		Input = original.Input;
		QueryToken = original.QueryToken;
		Incumbent = original.Incumbent;
		Response = original.Response;
		Prepare = original.Prepare;
		Rejected = original.Rejected;
		NextTime = original.NextTime;
		IncumbentTime = original.IncumbentTime;
		ProcessedStick = original.ProcessedStick;
		MotionPhase = original.MotionPhase;
		LeaseResult = original.LeaseResult;
		RejectedReason = original.RejectedReason;
		Action = original.Action;
		Disposition = original.Disposition;
		Flags = original.Flags;
		StickQuality = original.StickQuality;
	}
}
