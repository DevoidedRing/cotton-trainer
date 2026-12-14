using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using CottonTrainer.Defense.Hooking;
using CottonTrainer.Defense.Logging;

namespace CottonTrainer.Defense;

internal sealed class TrainerDiagnosticCollector
{
	private NativeParryWindowReceiptStatus? previousParryReceipt;

	private NativeParryRuntimeStatus? previousParryRuntime;

	private string? previousParryRuntimeKey;

	private string? previousGuardPointKey;

	private string? previousCurrentProtectionKey;

	private NativeShieldLeafStatus? previousShieldLeaf;

	private long lastShieldLeafQualityLog;

	private long lastScanPerformance;

	private ulong previousFinalMotionCalls;

	private ulong previousLocomotionHeadingCalls;

	private NativeEvadeIntentStatus? previousEvadeIntent;

	private readonly Dictionary<ulong, NativeShieldLeafQuality> shieldLeafQualities = new Dictionary<ulong, NativeShieldLeafQuality>();

	private readonly Queue<ulong> shieldLeafQualityOrder = new Queue<ulong>();

	private readonly Dictionary<(ulong Source, ulong Collision, ulong? Arrow, uint Sequence, ulong? Handle), NativeParryWindowReceipt> parryReceiptWindows = new Dictionary<(ulong, ulong, ulong?, uint, ulong?), NativeParryWindowReceipt>();

	private readonly Queue<(ulong Source, ulong Collision, ulong? Arrow, uint Sequence, ulong? Handle)> parryReceiptWindowOrder = new Queue<(ulong, ulong, ulong?, uint, ulong?)>();

	private bool? previousParryReadUnstable;

	private readonly Dictionary<int, (ulong Player, ulong Source, ulong Collision, uint Sequence, long At)> earlyGeometryLog = new Dictionary<int, (ulong, ulong, ulong, uint, long)>();

	private readonly Dictionary<int, (ulong Serial, uint Revision)> waveTransitionLog = new Dictionary<int, (ulong, uint)>();

	private readonly Dictionary<int, (ulong Sequence, uint Revision)> waveAppendLog = new Dictionary<int, (ulong, uint)>();

	private ulong lastWorldMotionEpoch;

	private long lastWorldMotionLog;

	private uint lastNeutralMotionNext;

	private readonly NativeRefreshBoundaryJournal refreshBoundaryJournal;

	private readonly NativeEarlyContactReceiptCursor earlyContactCursor = new NativeEarlyContactReceiptCursor();

	private readonly NativeEarlyRollGateCursor earlyRollGateCursor = new NativeEarlyRollGateCursor();

	private readonly NativeEarlyRollLifetimeCursor earlyRollLifetimeCursor = new NativeEarlyRollLifetimeCursor();

	private readonly NativeInputArbitrationCursor inputArbitrationCursor = new NativeInputArbitrationCursor();

	private uint lastEarlyRollRevision;

	private ulong lastEarlyRollReaderUnstable;

	private ulong lastEarlyRollCaptureDropped;

	private ulong lastEarlyRollCaptureReaderUnstable;

	private ulong earlyRollGateUncorrelatedCount;

	private ulong earlyRollGateSnapshotSkewCount;

	private ulong lastEarlyRollLifetimeIncomplete;

	private ulong lastEarlyRollLifetimeRetired;

	private ulong lastEarlyRollLifetimeReaderUnstable;

	private long lastEarlyRollCaptureQualityAt;

	private long lastEarlyRollLifetimeQualityAt;

	private ulong earlyRollMotionGeneration;

	private int earlyRollMotionLogged;

	private bool earlyRollMotionTruncated;

	private readonly HashSet<(ulong Epoch, uint Revision, ulong Source, ulong Collision, uint Sequence)> earlyRollMotionSeen = new HashSet<(ulong, uint, ulong, ulong, uint)>();

	private readonly Action<string, object> RecordEvent;

	private readonly SemaphoreSlim _lifecycle;

	private readonly NativeInjuryJournal? injuryJournal;

	private readonly NativeArrowSampleJournal? arrowSampleJournal;

	internal TrainerDiagnosticCollector(Action<string, object> recordEvent, SemaphoreSlim lifecycle, NativeInjuryJournal? injury, NativeArrowSampleJournal? sampler)
	{
		RecordEvent = recordEvent;
		_lifecycle = lifecycle;
		injuryJournal = injury;
		arrowSampleJournal = sampler;
		refreshBoundaryJournal = new NativeRefreshBoundaryJournal(recordEvent);
	}

	internal void Observe(ITrainerDiagnosticSource source, CancellationToken cancellation, NativeDefenseStatus native, long milliseconds)
	{
		if (milliseconds - lastScanPerformance >= 1000)
		{
			lastScanPerformance = milliseconds;
			if (_lifecycle.Wait(0))
			{
				try
				{
					if (!cancellation.IsCancellationRequested && (native.FeatureMask & 7) != 0)
					{
						NativeScanPerformanceStatus nativeScanPerformanceStatus = source.ReadScanPerformance();
						if ((object)nativeScanPerformanceStatus != null)
						{
							RecordEvent("native_scan_performance", nativeScanPerformanceStatus);
						}
					}
					if (!cancellation.IsCancellationRequested && (native.FeatureMask & 0x20) != 0)
					{
						NativeForceParryCoverageStatus nativeForceParryCoverageStatus = source.ReadForceParryCoverage();
						if ((object)nativeForceParryCoverageStatus != null)
						{
							RecordEvent("native_force_parry_coverage", nativeForceParryCoverageStatus);
						}
					}
					if (!cancellation.IsCancellationRequested && (native.FeatureMask & 2) != 0)
					{
						NativeFinalMotionStatus nativeFinalMotionStatus = source.ReadFinalMotion();
						if ((object)nativeFinalMotionStatus != null && nativeFinalMotionStatus.NeutralCalls != previousFinalMotionCalls)
						{
							previousFinalMotionCalls = nativeFinalMotionStatus.NeutralCalls;
							RecordEvent("native_neutral_locomotion_commit", nativeFinalMotionStatus);
						}
					}
					if (!cancellation.IsCancellationRequested)
					{
						NativeLocomotionHeadingStatus nativeLocomotionHeadingStatus = source.ReadLocomotionHeading();
						if ((object)nativeLocomotionHeadingStatus != null && nativeLocomotionHeadingStatus.Calls != previousLocomotionHeadingCalls)
						{
							previousLocomotionHeadingCalls = nativeLocomotionHeadingStatus.Calls;
							RecordEvent("native_locomotion_heading_consumer", nativeLocomotionHeadingStatus);
						}
					}
					if (!cancellation.IsCancellationRequested)
					{
						NativeEvadeIntentStatus nativeEvadeIntentStatus = source.ReadEvadeIntentStatus();
						if ((object)nativeEvadeIntentStatus != null && ((object)previousEvadeIntent == null || nativeEvadeIntentStatus.Builds != previousEvadeIntent.Builds || nativeEvadeIntentStatus.Views != previousEvadeIntent.Views || nativeEvadeIntentStatus.Reason != previousEvadeIntent.Reason || nativeEvadeIntentStatus.Valid != previousEvadeIntent.Valid))
						{
							RecordEvent("native_evade_intent_view", nativeEvadeIntentStatus);
							previousEvadeIntent = nativeEvadeIntentStatus;
						}
					}
				}
				finally
				{
					_lifecycle.Release();
				}
			}
		}
		NativeCurrentActionProtectionStatus currentActionProtection = native.CurrentActionProtection;
		if ((object)currentActionProtection != null && !currentActionProtection.Empty)
		{
			string text = $"{currentActionProtection.Readable}:{currentActionProtection.Unknown}:{currentActionProtection.Result}:{currentActionProtection.Player}:{currentActionProtection.PlayerGameObject}:{currentActionProtection.PrimaryDefinitionHash}:{currentActionProtection.PrimarySequence}:{currentActionProtection.AggregateFlags}:{currentActionProtection.ComponentTarget}:{currentActionProtection.ComponentByte}:{currentActionProtection.Quality}:{currentActionProtection.Reason}";
			if (text != previousCurrentProtectionKey)
			{
				RecordEvent("native_current_action_protection", new
				{
					FeatureMask = native.FeatureMask,
					currentProtection = currentActionProtection,
					claim = "current_native_action_protection_and_private_deferral_not_future_damage_proof"
				});
			}
			previousCurrentProtectionKey = text;
		}
		NativeArrowGuardPointStatus arrowGuardPoints = native.ArrowGuardPoints;
		if ((object)arrowGuardPoints != null)
		{
			string text2 = $"{arrowGuardPoints.Readable}:{arrowGuardPoints.UnknownReason}:{arrowGuardPoints.Arrow}:{arrowGuardPoints.Handle}:{arrowGuardPoints.Source}:{arrowGuardPoints.Collision}:{arrowGuardPoints.TargetPlayerKey}:{arrowGuardPoints.ResponseSlot}:{arrowGuardPoints.Reason}:{arrowGuardPoints.PointKind}:{arrowGuardPoints.SourceSequence}:{arrowGuardPoints.ScanComplete}:{arrowGuardPoints.ScanManager}";
			if (text2 != previousGuardPointKey && (!arrowGuardPoints.Empty || arrowGuardPoints.Unknown))
			{
				RecordEvent("native_arrow_guard_point", new
				{
					FeatureMask = native.FeatureMask,
					guardPoints = arrowGuardPoints,
					claim = "native_guard_query_point_identity_not_future_protection_or_damage_proof"
				});
			}
			previousGuardPointKey = text2;
		}
		NativeParryRuntimeStatus parryRuntime = native.ParryRuntime;
		if ((object)parryRuntime != null)
		{
			string text3 = TrainerController.ParryRuntimeChangeKey(parryRuntime);
			if (text3 != previousParryRuntimeKey && (!parryRuntime.Empty || (object)previousParryRuntime != null))
			{
				RecordEvent("native_parry_runtime", new
				{
					FeatureMask = native.FeatureMask,
					parryRuntime = parryRuntime,
					claim = "passive_experimental_native_parry_lifecycle_receipts; resource_reference_is_not_same_hit_parry_qualification_or_immunity",
					firstStartupMeaning = "prospective_startup_resource_reference_only_not_current_protection_or_parry"
				});
				previousParryRuntimeKey = text3;
			}
			previousParryRuntime = parryRuntime;
		}
		NativeParryWindowReceiptStatus parryWindowReceipt = native.ParryWindowReceipt;
		if ((object)parryWindowReceipt != null)
		{
			if (parryWindowReceipt.ReadUnstable != previousParryReadUnstable || parryWindowReceipt.ReaderOverwritten != previousParryReceipt?.ReaderOverwritten || parryWindowReceipt.NativeOverwritten != previousParryReceipt?.NativeOverwritten || parryWindowReceipt.Malformed != previousParryReceipt?.Malformed)
			{
				RecordEvent("native_parry_resource_window_quality", new
				{
					Epoch = native.Epoch,
					PublishedWrites = parryWindowReceipt.PublishedWrites,
					NextSlot = parryWindowReceipt.NextSlot,
					ReadSequence = parryWindowReceipt.ReadSequence,
					ReadUnstable = parryWindowReceipt.ReadUnstable,
					readerOverwritten = parryWindowReceipt.ReaderOverwritten,
					nativeOverwritten = parryWindowReceipt.NativeOverwritten,
					Malformed = parryWindowReceipt.Malformed,
					claim = "passive_resource_preview_ring_quality_only"
				});
				previousParryReadUnstable = parryWindowReceipt.ReadUnstable;
			}
			foreach (NativeParryWindowReceipt item in parryWindowReceipt.Records.OrderBy((NativeParryWindowReceipt item) => item.RingSequence))
			{
				(ulong, ulong, ulong?, uint, ulong?) tuple = (item.Source, item.Collision, item.Arrow, item.Sequence, item.Handle);
				if (parryReceiptWindows.TryGetValue(tuple, out NativeParryWindowReceipt value) && !TrainerController.ParryWindowResourceChanged(value, item))
				{
					continue;
				}
				if (!parryReceiptWindows.ContainsKey(tuple))
				{
					parryReceiptWindowOrder.Enqueue(tuple);
					if (parryReceiptWindowOrder.Count > 128)
					{
						parryReceiptWindows.Remove(parryReceiptWindowOrder.Dequeue());
					}
				}
				parryReceiptWindows[tuple] = item;
				RecordEvent("native_event66_guard_preview", new
				{
					RingSequence = item.RingSequence,
					Epoch = item.Epoch,
					RequestEpoch = item.RequestEpoch,
					identity = new { item.Source, item.Collision, item.Arrow, item.Handle, item.Sequence, item.Player, item.SourceFamily },
					Branch = item.Branch,
					Resolved = item.Resolved,
					Move = item.Move,
					Animation = item.Animation,
					EventBranch = item.EventBranch,
					When = item.When,
					LimitingStack = item.LimitingStack,
					Action = item.Action,
					Selection = item.Selection,
					CandidateAccepted = item.CandidateAccepted,
					nativeCandidate = "B36A70_passed",
					guardProtectionPreview = item.GuardPreviewDisposition,
					resourceTraceAssessment = item.ResourceTraceAssessment,
					reactionPath = item.ReactionPath,
					reactionPathEvidence = "static target Event66 resource tree only; bit16 means a possible type3 path, not same-hit When approval or selected reaction",
					reactionPathUnknown = item.ReactionPathUnknown,
					Type16ReplacementWindowAggregate = item.Type16ReplacementWindowAggregate,
					resourceWindowScope = item.ResourceWindowScope,
					actualShieldLeaf = item.ActualShieldLeaf,
					ResourceWindowPresent = item.ResourceWindowPresent,
					TraceTruncated = item.TraceTruncated,
					TraceAmbiguous = item.TraceAmbiguous,
					FinalCommitKnown = item.FinalCommitKnown,
					FinalCommit = item.FinalCommit,
					TraceReason = item.TraceReason,
					TraceQuality = item.TraceQuality,
					TraceFlags = item.TraceFlags,
					TraceVisited = item.TraceVisited,
					Event66Count = item.Event66Count,
					WhenMatchCount = item.WhenMatchCount,
					IntervalCount = item.IntervalCount,
					ZeroOnCount = item.ZeroOnCount,
					RawOn = item.RawOn,
					RawOff = item.RawOff,
					StackRawOn = item.StackRawOn,
					StackRawOff = item.StackRawOff,
					RawSpeed = item.RawSpeed,
					SpeedKnown = item.SpeedKnown,
					Contact = item.Contact,
					BlockOn = item.BlockOn,
					BlockOff = item.BlockOff,
					Duration = item.Duration,
					DurationUpper = item.DurationUpper,
					Rate = item.Rate,
					NormalizedOn = item.NormalizedOn,
					NormalizedOff = item.NormalizedOff,
					ConvertedOn = item.ConvertedOn,
					ConvertedOff = item.ConvertedOff,
					EffectiveOff = item.EffectiveOff,
					StackConvertedOn = item.StackConvertedOn,
					StackConvertedOff = item.StackConvertedOff,
					shieldIdentity = "not_resolved_by_this_receipt",
					resourceEvidence = "current-player Event66 resource traversal; optional raw and converted frame window, not a live impact countdown or confirmed equipped-shield frame",
					hitContextWhenVerified = ((item.TraceFlags & 8) != 0),
					actualParry = "not_observed",
					claim = "B36A70_candidate_passed; Event66_resource_tree_classification_and_trainer_guard_preview_only; not_same_hit_when_selection_input_commit_reaction_or_damage_protection"
				});
			}
			previousParryReceipt = parryWindowReceipt;
		}
		NativeShieldLeafStatus shieldLeaf = native.ShieldLeaf;
		if ((object)shieldLeaf != null)
		{
			if ((shieldLeaf.Bound != previousShieldLeaf?.Bound || shieldLeaf.ReadUnstable != previousShieldLeaf?.ReadUnstable || shieldLeaf.NativeOverwrites != previousShieldLeaf?.NativeOverwrites || shieldLeaf.ReaderOverwritten != previousShieldLeaf?.ReaderOverwritten || shieldLeaf.Dropped != previousShieldLeaf?.Dropped || shieldLeaf.Malformed != previousShieldLeaf?.Malformed) && ((object)previousShieldLeaf == null || milliseconds - lastShieldLeafQualityLog >= 250))
			{
				RecordEvent("native_shield_leaf_ring_quality", new
				{
					Epoch = native.Epoch,
					Bound = shieldLeaf.Bound,
					PublishedWrites = shieldLeaf.PublishedWrites,
					ReservationTickets = shieldLeaf.ReservationTickets,
					NativeOverwrites = shieldLeaf.NativeOverwrites,
					Dropped = shieldLeaf.Dropped,
					ReadTicket = shieldLeaf.ReadTicket,
					ReaderOverwritten = shieldLeaf.ReaderOverwritten,
					ReadUnstable = shieldLeaf.ReadUnstable,
					Malformed = shieldLeaf.Malformed,
					claim = "passive_shield_leaf_ring_quality_only"
				});
				previousShieldLeaf = shieldLeaf;
				lastShieldLeafQualityLog = milliseconds;
			}
			foreach (NativeShieldLeafRecord item2 in shieldLeaf.Records.OrderBy((NativeShieldLeafRecord item) => item.Sequence))
			{
				bool uniqueAddedMove = item2.UniqueAddedMove;
				if (!uniqueAddedMove)
				{
					ulong num = (item2.LeafIsUnique ? item2.Leaf : 0);
					if (shieldLeafQualities.TryGetValue(num, out var value2) && value2 == item2.Quality)
					{
						continue;
					}
					if (!shieldLeafQualities.ContainsKey(num))
					{
						shieldLeafQualityOrder.Enqueue(num);
						if (shieldLeafQualityOrder.Count > 128)
						{
							shieldLeafQualities.Remove(shieldLeafQualityOrder.Dequeue());
						}
					}
					shieldLeafQualities[num] = item2.Quality;
				}
				RecordEvent("native_shield_leaf_move_observation", new
				{
					Sequence = item2.Sequence,
					Epoch = item2.Epoch,
					ThreadId = item2.ThreadId,
					Player = item2.Player,
					System = item2.System,
					decision = $"0x{item2.Decision:X}",
					LeafIdentity = item2.LeafIdentity,
					SourceIdentity = item2.SourceIdentity,
					TransitionGeneration = item2.TransitionGeneration,
					RequestSerial = item2.RequestSerial,
					Result = item2.Result,
					ReplacementCount = item2.ReplacementCount,
					ReplacementIndex = item2.ReplacementIndex,
					BeforeCount = item2.BeforeCount,
					AfterCount = item2.AfterCount,
					DifferenceCount = item2.DifferenceCount,
					AddedCount = item2.AddedCount,
					RemovedCount = item2.RemovedCount,
					DifferenceClass = item2.DifferenceClass,
					DifferenceClassName = item2.DifferenceClassName,
					DifferenceMove = item2.DifferenceMove,
					DifferenceKindName = item2.DifferenceKindName,
					UniqueAddedMove = item2.UniqueAddedMove,
					BeforePrimary = item2.BeforePrimary,
					AfterPrimary = item2.AfterPrimary,
					quality = $"0x{item2.Quality:X}",
					uniqueLeaf = item2.LeafIsUnique,
					sourceIdentityKnown = item2.SourceIdentityKnown,
					originalCalledOnce = item2.Quality.HasFlag(NativeShieldLeafQuality.OriginalOnce),
					claim = (uniqueAddedMove ? "one_new_move_in_same_thread_type16_leaf_delta; identity_scoped_by_source_request_generation; not_shield_parry_window_or_parry_success" : "new_leaf_or_quality_change_only; same_thread_type16_leaf_observation; not_shield_parry_window_or_parry_success")
				});
			}
		}
		try
		{
			arrowSampleJournal?.Observe(native.ArrowSampler, milliseconds);
		}
		catch (Exception error)
		{
			arrowSampleJournal?.Disable(error);
		}
		NativeWorldMotionStatus worldMotion = native.WorldMotion;
		if ((object)worldMotion != null)
		{
			NativeEarlyRollLeaseStatus earlyRollLease = native.EarlyRollLease;
			if ((object)earlyRollLease != null && earlyRollLease.Generation != 0 && earlyRollLease.Stage != 0 && earlyRollLease.Player != 0L && earlyRollLease.Source != 0L && earlyRollLease.Collision != 0L && earlyRollLease.Sequence != 0)
			{
				if (earlyRollLease.Generation != earlyRollMotionGeneration)
				{
					earlyRollMotionGeneration = earlyRollLease.Generation;
					earlyRollMotionLogged = 0;
					earlyRollMotionTruncated = false;
					earlyRollMotionSeen.Clear();
				}
				foreach (NativeWorldMotionEntryStatus entry in worldMotion.Entries)
				{
					bool flag = entry.Player != earlyRollLease.Player || entry.Source != earlyRollLease.Source || entry.Collision != earlyRollLease.Collision || entry.SourceSequence != earlyRollLease.Sequence || entry.Epoch < earlyRollLease.FirstEpoch || entry.Epoch > native.Epoch;
					if (!flag)
					{
						uint stage = earlyRollLease.Stage;
						bool flag2 = stage - 6 <= 1;
						flag = flag2 && entry.Epoch > earlyRollLease.LastEpoch;
					}
					if (flag)
					{
						continue;
					}
					if (earlyRollMotionLogged >= 256)
					{
						if (!earlyRollMotionTruncated)
						{
							RecordEvent("native_early_noevade_roll_motion_quality", new
							{
								Generation = earlyRollLease.Generation,
								Truncated = true,
								RetainedPoints = earlyRollMotionLogged,
								claim = "later_matching_points_not_logged_no_full_escape_claim"
							});
							earlyRollMotionTruncated = true;
						}
					}
					else if (earlyRollMotionSeen.Add((entry.Epoch, entry.Revision, entry.Source, entry.Collision, entry.SourceSequence)))
					{
						RecordEvent("native_early_noevade_roll_motion", new
						{
							Generation = earlyRollLease.Generation,
							Player = earlyRollLease.Player,
							PlayerGameObject = earlyRollLease.PlayerGameObject,
							Source = earlyRollLease.Source,
							SourceGameObject = earlyRollLease.SourceGameObject,
							Collision = earlyRollLease.Collision,
							Sequence = earlyRollLease.Sequence,
							Snapshot = earlyRollLease.Snapshot,
							MoveHash = earlyRollLease.MoveHash,
							FirstEpoch = earlyRollLease.FirstEpoch,
							ActionEpoch = earlyRollLease.ActionEpoch,
							Point = entry,
							Overwrites = worldMotion.Overwrites,
							Unavailable = worldMotion.Unavailable,
							UnstableEntries = worldMotion.UnstableEntries,
							correlation = "player_source_collision_sequence_epoch_subset_of_lease_identity",
							claim = "observed_player_world_point_only_full_contact_escape_unproven"
						});
						earlyRollMotionLogged++;
					}
				}
			}
			foreach (NativeWorldMotionEntryStatus item3 in from p in worldMotion.Entries
				where p.Epoch > lastWorldMotionEpoch
				orderby p.Epoch
				select p)
			{
				injuryJournal?.ObserveWorldMotion(item3, milliseconds);
				if (milliseconds - lastWorldMotionLog >= 100)
				{
					RecordEvent("native_no_evade_world_motion", new
					{
						Epoch = native.Epoch,
						Next = worldMotion.Next,
						Overwrites = worldMotion.Overwrites,
						Unavailable = worldMotion.Unavailable,
						point = item3,
						claim = "current_player_world_point_only_future_escape_unproven"
					});
					lastWorldMotionLog = milliseconds;
				}
				lastWorldMotionEpoch = item3.Epoch;
			}
		}
		refreshBoundaryJournal.Observe(native.RefreshBoundary);
		NativeNeutralMotionStatus neutralMotion = native.NeutralMotion;
		if ((object)neutralMotion != null && neutralMotion.Next != lastNeutralMotionNext)
		{
			if (neutralMotion.Next < lastNeutralMotionNext)
			{
				lastNeutralMotionNext = 0u;
			}
			foreach (NativeNeutralMotionSample sample in neutralMotion.Samples)
			{
				if (sample.ReceiptOrdinal >= lastNeutralMotionNext)
				{
					RecordEvent("native_neutral_motion_producer", sample.ToLogPayload(neutralMotion.Revision, neutralMotion.Dropped));
				}
			}
			lastNeutralMotionNext = neutralMotion.Next;
		}
		NativeEarlyContactReceiptStatus earlyContactReceipts = native.EarlyContactReceipts;
		if ((object)earlyContactReceipts != null)
		{
			NativeEarlyContactReceiptPoll nativeEarlyContactReceiptPoll = earlyContactCursor.Observe(earlyContactReceipts, milliseconds);
			if (nativeEarlyContactReceiptPoll.QualityChanged || nativeEarlyContactReceiptPoll.CoalescedUpdatesPossible)
			{
				RecordEvent("native_early_contact_receipt_quality", new
				{
					Revision = earlyContactReceipts.Revision,
					NextSlot = earlyContactReceipts.NextSlot,
					Writes = earlyContactReceipts.Writes,
					Overwrites = earlyContactReceipts.Overwrites,
					PossibleObservationLossCount = earlyContactReceipts.Dropped,
					PossibleObservationLoss = earlyContactReceipts.PossibleObservationLoss,
					Unknown = earlyContactReceipts.Unknown,
					PossibleObservationLossScope = "all_receipt_callbacks_not_this_collision",
					NextGeneration = earlyContactReceipts.NextGeneration,
					ReaderUnstable = earlyContactReceipts.ReaderUnstable,
					UnstableEntries = earlyContactReceipts.UnstableEntries,
					WritesSincePreviousPoll = nativeEarlyContactReceiptPoll.WritesSincePreviousPoll,
					CoalescedUpdatesPossible = nativeEarlyContactReceiptPoll.CoalescedUpdatesPossible,
					claim = "gate_contention_count_can_indicate_observation_loss_not_exact_same_hit_stage_loss"
				});
			}
			foreach (NativeEarlyContactReceipt change in nativeEarlyContactReceiptPoll.Changes)
			{
				RecordEvent("native_early_contact_receipt", new
				{
					Revision = earlyContactReceipts.Revision,
					Writes = earlyContactReceipts.Writes,
					Overwrites = earlyContactReceipts.Overwrites,
					PossibleObservationLossCount = earlyContactReceipts.Dropped,
					PossibleObservationLoss = earlyContactReceipts.PossibleObservationLoss,
					Unknown = earlyContactReceipts.Unknown,
					PossibleObservationLossScope = "all_receipt_callbacks_not_this_collision",
					Receipt = change,
					claim = "passive_exact_source_receipt_auto_defense_action_subset_only_manual_or_other_action_unknown_no_escape_claim"
				});
			}
		}
		NativeEarlyRollGateStatus earlyRollGates = native.EarlyRollGates;
		if ((object)earlyRollGates != null)
		{
			NativeEarlyRollGatePoll nativeEarlyRollGatePoll = earlyRollGateCursor.Observe(earlyRollGates, milliseconds);
			if (nativeEarlyRollGatePoll.QualityChanged)
			{
				RecordEvent("native_early_noevade_roll_gate_quality", new
				{
					Revision = earlyRollGates.Revision,
					BudgetRevision = earlyRollGates.BudgetRevision,
					Writes = earlyRollGates.Writes,
					Overwrites = earlyRollGates.Overwrites,
					CacheReplacements = earlyRollGates.CacheReplacements,
					CapacityRejected = earlyRollGates.CapacityRejected,
					ReaderUnstable = earlyRollGates.ReaderUnstable,
					UnstableEntries = earlyRollGates.UnstableEntries,
					WritesSincePreviousPoll = nativeEarlyRollGatePoll.WritesSincePreviousPoll,
					CoalescedUpdatesPossible = nativeEarlyRollGatePoll.CoalescedUpdatesPossible,
					ReaderLostBeforePoll = nativeEarlyRollGatePoll.ReaderLostBeforePoll,
					claim = "bounded_current_gate_ring_quality_not_action_or_damage_proof"
				});
			}
			foreach (NativeEarlyRollGateReceipt change2 in nativeEarlyRollGatePoll.Changes)
			{
				NativeEarlyRollBudgetCorrelation nativeEarlyRollBudgetCorrelation = NativeEarlyRollBudgetCorrelation.Resolve(earlyRollGates, change2);
				NativeEarlyRollGateCaptureCorrelation nativeEarlyRollGateCaptureCorrelation = NativeEarlyRollGateCaptureCorrelation.Resolve(native.EarlyRollGateBudgetSnapshots, change2);
				if (nativeEarlyRollGateCaptureCorrelation.Uncorrelated)
				{
					earlyRollGateUncorrelatedCount++;
				}
				if (nativeEarlyRollGateCaptureCorrelation.SnapshotSkew)
				{
					earlyRollGateSnapshotSkewCount++;
				}
				RecordEvent("native_early_noevade_roll_gate", new
				{
					Revision = earlyRollGates.Revision,
					Writes = earlyRollGates.Writes,
					Overwrites = earlyRollGates.Overwrites,
					CacheReplacements = earlyRollGates.CacheReplacements,
					ReaderUnstable = earlyRollGates.ReaderUnstable,
					CapturedBudget = nativeEarlyRollGateCaptureCorrelation.CapturedBudget,
					CapturedBudgetStatus = nativeEarlyRollGateCaptureCorrelation.Status,
					CapturedKeyMatches = nativeEarlyRollGateCaptureCorrelation.CapturedKeyMatches,
					CapturedBudgetUncorrelated = nativeEarlyRollGateCaptureCorrelation.Uncorrelated,
					CapturedBudgetSnapshotSkew = nativeEarlyRollGateCaptureCorrelation.SnapshotSkew,
					UncorrelatedGateSnapshotCount = earlyRollGateUncorrelatedCount,
					GateSnapshotSkewCount = earlyRollGateSnapshotSkewCount,
					PollCurrentBudget = nativeEarlyRollBudgetCorrelation.SourceBudget,
					PollCurrentBudgetStatus = nativeEarlyRollBudgetCorrelation.SourceBudgetStatus,
					PollCurrentBudgetMatchesCapturedIdentity = nativeEarlyRollBudgetCorrelation.SourceBudgetMatchesCapturedIdentity,
					Gate = change2,
					claim = (change2.StartedObserved ? "observed_action_transition_current_gate_receipt_damage_avoidance_unproven" : "current_gate_or_candidate_receipt_action_and_damage_avoidance_unproven")
				});
			}
		}
		NativeEarlyRollLifetimeStatus earlyRollLifetimes = native.EarlyRollLifetimes;
		if ((object)earlyRollLifetimes != null)
		{
			NativeEarlyRollLifetimePoll nativeEarlyRollLifetimePoll = earlyRollLifetimeCursor.Observe(earlyRollLifetimes);
			if ((earlyRollLifetimes.Incomplete != lastEarlyRollLifetimeIncomplete || earlyRollLifetimes.Retired != lastEarlyRollLifetimeRetired || earlyRollLifetimes.ReaderUnstable != lastEarlyRollLifetimeReaderUnstable) && (lastEarlyRollLifetimeQualityAt == 0L || milliseconds - lastEarlyRollLifetimeQualityAt >= 1000))
			{
				RecordEvent("native_early_roll_source_lifetime_quality", new
				{
					Revision = earlyRollLifetimes.Revision,
					Writes = earlyRollLifetimes.Writes,
					Incomplete = earlyRollLifetimes.Incomplete,
					Retired = earlyRollLifetimes.Retired,
					ReaderUnstable = earlyRollLifetimes.ReaderUnstable,
					claim = "source_roster_lifetime_quality_does_not_confirm_defense_success"
				});
				lastEarlyRollLifetimeQualityAt = milliseconds;
				lastEarlyRollLifetimeIncomplete = earlyRollLifetimes.Incomplete;
				lastEarlyRollLifetimeRetired = earlyRollLifetimes.Retired;
				lastEarlyRollLifetimeReaderUnstable = earlyRollLifetimes.ReaderUnstable;
			}
			foreach (NativeEarlyRollLifetimeWitness change3 in nativeEarlyRollLifetimePoll.Changes)
			{
				RecordEvent("native_early_roll_source_lifetime", new
				{
					Revision = earlyRollLifetimes.Revision,
					Writes = earlyRollLifetimes.Writes,
					Witness = change3,
					claim = (change3.IsRetired ? "source_retired_from_complete_roster_evidence" : (change3.IsComplete ? "source_lifetime_complete_at_observed_epoch" : "source_lifetime_current_state_or_membership_unknown"))
				});
			}
		}
		NativeEarlyRollGateBudgetStatus earlyRollGateBudgetSnapshots = native.EarlyRollGateBudgetSnapshots;
		if ((object)earlyRollGateBudgetSnapshots != null && (earlyRollGateBudgetSnapshots.Dropped != lastEarlyRollCaptureDropped || earlyRollGateBudgetSnapshots.ReaderUnstable != lastEarlyRollCaptureReaderUnstable) && (lastEarlyRollCaptureQualityAt == 0L || milliseconds - lastEarlyRollCaptureQualityAt >= 1000))
		{
			RecordEvent("native_early_roll_gate_budget_quality", new
			{
				Revision = earlyRollGateBudgetSnapshots.Revision,
				Writes = earlyRollGateBudgetSnapshots.Writes,
				Dropped = earlyRollGateBudgetSnapshots.Dropped,
				ReaderUnstable = earlyRollGateBudgetSnapshots.ReaderUnstable,
				claim = "captured_gate_budget_is_keyed_to_gate_ordinal_and_generation_not_poll_current_state"
			});
			lastEarlyRollCaptureQualityAt = milliseconds;
			lastEarlyRollCaptureDropped = earlyRollGateBudgetSnapshots.Dropped;
			lastEarlyRollCaptureReaderUnstable = earlyRollGateBudgetSnapshots.ReaderUnstable;
		}
		NativeInputArbitrationStatus inputArbitration = native.InputArbitration;
		if ((object)inputArbitration != null)
		{
			NativeInputArbitrationPoll nativeInputArbitrationPoll = inputArbitrationCursor.Observe(inputArbitration, milliseconds);
			if (nativeInputArbitrationPoll.QualityChanged)
			{
				RecordEvent("native_input_arbitration_quality", new
				{
					Revision = inputArbitration.Revision,
					Writes = inputArbitration.Writes,
					Dropped = inputArbitration.Dropped,
					ReaderUnstable = inputArbitration.ReaderUnstable,
					WritesSincePreviousPoll = nativeInputArbitrationPoll.WritesSincePreviousPoll,
					CoalescedUpdatesPossible = nativeInputArbitrationPoll.CoalescedUpdatesPossible,
					ReaderLostBeforePoll = nativeInputArbitrationPoll.ReaderLostBeforePoll,
					claim = "bounded_change_only_arbitration_ring_quality_not_action_or_damage_proof"
				});
			}
			foreach (NativeInputArbitrationReceipt change4 in nativeInputArbitrationPoll.Changes)
			{
				RecordEvent("native_input_arbitration", change4.ToLogPayload());
			}
		}
		NativeEarlyRollLeaseStatus earlyRollLease2 = native.EarlyRollLease;
		if ((object)earlyRollLease2 != null)
		{
			if (earlyRollLease2.ReaderUnstable != lastEarlyRollReaderUnstable)
			{
				RecordEvent("native_early_noevade_roll_lease_quality", new
				{
					Epoch = native.Epoch,
					Revision = earlyRollLease2.Revision,
					ReaderUnstable = earlyRollLease2.ReaderUnstable,
					claim = "reader_retry_does_not_confirm_any_new_action"
				});
				lastEarlyRollReaderUnstable = earlyRollLease2.ReaderUnstable;
			}
			if (earlyRollLease2.Revision != lastEarlyRollRevision)
			{
				if (earlyRollLease2.Stage != 0)
				{
					RecordEvent("native_early_noevade_roll_lease", new
					{
						Epoch = native.Epoch,
						FeatureMask = native.FeatureMask,
						ResultCalls = native.ResultCalls,
						WorldMotionLastEpoch = native.WorldMotion?.LastEpoch,
						WorldMotionOverwrites = native.WorldMotion?.Overwrites,
						WorldMotionUnstableEntries = native.WorldMotion?.UnstableEntries,
						PossibleCoalescedStages = (lastEarlyRollRevision != 0 && earlyRollLease2.Revision - lastEarlyRollRevision > 2),
						Lease = earlyRollLease2,
						claim = ((earlyRollLease2.StartedObserved || earlyRollLease2.Stage == 5) ? "native_action_transition_observed_damage_avoidance_unproven" : "candidate_or_request_only_action_start_and_damage_avoidance_unproven")
					});
				}
				lastEarlyRollRevision = earlyRollLease2.Revision;
			}
		}
		NativeWaveAppendStatus waveAppend = native.WaveAppend;
		if ((object)waveAppend != null && waveAppend.Bound)
		{
			foreach (NativeWaveAppendEntry entry2 in waveAppend.Entries)
			{
				if (entry2.Sequence != 0L)
				{
					int key = (int)((entry2.Sequence - 1) % 64);
					if (!waveAppendLog.TryGetValue(key, out (ulong, uint) value3) || value3.Item1 != entry2.Sequence || value3.Item2 != entry2.Revision)
					{
						waveAppendLog[key] = (entry2.Sequence, entry2.Revision);
						injuryJournal?.ObserveWaveAppend(entry2, milliseconds);
						RecordEvent("native_wave_append", new
						{
							Epoch = native.Epoch,
							NextSequence = waveAppend.NextSequence,
							RingOverwrites = waveAppend.RingOverwrites,
							UnpairedOverwrites = waveAppend.UnpairedOverwrites,
							BirthUnmatched = waveAppend.BirthUnmatched,
							WriterContention = waveAppend.WriterContention,
							Sequence = entry2.Sequence,
							Revision = entry2.Revision,
							Thread = entry2.Thread,
							Manager = entry2.Manager,
							ProducerRequest = entry2.ProducerRequest,
							QueueCell = entry2.QueueCell,
							ObservedEpoch = entry2.ObservedEpoch,
							PublishedEpoch = entry2.PublishedEpoch,
							BeforeCount = entry2.BeforeCount,
							AfterCount = entry2.AfterCount,
							Flags = entry2.Flags,
							Handle = entry2.Handle,
							Config = entry2.Config,
							BirthInstance = entry2.BirthInstance,
							BirthEpoch = entry2.BirthEpoch,
							CallerReturnAddress = entry2.CallerReturnAddress,
							CallerReturnRva = entry2.CallerReturnRva,
							CallerReturnAddressStatus = entry2.CallerReturnAddressStatus,
							claim = "exact_append_birth_observation_only_hit_unattributed"
						});
					}
				}
			}
		}
		NativeWaveTransitionStatus waveTransition = native.WaveTransition;
		if ((object)waveTransition != null)
		{
			foreach (NativeWaveTransitionEntry entry3 in waveTransition.Entries)
			{
				if (!waveTransitionLog.TryGetValue(entry3.Slot, out (ulong, uint) value4) || value4.Item1 != entry3.Serial || value4.Item2 != entry3.Revision)
				{
					waveTransitionLog[entry3.Slot] = (entry3.Serial, entry3.Revision);
					injuryJournal?.ObserveWaveTransition(entry3, milliseconds);
					RecordEvent("native_wave_transition", new
					{
						Epoch = native.Epoch,
						Lost = waveTransition.Lost,
						Unknown = waveTransition.Unknown,
						Changes = waveTransition.Changes,
						wave = entry3,
						claim = "request_instance_owned_action_only_hit_unattributed"
					});
				}
			}
		}
		NativeContactStatus contacts = native.Contacts;
		if ((object)contacts == null)
		{
			return;
		}
		foreach (NativeContactEntry entry4 in contacts.Entries)
		{
			NativeEarlyGeometry earlyGeometry = entry4.EarlyGeometry;
			if ((object)earlyGeometry != null && (!earlyGeometryLog.TryGetValue(entry4.Slot, out (ulong, ulong, ulong, uint, long) value5) || value5.Item1 != earlyGeometry.Player || value5.Item2 != earlyGeometry.Source || value5.Item3 != earlyGeometry.Collision || value5.Item4 != earlyGeometry.Sequence || milliseconds - value5.Item5 >= 100))
			{
				earlyGeometryLog[entry4.Slot] = (earlyGeometry.Player, earlyGeometry.Source, earlyGeometry.Collision, earlyGeometry.Sequence, milliseconds);
				injuryJournal?.ObserveEarlyGeometry(earlyGeometry, milliseconds);
				RecordEvent("native_early_geometry", new
				{
					Epoch = native.Epoch,
					FeatureMask = native.FeatureMask,
					Slot = entry4.Slot,
					Status = entry4.Status,
					EligibilityFlags = entry4.EligibilityFlags,
					EarliestCollisionTime = entry4.EarliestCollisionTime,
					geometry = earlyGeometry,
					claim = "current_spheres_only_future_contact_unproven"
				});
			}
		}
	}
}
