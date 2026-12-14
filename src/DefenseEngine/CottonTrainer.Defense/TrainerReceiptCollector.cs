using System;
using System.Collections.Generic;
using CottonTrainer.Defense.Hooking;
using CottonTrainer.Defense.Logging;

namespace CottonTrainer.Defense;

internal sealed class TrainerReceiptCollector : IDisposable
{
	private readonly Action<string, object> RecordEvent;

	private readonly Action<string> WriteLog;

	private readonly TrainerControllerOptions _options;

	private readonly bool loggingEnabled;

	private readonly NativeInjuryJournal? injuryJournal;

	private readonly NativeProductCombatContext? productCombatContext;

	private readonly NativeDodgeReceiptJournal? dodgeReceiptJournal;

	private readonly NativeArrowStage6ReceiptJournal? arrowStage6Journal;

	private readonly NativeLateArrowReceiptJournal? lateArrowJournal;

	private readonly NativeArrowStage6ReceiptCursor arrowStage6Cursor = new NativeArrowStage6ReceiptCursor();

	private readonly NativeLateArrowReceiptCursor lateArrowCursor = new NativeLateArrowReceiptCursor();

	private NativeExecutionTraceStatus? previousExecutionTrace;

	private string? reportedArrowStage6JournalError;

	private string? reportedLateArrowJournalError;

	internal TrainerReceiptCollector(Action<string, object> record, Action<string> log, TrainerControllerOptions options, ProductLogQuota? quota, int processId, NativeInjuryJournal? injury)
	{
		RecordEvent = record;
		WriteLog = log;
		_options = options;
		loggingEnabled = options.EnableLogging;
		injuryJournal = injury;
		productCombatContext = ((loggingEnabled && options.LoggingPolicy == TrainerLoggingPolicy.Product) ? new NativeProductCombatContext() : null);
		dodgeReceiptJournal = (loggingEnabled ? new NativeDodgeReceiptJournal(options.ResearchLogDirectory, processId, quota) : null);
		arrowStage6Journal = (loggingEnabled ? new NativeArrowStage6ReceiptJournal(options.ResearchLogDirectory, processId, 2097152, quota) : null);
		lateArrowJournal = (loggingEnabled ? new NativeLateArrowReceiptJournal(options.ResearchLogDirectory, processId, 2097152, quota) : null);
	}

	private void ReportArrowStage6JournalError()
	{
		string text = arrowStage6Journal?.LastError;
		if (text == null || text == reportedArrowStage6JournalError)
		{
			return;
		}
		reportedArrowStage6JournalError = text;
		try
		{
			RecordEvent("native_arrow_stage6_sidecar_quality", new
			{
				error = text,
				path = arrowStage6Journal?.CurrentPath
			});
		}
		catch (Exception)
		{
		}
	}

	private void ReportLateArrowJournalError()
	{
		string text = lateArrowJournal?.LastError;
		if (text == null || text == reportedLateArrowJournalError)
		{
			return;
		}
		reportedLateArrowJournalError = text;
		try
		{
			RecordEvent("native_late_arrow_sidecar_quality", new
			{
				error = text,
				path = lateArrowJournal?.CurrentPath
			});
		}
		catch (Exception)
		{
		}
	}

	internal void Observe(NativeDefenseStatus native, long milliseconds)
	{
		NativeExecutionTraceStatus executionTrace = native.ExecutionTrace;
		if ((object)executionTrace != null)
		{
			injuryJournal?.Observe(executionTrace, milliseconds, native);
			IReadOnlyDictionary<ulong, NativeProductCombatContextReceipt> readOnlyDictionary = productCombatContext?.Observe(executionTrace, milliseconds, native);
			if (_options.LoggingPolicy == TrainerLoggingPolicy.Product)
			{
				bool flag = (object)previousExecutionTrace != null && executionTrace.Captured < previousExecutionTrace.Captured;
				foreach (NativeExecutionTraceEvent @event in executionTrace.Events)
				{
					if (@event.Header.Kind != 9 || (!flag && @event.Header.Sequence <= (previousExecutionTrace?.ReadThrough ?? 0)) || !(@event.Data is NativeExecutionTraceHitResultData { Damage: var damage } nativeExecutionTraceHitResultData))
					{
						continue;
					}
					if (!damage.HasValue || !(damage.GetValueOrDefault() > 0f))
					{
						NativeStatusPayload statusPayload = nativeExecutionTraceHitResultData.StatusPayload;
						if ((object)statusPayload == null || !statusPayload.HasObservedEntry)
						{
							continue;
						}
					}
					Action<string, object> recordEvent = RecordEvent;
					float? damage2 = nativeExecutionTraceHitResultData.Damage;
					recordEvent((damage2.HasValue && damage2.GetValueOrDefault() > 0f) ? "native_damage_observed" : "native_status_contact_observed", new
					{
						Sequence = @event.Header.Sequence,
						Epoch = @event.Header.Epoch,
						Player = @event.Header.Player,
						Source = @event.Header.Source,
						Collision = @event.Header.Collision,
						AttackSequence = @event.Header.AttackSequence,
						Flags = @event.Header.Flags,
						Token = @event.Header.Token,
						Input = @event.Header.Input,
						State = @event.Header.State,
						StateHash = @event.Header.StateHash,
						HitFlags = nativeExecutionTraceHitResultData.HitFlags,
						HitContext = nativeExecutionTraceHitResultData.HitContext,
						AttackerHash = nativeExecutionTraceHitResultData.AttackerHash,
						SourceGameObject = nativeExecutionTraceHitResultData.SourceGameObject,
						TargetPartFlags = nativeExecutionTraceHitResultData.TargetPartFlags,
						CollisionFlags = nativeExecutionTraceHitResultData.CollisionFlags,
						Damage = nativeExecutionTraceHitResultData.Damage,
						EvadeResult = nativeExecutionTraceHitResultData.EvadeResult,
						InitialBlocked = nativeExecutionTraceHitResultData.InitialBlocked,
						FinalBlocked = nativeExecutionTraceHitResultData.FinalBlocked,
						RuleCount = nativeExecutionTraceHitResultData.RuleCount,
						ContextCount = nativeExecutionTraceHitResultData.ContextCount,
						AfterHash = nativeExecutionTraceHitResultData.AfterHash,
						LastRequestEpoch = nativeExecutionTraceHitResultData.LastRequestEpoch,
						ModifierSnapshot = nativeExecutionTraceHitResultData.ModifierSnapshot,
						PrimaryModifierPointer = nativeExecutionTraceHitResultData.PrimaryModifierPointer,
						PrimaryModifierSlotIndex = nativeExecutionTraceHitResultData.PrimaryModifierSlotIndex,
						PrimaryModifierSlotMatchCount = nativeExecutionTraceHitResultData.PrimaryModifierSlotMatchCount,
						PrimaryModifierSlotStatus = nativeExecutionTraceHitResultData.PrimaryModifierSlotStatus,
						combatContext = ((readOnlyDictionary != null && readOnlyDictionary.TryGetValue(@event.Header.Sequence, out var value)) ? value : null),
						statusPayloadObserved = (nativeExecutionTraceHitResultData.StatusPayload?.HasObservedEntry ?? false)
					});
				}
			}
		}
		if (loggingEnabled)
		{
			NativeExecutionTraceStatus executionTrace2 = native.ExecutionTrace;
			if ((object)executionTrace2 != null && (executionTrace2.ReadThrough != previousExecutionTrace?.ReadThrough || executionTrace2.Dropped != previousExecutionTrace?.Dropped || executionTrace2.Lost != previousExecutionTrace?.Lost || executionTrace2.ReadErrors != previousExecutionTrace?.ReadErrors))
			{
				string eventsGzipBase = ((executionTrace2.Events.Count == 0) ? null : NativeExecutionTraceEncoding.Encode(executionTrace2.Events));
				RecordEvent("native_execution_trace", new
				{
					Epoch = native.Epoch,
					Captured = executionTrace2.Captured,
					ReadThrough = executionTrace2.ReadThrough,
					Dropped = executionTrace2.Dropped,
					Lost = executionTrace2.Lost,
					ReadErrors = executionTrace2.ReadErrors,
					Format = "gzip-json-v1",
					EventCount = executionTrace2.Events.Count,
					EventsGzipBase64 = eventsGzipBase
				});
			}
		}
		try
		{
			dodgeReceiptJournal?.Observe(native, milliseconds, native.WorldMotion, native.WaveTransition, native.WaveAppend);
		}
		catch (Exception exception)
		{
			dodgeReceiptJournal?.Disable(exception);
		}
		NativeArrowStage6ReceiptStatus arrowStage6Receipts = native.ArrowStage6Receipts;
		if ((object)arrowStage6Receipts != null)
		{
			NativeArrowStage6ReceiptPoll nativeArrowStage6ReceiptPoll = arrowStage6Cursor.Observe(arrowStage6Receipts);
			foreach (NativeArrowStage6Receipt change in nativeArrowStage6ReceiptPoll.Changes)
			{
				var arg = new
				{
					RingSequence = change.RingSequence,
					Epoch = change.Epoch,
					AttemptToken = change.AttemptToken,
					QueryToken = change.QueryToken,
					Source = change.Source,
					RequestEpoch = change.RequestEpoch,
					TargetGameObject = change.TargetGameObject,
					Collision = change.Collision,
					SourceSequence = change.SourceSequence,
					Arrow = change.Arrow,
					ArrowHandle = change.ArrowHandle,
					ArrowGeneration = change.ArrowGeneration,
					SavedState = change.SavedState,
					SavedHash = change.SavedHash,
					CurrentState = change.CurrentState,
					CurrentHash = change.CurrentHash,
					Pending = change.Pending,
					Submitted = change.Submitted,
					GlobalPending = change.GlobalPending,
					DisplacementState = change.DisplacementState,
					SelectedBranch = change.SelectedBranch,
					SelectedWhen = change.SelectedWhen,
					Eta = change.Eta,
					ProtectionOn = change.ProtectionOn,
					ProtectionOff = change.ProtectionOff,
					CurrentClock = change.CurrentClock,
					ProtectionWindowValuesKnown = change.ProtectionWindowValuesKnown,
					SavedSequence = change.SavedSequence,
					CurrentSequence = change.CurrentSequence,
					Event = change.Event,
					EventName = change.EventName,
					StateObservationTime = change.StateObservationTime,
					Reason = change.Reason,
					ReasonName = change.ReasonName,
					Changed = change.Changed,
					ScopeResult = change.ScopeResult,
					Committed = change.Committed,
					Coverage = change.Coverage,
					CoverageValue = change.CoverageValue,
					CoverageCovered = change.CoverageCovered,
					MotionPhase = change.MotionPhase,
					LeaseResult = change.LeaseResult,
					LeaseReason = change.LeaseReason,
					EtaQuality = change.EtaQuality,
					Event25Count = change.Event25Count,
					IdentityQuality = change.IdentityQuality,
					ArrowIdentitySlot = change.ArrowIdentitySlot,
					ArrowIdentityQualityCode = change.ArrowIdentityQualityCode,
					ArrowIdentityQualityName = change.ArrowIdentityQualityName,
					ParentAttemptToken = change.ParentAttemptToken,
					CurrentScopeEpoch = change.CurrentScopeEpoch,
					CurrentScopeQueryToken = change.CurrentScopeQueryToken,
					CurrentScopeRequestEpoch = change.CurrentScopeRequestEpoch,
					ScopeEndCandidateReasonKnown = change.ScopeEndCandidateReasonKnown,
					ScopeEndCandidateReasonCode = change.ScopeEndCandidateReasonCode,
					ScopeEndTracePrefilters = change.ScopeEndTracePrefilters,
					ScopeEndTraceCandidateCount = change.ScopeEndTraceCandidateCount,
					ChangedValue = change.ChangedValue,
					InvalidFlaggedFloatCount = change.InvalidFlaggedFloatCount,
					Flags = change.Flags,
					FollowupPending = change.FollowupPending,
					FollowupConsumed = change.FollowupConsumed,
					GlobalScope = change.GlobalScope,
					Event25Reached = change.Event25Reached,
					InputEdgeWritten = change.InputEdgeWritten,
					InputGetterSeen = change.InputGetterSeen,
					ScopeTraceValid = change.ScopeTraceValid,
					PendingValid = change.PendingValid,
					SubmittedValid = change.SubmittedValid,
					GlobalPendingValid = change.GlobalPendingValid,
					SavedStateValid = change.SavedStateValid,
					CurrentStateValid = change.CurrentStateValid,
					CoverageValid = change.CoverageValid,
					EtaValid = change.EtaValid,
					ProtectionWindowValid = change.ProtectionWindowValid,
					LeaseValid = change.LeaseValid,
					DisplacementValid = change.DisplacementValid,
					TargetGameObjectValid = change.TargetGameObjectValid,
					CurrentClockValid = change.CurrentClockValid,
					InputEdgeAvailable = change.InputEdgeAvailable,
					InputEdgeUnavailable = change.InputEdgeUnavailable,
					ChangedValid = change.ChangedValid,
					CommittedValid = change.CommittedValid,
					AttemptTokenValid = change.AttemptTokenValid,
					RequestEpochValid = change.RequestEpochValid,
					ArrowIdentityValid = change.ArrowIdentityValid,
					ArrowIdentityAmbiguous = change.ArrowIdentityAmbiguous,
					ManagerListClosed = change.ManagerListClosed,
					ScopeMatched = change.ScopeMatched,
					ScopeNoMatch = change.ScopeNoMatch,
					CandidateOverflow = change.CandidateOverflow,
					LogGap = change.LogGap,
					claim = "passive_native_arrow_stage6_ring_record; source_sequence_is_native_response_sequence_not_damage_attack_sequence; no_same_hit_join_or_input_effect"
				};
				arrowStage6Journal?.WriteReceipt(change);
				ReportArrowStage6JournalError();
				RecordEvent("native_arrow_stage6_receipt", arg);
			}
			if (nativeArrowStage6ReceiptPoll.QualityChanged)
			{
				arrowStage6Journal?.WriteQuality(arrowStage6Receipts, nativeArrowStage6ReceiptPoll.LostRanges, nativeArrowStage6ReceiptPoll.RingReset, nativeArrowStage6ReceiptPoll.PendingAttemptsInvalidatedByReset, nativeArrowStage6ReceiptPoll.ManagedPendingEvictions);
				ReportArrowStage6JournalError();
				RecordEvent("native_arrow_stage6_ring_quality", new
				{
					Writes = arrowStage6Receipts.Writes,
					Next = arrowStage6Receipts.Next,
					Dropped = arrowStage6Receipts.Dropped,
					UnstableSlots = arrowStage6Receipts.UnstableSlots,
					MalformedSlots = arrowStage6Receipts.MalformedSlots,
					NotificationChangedDuringRead = arrowStage6Receipts.NotificationChangedDuringRead,
					LostRanges = nativeArrowStage6ReceiptPoll.LostRanges,
					RingReset = nativeArrowStage6ReceiptPoll.RingReset,
					PendingAttemptsInvalidatedByReset = nativeArrowStage6ReceiptPoll.PendingAttemptsInvalidatedByReset,
					ManagedPendingEvictions = nativeArrowStage6ReceiptPoll.ManagedPendingEvictions,
					claim = "per_slot_stamp_checked_ring_quality; revision_is_notification_counter_not_seqlock; missing_tickets_are_not_attack_attribution"
				});
			}
		}
		NativeLateArrowReceiptStatus lateArrowReceipts = native.LateArrowReceipts;
		if ((object)lateArrowReceipts != null)
		{
			NativeLateArrowReceiptPoll nativeLateArrowReceiptPoll = lateArrowCursor.Observe(lateArrowReceipts);
			foreach (NativeLateArrowReceipt change2 in nativeLateArrowReceiptPoll.Changes)
			{
				lateArrowJournal?.WriteReceipt(change2);
				ReportLateArrowJournalError();
				RecordEvent("native_late_arrow_response_receipt", new
				{
					RingSequence = change2.RingSequence,
					Epoch = change2.Epoch,
					Thread = change2.Thread,
					Source = change2.Source,
					Collision = change2.Collision,
					ResponseSequence = change2.ResponseSequence,
					Arrow = (change2.HasArrowTuple ? new ulong?(change2.Arrow) : ((ulong?)null)),
					ArrowHandle = (change2.HasArrowTuple ? new ulong?(change2.ArrowHandle) : ((ulong?)null)),
					ArrowGeneration = (change2.HasArrowTuple ? new ulong?(change2.ArrowGeneration) : ((ulong?)null)),
					ReadQualityName = change2.ReadQualityName,
					Stage = change2.Stage,
					StageName = change2.StageName,
					Action = change2.Action,
					ActionName = change2.ActionName,
					IntendedQueryEvent = change2.IntendedQueryEvent,
					IntendedQueryEventName = change2.IntendedQueryEventName,
					QueryExecuted = change2.QueryExecuted,
					QueryToken = change2.QueryToken,
					QueryResult = change2.QueryResult,
					QueryResultName = change2.QueryResultName,
					GuardProspect = change2.GuardProspect,
					GuardEstablished = change2.GuardEstablished,
					GuardReason = change2.GuardReason,
					GuardReasonName = change2.GuardReasonName,
					GuardReasonValid = change2.GuardReasonValid,
					GuardRecheck = change2.GuardRecheck,
					NativeOffer = change2.NativeOffer,
					CommitAttempted = change2.CommitAttempted,
					CommitReturnRaw = change2.CommitReturnRaw,
					ProductInputOwnerPresent = change2.ProductInputOwnerPresentAtSnapshot,
					DodgeScopeInputEdgeWritten = change2.DodgeScopeInputEdgeWritten,
					InputEdgeMeaningName = change2.InputEdgeMeaningName,
					SkipReasonName = change2.SkipReasonName,
					CandidateEta = change2.CandidateEta,
					ContactTime = change2.ContactTime,
					TimingValid = change2.TimingValid,
					ImminentValidityFlag = change2.ImminentValidityFlag,
					ImminentFlag = change2.ImminentFlag,
					ImminentKnown = change2.ImminentKnown,
					Imminent = change2.Imminent,
					claim = "passive_per_source_action_stage_snapshot; response_sequence_is_not_damage_attack_sequence; no_damage_join"
				});
			}
			if (nativeLateArrowReceiptPoll.QualityChanged)
			{
				lateArrowJournal?.WriteQuality(lateArrowReceipts, nativeLateArrowReceiptPoll.LostRanges, nativeLateArrowReceiptPoll.UnknownRanges, nativeLateArrowReceiptPoll.OverwrittenRanges, nativeLateArrowReceiptPoll.RingReset, nativeLateArrowReceiptPoll.InitialSnapshot);
				ReportLateArrowJournalError();
				RecordEvent("native_late_arrow_receipt_quality", new
				{
					Writes = lateArrowReceipts.Writes,
					Next = lateArrowReceipts.Next,
					Dropped = lateArrowReceipts.Dropped,
					UnstableSlots = lateArrowReceipts.UnstableSlots,
					MalformedSlots = lateArrowReceipts.MalformedSlots,
					NotificationChangedDuringRead = lateArrowReceipts.NotificationChangedDuringRead,
					LostRanges = nativeLateArrowReceiptPoll.LostRanges,
					UnknownRanges = nativeLateArrowReceiptPoll.UnknownRanges,
					OverwrittenRanges = nativeLateArrowReceiptPoll.OverwrittenRanges,
					RingReset = nativeLateArrowReceiptPoll.RingReset,
					InitialSnapshot = nativeLateArrowReceiptPoll.InitialSnapshot,
					UnknownDroppedDelta = nativeLateArrowReceiptPoll.UnknownDroppedDelta,
					claim = "ring_tickets_only; unavailable_or_overwritten_rows_do_not_identify_a_damage_event"
				});
			}
		}
		previousExecutionTrace = native.ExecutionTrace;
	}

	private void SafeLog(string message)
	{
		try
		{
			WriteLog(message);
		}
		catch (Exception)
		{
		}
	}

	public void Dispose()
	{
		try
		{
			lateArrowJournal?.Dispose();
		}
		catch (Exception ex)
		{
			SafeLog("Late Arrow sidecar close failed: " + ex.Message);
		}
		ReportLateArrowJournalError();
		try
		{
			arrowStage6Journal?.Dispose();
		}
		catch (Exception ex2)
		{
			SafeLog("Stage6 sidecar close failed: " + ex2.Message);
		}
		ReportArrowStage6JournalError();
		try
		{
			dodgeReceiptJournal?.Dispose();
		}
		catch (Exception exception)
		{
			try
			{
				dodgeReceiptJournal?.Disable(exception);
			}
			catch (Exception)
			{
			}
		}
		if (dodgeReceiptJournal?.LastError != null)
		{
			try
			{
				RecordEvent("native_automatic_dodge_receipt_quality", new
				{
					error = dodgeReceiptJournal?.LastError
				});
			}
			catch (Exception)
			{
			}
		}
	}
}
