using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeDefenseStatus(bool Enabled, uint ActiveCalls, ulong Epoch, ulong PublishedEpoch, bool Collecting, ulong BoundCreature, ulong BoundInput, ulong FrameCalls, ulong WindowCalls, ulong EligibleWindows, ulong InputCalls, ulong BindingCalls, ulong Requests, ulong UserSkips, ulong Dropped, ulong ResultCalls, ulong ParryReports, ulong LastResultEpoch, ulong LastReportEpoch, bool OwnedInput, bool LastBlocked, float? LastDamage, ulong LastSource, ulong LastCollision, ulong LastMoveHash, ulong LastRequestEpoch, ulong ResultSource, ulong ResultMoveHash, ulong ReportedMoveHash, NativeDefenseDiagnostics? Diagnostics = null, NativeProtectionSnapshot? Protection = null, ulong SinglePressDeferrals = 0uL, [property: JsonIgnore] NativeBlockEvidence? BlockEvidence = null, uint FeatureMask = 0u, NativeDodgeStatus? Dodge = null, [property: JsonIgnore] NativeEvadeDiagnostics? Evade = null, NativeRangedStatus? Ranged = null, NativeInputAvailabilityStatus? InputAvailability = null, NativeMeleeStatus? Melee = null, NativeConcussionStatus? Concussion = null, NativeEvadePreviewStatus? EvadePreview = null, NativeCandidateAuditStatus? CandidateAudit = null, [property: JsonIgnore] NativeEvadeExecutionStatus? EvadeExecution = null, NativeDefensePriorityStatus? InputPriority = null, NativeHoldInputStatus? HoldInput = null, NativeThreatPreparationStatus? Preparation = null, [property: JsonIgnore] NativeExecutionTraceStatus? ExecutionTrace = null, ulong GlobalInputCalls = 0uL, NativePreparedWaveStatus? PreparedWaves = null, NativeContactStatus? Contacts = null, NativeSpatialStatus? Spatial = null, NativeDefenseCommitStatus? DefenseCommit = null, NativeQueuedWaveStatus? QueuedWave = null, NativeBlueStatus? BlueCounter = null, NativeLateResponseStatus? LateResponse = null, NativeMotionProducerStatus? MotionProducer = null, NativeDisplacementStatus? Displacement = null, NativeMotionPreparationStatus? MotionPreparation = null, NativeFinalResponseStatus? FinalResponse = null, NativeProtectionStartStatus? ProtectionStart = null, NativeAuthoredSourceStatus? AuthoredSource = null, NativeWaveRequestStatus? WaveRequest = null, NativeDynamicPhysicalStatus? DynamicPhysical = null, NativeCompletedPhysicalStatus? CompletedPhysical = null, NativeLivePhysicalStatus? LivePhysical = null, NativeExplicitPhysicalStatus? ExplicitPhysical = null, NativeContactCallbacksStatus? ContactCallbacks = null, NativeContactForecastStatus? ContactForecast = null, NativeWaveAttributionStatus? WaveAttribution = null, NativeBeamContextStatus? BeamContext = null, NativeTimedWaveStatus? TimedWave = null, NativeTransitionStatus? Transition = null, [property: JsonIgnore] NativeWaveTransitionStatus? WaveTransition = null, [property: JsonIgnore] NativeWaveAppendStatus? WaveAppend = null, [property: JsonIgnore] NativeWorldMotionStatus? WorldMotion = null, [property: JsonIgnore] NativeArrowPhaseStatus? ArrowPhase = null, [property: JsonIgnore] NativeArrowSamplerStatus? ArrowSampler = null, [property: JsonIgnore] NativeParryWindowReceiptStatus? ParryWindowReceipt = null, [property: JsonIgnore] NativeShieldLeafStatus? ShieldLeaf = null, [property: JsonIgnore] NativeBlueSpatialStatus? BlueSpatial = null, [property: JsonIgnore] NativeNeutralMotionStatus? NeutralMotion = null, [property: JsonIgnore] NativeEarlyContactReceiptStatus? EarlyContactReceipts = null, [property: JsonIgnore] NativeEarlyRollLeaseStatus? EarlyRollLease = null, [property: JsonIgnore] NativeEarlyRollGateStatus? EarlyRollGates = null, [property: JsonIgnore] NativeEarlyRollLifetimeStatus? EarlyRollLifetimes = null, [property: JsonIgnore] NativeEarlyRollGateBudgetStatus? EarlyRollGateBudgetSnapshots = null, [property: JsonIgnore] NativeInputArbitrationStatus? InputArbitration = null, [property: JsonIgnore] NativeArrowStage6ReceiptStatus? ArrowStage6Receipts = null, [property: JsonIgnore] NativeLateArrowReceiptStatus? LateArrowReceipts = null, [property: JsonIgnore] NativeParryRuntimeStatus? ParryRuntime = null, [property: JsonIgnore] NativeArrowGuardPointStatus? ArrowGuardPoints = null, [property: JsonIgnore] NativeCurrentActionProtectionStatus? CurrentActionProtection = null, [property: JsonIgnore] NativeRefreshBoundaryStatus? RefreshBoundary = null, NativePendingBeamStatus? PendingBeams = null)
{
	public bool InputBound
	{
		get
		{
			if (BoundCreature != 0L)
			{
				return BoundInput != 0;
			}
			return false;
		}
	}

	public static NativeDefenseStatus Empty { get; } = new NativeDefenseStatus(Enabled: false, 0u, 0uL, 0uL, Collecting: false, 0uL, 0uL, 0uL, 0uL, 0uL, 0uL, 0uL, 0uL, 0uL, 0uL, 0uL, 0uL, 0uL, 0uL, OwnedInput: false, LastBlocked: false, null, 0uL, 0uL, 0uL, 0uL, 0uL, 0uL, 0uL, null, null, 0uL, null, 0u, null, null, null, null, null, null, null, null, null, null, null, null, null, 0uL);

	[CompilerGenerated]
	private NativeDefenseStatus(NativeDefenseStatus original)
	{
		Enabled = original.Enabled;
		ActiveCalls = original.ActiveCalls;
		Epoch = original.Epoch;
		PublishedEpoch = original.PublishedEpoch;
		Collecting = original.Collecting;
		BoundCreature = original.BoundCreature;
		BoundInput = original.BoundInput;
		FrameCalls = original.FrameCalls;
		WindowCalls = original.WindowCalls;
		EligibleWindows = original.EligibleWindows;
		InputCalls = original.InputCalls;
		BindingCalls = original.BindingCalls;
		Requests = original.Requests;
		UserSkips = original.UserSkips;
		Dropped = original.Dropped;
		ResultCalls = original.ResultCalls;
		ParryReports = original.ParryReports;
		LastResultEpoch = original.LastResultEpoch;
		LastReportEpoch = original.LastReportEpoch;
		OwnedInput = original.OwnedInput;
		LastBlocked = original.LastBlocked;
		LastDamage = original.LastDamage;
		LastSource = original.LastSource;
		LastCollision = original.LastCollision;
		LastMoveHash = original.LastMoveHash;
		LastRequestEpoch = original.LastRequestEpoch;
		ResultSource = original.ResultSource;
		ResultMoveHash = original.ResultMoveHash;
		ReportedMoveHash = original.ReportedMoveHash;
		Diagnostics = original.Diagnostics;
		Protection = original.Protection;
		SinglePressDeferrals = original.SinglePressDeferrals;
		BlockEvidence = original.BlockEvidence;
		FeatureMask = original.FeatureMask;
		Dodge = original.Dodge;
		Evade = original.Evade;
		Ranged = original.Ranged;
		InputAvailability = original.InputAvailability;
		Melee = original.Melee;
		Concussion = original.Concussion;
		EvadePreview = original.EvadePreview;
		CandidateAudit = original.CandidateAudit;
		EvadeExecution = original.EvadeExecution;
		InputPriority = original.InputPriority;
		HoldInput = original.HoldInput;
		Preparation = original.Preparation;
		ExecutionTrace = original.ExecutionTrace;
		GlobalInputCalls = original.GlobalInputCalls;
		PreparedWaves = original.PreparedWaves;
		Contacts = original.Contacts;
		Spatial = original.Spatial;
		DefenseCommit = original.DefenseCommit;
		QueuedWave = original.QueuedWave;
		BlueCounter = original.BlueCounter;
		LateResponse = original.LateResponse;
		MotionProducer = original.MotionProducer;
		Displacement = original.Displacement;
		MotionPreparation = original.MotionPreparation;
		FinalResponse = original.FinalResponse;
		ProtectionStart = original.ProtectionStart;
		AuthoredSource = original.AuthoredSource;
		WaveRequest = original.WaveRequest;
		DynamicPhysical = original.DynamicPhysical;
		CompletedPhysical = original.CompletedPhysical;
		LivePhysical = original.LivePhysical;
		ExplicitPhysical = original.ExplicitPhysical;
		ContactCallbacks = original.ContactCallbacks;
		ContactForecast = original.ContactForecast;
		WaveAttribution = original.WaveAttribution;
		BeamContext = original.BeamContext;
		TimedWave = original.TimedWave;
		Transition = original.Transition;
		WaveTransition = original.WaveTransition;
		WaveAppend = original.WaveAppend;
		WorldMotion = original.WorldMotion;
		ArrowPhase = original.ArrowPhase;
		ArrowSampler = original.ArrowSampler;
		ParryWindowReceipt = original.ParryWindowReceipt;
		ShieldLeaf = original.ShieldLeaf;
		BlueSpatial = original.BlueSpatial;
		NeutralMotion = original.NeutralMotion;
		EarlyContactReceipts = original.EarlyContactReceipts;
		EarlyRollLease = original.EarlyRollLease;
		EarlyRollGates = original.EarlyRollGates;
		EarlyRollLifetimes = original.EarlyRollLifetimes;
		EarlyRollGateBudgetSnapshots = original.EarlyRollGateBudgetSnapshots;
		InputArbitration = original.InputArbitration;
		ArrowStage6Receipts = original.ArrowStage6Receipts;
		LateArrowReceipts = original.LateArrowReceipts;
		ParryRuntime = original.ParryRuntime;
		ArrowGuardPoints = original.ArrowGuardPoints;
		CurrentActionProtection = original.CurrentActionProtection;
		RefreshBoundary = original.RefreshBoundary;
		PendingBeams = original.PendingBeams;
	}
}
