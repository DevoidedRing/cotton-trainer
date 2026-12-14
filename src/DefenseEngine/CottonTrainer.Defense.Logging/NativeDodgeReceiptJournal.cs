using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Channels;
using System.Threading.Tasks;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense.Logging;

internal sealed class NativeDodgeReceiptJournal : IDisposable
{
	private sealed class Capture
	{
		internal readonly ulong Ordinal;

		internal ulong RequestsStart;

		internal ulong RequestsEnd;

		internal ulong RequestCount;

		internal long StartedAt;

		internal long LastRequestAt;

		internal readonly DateTime StartedAtLocal;

		internal NativeDodgeSnapshot StartStatus;

		internal NativeDodgeSnapshot EndStatus;

		internal NativeDodgeSnapshot LastRequestStatus;

		internal readonly List<NativeDodgeSnapshot> RequestStates;

		internal readonly List<NativeExecutionTraceEvent> Events;

		internal readonly List<NativeExecutionTraceEvent> CompactEvents;

		internal readonly List<NativeWorldMotionEntryStatus> WorldPoints;

		internal readonly List<NativeWaveTransitionEntry> WaveTransitions;

		internal readonly List<NativeWaveAppendEntry> WaveAppends;

		private readonly HashSet<ulong> _eventSequences;

		private readonly HashSet<(ulong Epoch, ulong Revision)> _worldKeys;

		private readonly HashSet<(ulong Serial, uint Revision)> _transitionKeys;

		private readonly HashSet<(ulong Sequence, uint Revision)> _appendKeys;

		internal bool TraceTruncated;

		internal bool WorldTruncated;

		internal bool TransitionsTruncated;

		internal bool AppendsTruncated;

		internal bool Truncated;

		internal bool PostComplete;

		internal bool SizeLimited;

		internal bool SummaryOnly;

		internal ulong? WorldOverwriteStart;

		internal ulong? WorldOverwriteEnd;

		internal ulong? WorldUnavailableStart;

		internal ulong? WorldUnavailableEnd;

		internal ulong? WorldUnstableStart;

		internal ulong? WorldUnstableEnd;

		internal ulong? WaveAppendOverwriteStart;

		internal ulong? WaveAppendOverwriteEnd;

		internal ulong? WaveAppendUnpairedStart;

		internal ulong? WaveAppendUnpairedEnd;

		internal ulong? WaveTransitionLostStart;

		internal ulong? WaveTransitionLostEnd;

		internal ulong? WaveTransitionUnknownStart;

		internal ulong? WaveTransitionUnknownEnd;

		internal ulong TraceLost;

		internal ulong TraceDropped;

		internal ulong TraceReadErrors;

		internal bool WorldMotionStatusMissing;

		internal bool WaveAppendStatusMissing;

		internal bool WaveTransitionStatusMissing;

		internal bool CounterResetObserved;

		internal bool SidecarHistoryTruncated;

		internal bool RequestCounterRestart;

		internal bool PreAttachSidecarHistoryUnavailable;

		internal ulong OverflowReceipts;

		internal bool DodgeStatusMissing;

		private bool NativeSourceDataGap
		{
			get
			{
				if (!SidecarHistoryTruncated && !WorldMotionStatusMissing && !WaveTransitionStatusMissing && !WaveAppendStatusMissing && !HasCounterIncrease(WorldOverwriteStart, WorldOverwriteEnd) && !HasCounterIncrease(WorldUnavailableStart, WorldUnavailableEnd) && !HasCounterIncrease(WorldUnstableStart, WorldUnstableEnd) && !HasCounterIncrease(WaveAppendOverwriteStart, WaveAppendOverwriteEnd) && !HasCounterIncrease(WaveAppendUnpairedStart, WaveAppendUnpairedEnd) && !HasCounterIncrease(WaveTransitionLostStart, WaveTransitionLostEnd))
				{
					return HasCounterIncrease(WaveTransitionUnknownStart, WaveTransitionUnknownEnd);
				}
				return true;
			}
		}

		private bool HasSourceIdentityFields => AllRequestThreats().Any((NativeDodgeThreatSnapshot t) => t.Source != 0L && t.Collision != 0L && t.Sequence != 0);

		private int SourceCandidateCount => CandidateFields().Count();

		private string NoEvadePointAttribution
		{
			get
			{
				if (!WorldPoints.Any(IsNoEvadePoint))
				{
					if (!AllRequestThreats().Any((NativeDodgeThreatSnapshot t) => t.NoEvade))
					{
						return "no_no_evade_candidate_fields_observed_request_source_attribution_unknown";
					}
					return "no_exact_point_pair_full_world_points_retained";
				}
				return "matched_native_instance_or_source_identity";
			}
		}

		public Capture(ulong ordinal, ulong requests, ulong count, long at, NativeDodgeSnapshot status)
		{
			Ordinal = ordinal;
			RequestsStart = requests;
			RequestsEnd = requests;
			RequestCount = count;
			StartedAt = at;
			LastRequestAt = at;
			StartedAtLocal = DateTime.Now;
			StartStatus = status;
			EndStatus = status;
			LastRequestStatus = status;
			RequestStates = new List<NativeDodgeSnapshot>();
			Events = new List<NativeExecutionTraceEvent>();
			CompactEvents = new List<NativeExecutionTraceEvent>();
			WorldPoints = new List<NativeWorldMotionEntryStatus>();
			WaveTransitions = new List<NativeWaveTransitionEntry>();
			WaveAppends = new List<NativeWaveAppendEntry>();
			_eventSequences = new HashSet<ulong>();
			_worldKeys = new HashSet<(ulong, ulong)>();
			_transitionKeys = new HashSet<(ulong, uint)>();
			_appendKeys = new HashSet<(ulong, uint)>();
		}

		internal void UpdateTraceQuality(NativeExecutionTraceStatus t)
		{
			TraceLost = Math.Max(TraceLost, t.Lost);
			TraceDropped = Math.Max(TraceDropped, t.Dropped);
			TraceReadErrors = Math.Max(TraceReadErrors, t.ReadErrors);
		}

		internal void ObserveSidecarQuality(NativeWorldMotionStatus? world, NativeWaveTransitionStatus? transitions, NativeWaveAppendStatus? appends)
		{
			WorldMotionStatusMissing |= (object)world == null;
			WaveTransitionStatusMissing |= (object)transitions == null;
			WaveAppendStatusMissing |= (object)appends == null;
			if ((object)world != null)
			{
				ulong valueOrDefault = WorldOverwriteStart.GetValueOrDefault();
				if (!WorldOverwriteStart.HasValue)
				{
					valueOrDefault = world.Overwrites;
					WorldOverwriteStart = valueOrDefault;
				}
				WorldOverwriteEnd = world.Overwrites;
				valueOrDefault = WorldUnavailableStart.GetValueOrDefault();
				if (!WorldUnavailableStart.HasValue)
				{
					valueOrDefault = world.Unavailable;
					WorldUnavailableStart = valueOrDefault;
				}
				WorldUnavailableEnd = world.Unavailable;
				valueOrDefault = WorldUnstableStart.GetValueOrDefault();
				if (!WorldUnstableStart.HasValue)
				{
					valueOrDefault = world.UnstableEntries;
					WorldUnstableStart = valueOrDefault;
				}
				WorldUnstableEnd = world.UnstableEntries;
			}
			if ((object)transitions != null)
			{
				ulong valueOrDefault = WaveTransitionLostStart.GetValueOrDefault();
				if (!WaveTransitionLostStart.HasValue)
				{
					valueOrDefault = transitions.Lost;
					WaveTransitionLostStart = valueOrDefault;
				}
				WaveTransitionLostEnd = transitions.Lost;
				valueOrDefault = WaveTransitionUnknownStart.GetValueOrDefault();
				if (!WaveTransitionUnknownStart.HasValue)
				{
					valueOrDefault = transitions.Unknown;
					WaveTransitionUnknownStart = valueOrDefault;
				}
				WaveTransitionUnknownEnd = transitions.Unknown;
			}
			if ((object)appends != null)
			{
				ulong valueOrDefault = WaveAppendOverwriteStart.GetValueOrDefault();
				if (!WaveAppendOverwriteStart.HasValue)
				{
					valueOrDefault = appends.RingOverwrites;
					WaveAppendOverwriteStart = valueOrDefault;
				}
				WaveAppendOverwriteEnd = appends.RingOverwrites;
				valueOrDefault = WaveAppendUnpairedStart.GetValueOrDefault();
				if (!WaveAppendUnpairedStart.HasValue)
				{
					valueOrDefault = appends.UnpairedOverwrites;
					WaveAppendUnpairedStart = valueOrDefault;
				}
				WaveAppendUnpairedEnd = appends.UnpairedOverwrites;
			}
		}

		internal void SetSidecarBaseline(SidecarSample sample)
		{
			WorldOverwriteStart = sample.WorldOverwrites;
			WorldUnavailableStart = sample.WorldUnavailable;
			WorldUnstableStart = sample.WorldUnstable;
			WaveTransitionLostStart = sample.TransitionLost;
			WaveTransitionUnknownStart = sample.TransitionUnknown;
			WaveAppendOverwriteStart = sample.AppendOverwrites;
			WaveAppendUnpairedStart = sample.AppendUnpaired;
		}

		internal void AddRequestState(NativeDodgeSnapshot status)
		{
			if (RequestStates.Count == 32)
			{
				RequestStates.RemoveAt(0);
				Truncated = true;
			}
			RequestStates.Add(status);
		}

		internal void Add(NativeExecutionTraceEvent e)
		{
			if (e.Header.Sequence != 0L && !_eventSequences.Add(e.Header.Sequence))
			{
				return;
			}
			if (Events.Count == 256)
			{
				NativeExecutionTraceEvent nativeExecutionTraceEvent = Events[0];
				Events.RemoveAt(0);
				if (nativeExecutionTraceEvent.Header.Sequence != 0L)
				{
					_eventSequences.Remove(nativeExecutionTraceEvent.Header.Sequence);
				}
				TraceTruncated = true;
			}
			Events.Add(e);
			if (CompactEvents.Count < 16)
			{
				CompactEvents.Add(e);
			}
		}

		internal void AddWorld(NativeWorldMotionEntryStatus p)
		{
			if (_worldKeys.Add((p.Epoch, p.Revision)))
			{
				if (WorldPoints.Count == 256)
				{
					NativeWorldMotionEntryStatus nativeWorldMotionEntryStatus = WorldPoints[0];
					WorldPoints.RemoveAt(0);
					_worldKeys.Remove((nativeWorldMotionEntryStatus.Epoch, nativeWorldMotionEntryStatus.Revision));
					WorldTruncated = true;
				}
				WorldPoints.Add(p);
			}
		}

		internal void AddTransition(NativeWaveTransitionEntry e)
		{
			if (_transitionKeys.Add((e.Serial, e.Revision)))
			{
				if (WaveTransitions.Count == 64)
				{
					NativeWaveTransitionEntry nativeWaveTransitionEntry = WaveTransitions[0];
					WaveTransitions.RemoveAt(0);
					_transitionKeys.Remove((nativeWaveTransitionEntry.Serial, nativeWaveTransitionEntry.Revision));
					TransitionsTruncated = true;
				}
				WaveTransitions.Add(e);
			}
		}

		internal void AddAppend(NativeWaveAppendEntry e)
		{
			if (e.Sequence != 0L && _appendKeys.Add((e.Sequence, e.Revision)))
			{
				if (WaveAppends.Count == 64)
				{
					NativeWaveAppendEntry nativeWaveAppendEntry = WaveAppends[0];
					WaveAppends.RemoveAt(0);
					_appendKeys.Remove((nativeWaveAppendEntry.Sequence, nativeWaveAppendEntry.Revision));
					AppendsTruncated = true;
				}
				WaveAppends.Add(e);
			}
		}

		internal void ReduceForSize(bool severe)
		{
			Truncated = (SizeLimited = (TraceTruncated = true));
			SummaryOnly |= severe;
			KeepEnds(Events, severe ? 8 : 16, _eventSequences, (NativeExecutionTraceEvent e) => e.Header.Sequence, (NativeExecutionTraceEvent e) => e.Header.Sequence != 0);
			List<NativeWorldMotionEntryStatus> first = WorldPoints.Where(IsNoEvadePoint).Take(severe ? 8 : 16).ToList();
			int count = (severe ? 16 : 32);
			List<NativeWorldMotionEntryStatus> list = first.Concat(WorldPoints.TakeLast(count)).DistinctBy((NativeWorldMotionEntryStatus p) => (Epoch: p.Epoch, Revision: p.Revision)).Take(count)
				.ToList();
			if (list.Count < WorldPoints.Count)
			{
				WorldTruncated = true;
			}
			WorldPoints.Clear();
			WorldPoints.AddRange(list);
			KeepEnds(WaveTransitions, severe ? 4 : 8, _transitionKeys, (NativeWaveTransitionEntry e) => (Serial: e.Serial, Revision: e.Revision), (NativeWaveTransitionEntry _) => true);
			KeepEnds(WaveAppends, severe ? 4 : 8, _appendKeys, (NativeWaveAppendEntry e) => (Sequence: e.Sequence, Revision: e.Revision), (NativeWaveAppendEntry e) => e.Sequence != 0);
		}

		private static void KeepEnds<T, TKey>(List<T> items, int max, HashSet<TKey> keys, Func<T, TKey> key, Func<T, bool> hasKey) where TKey : notnull
		{
			if (items.Count <= max)
			{
				return;
			}
			T[] collection = items.Take(max / 2).Concat(items.TakeLast(max - max / 2)).ToArray();
			items.Clear();
			items.AddRange(collection);
			keys.Clear();
			foreach (T item in items)
			{
				if (hasKey(item))
				{
					keys.Add(key(item));
				}
			}
		}

		internal object ToEmergencyReceipt(string session)
		{
			return new
			{
				schema = "native-automatic-dodge-receipt-v1",
				session = session,
				trigger = "native_dodge_requests_counter_increase",
				request_count = RequestCount,
				requests_start = RequestsStart,
				requests_end = RequestsEnd,
				request_source_attribution = "unknown_unless_exact_trace_or_action_receipt",
				source_candidates = CandidateFields().Take(32).ToArray(),
				arrow_identity_receipts = (from t in (from t in AllRequestThreats()
						where t.ArrowInstance.HasValue || t.ArrowHandle.HasValue
						select t).Take(32)
					select new
					{
						Source = t.Source,
						Collision = t.Collision,
						Sequence = t.Sequence,
						Epoch = t.Epoch,
						Slot = t.Slot,
						arrow_instance = t.ArrowInstance,
						arrow_handle = t.ArrowHandle,
						arrow_generation = t.ArrowGeneration,
						arrow_identity_quality = t.ArrowIdentityQuality
					}).ToArray(),
				no_evade_world_points = (from p in WorldPoints.Where(IsNoEvadePoint).Take(16)
					select new { p.Epoch, p.Player, p.Source, p.Collision, p.X, p.Y, p.Z, p.W, p.Flags, p.Revision }).ToArray(),
				no_evade_world_point_attribution = NoEvadePointAttribution,
				wave_transition_identities = (from e in WaveTransitions.Take(8)
					select new { e.Serial, e.Request, e.Handle, e.Config, e.Collision, e.Instance, e.Player, e.ActionEpoch, e.StartEpoch, e.ProtectionEpoch }).ToArray(),
				wave_append_identities = (from e in WaveAppends.Take(8)
					select new { e.Sequence, e.Handle, e.Config, e.BirthInstance, e.BirthEpoch, e.BirthRequest, e.Flags, e.Revision }).ToArray(),
				events = (from e in Events.Take(16)
					select new
					{
						Header = e.Header,
						kind = e.KindName
					}).ToArray(),
				start_status = StartStatus,
				end_status = EndStatus,
				quality = new
				{
					capture_truncated = true,
					size_limited = true,
					summary_only = true,
					trace_truncated = true,
					trace_lost = TraceLost,
					trace_dropped = TraceDropped,
					trace_read_errors = TraceReadErrors,
					world_points_truncated = WorldTruncated,
					wave_transitions_truncated = TransitionsTruncated,
					wave_appends_truncated = AppendsTruncated,
					dodge_status_missing = DodgeStatusMissing,
					world_motion_status_missing = WorldMotionStatusMissing,
					wave_transition_status_missing = WaveTransitionStatusMissing,
					wave_append_status_missing = WaveAppendStatusMissing,
					sidecar_history_truncated = SidecarHistoryTruncated,
					counter_reset_observed = CounterResetObserved,
					native_source_data_gap = NativeSourceDataGap,
					world_motion_unstable_entries_delta = Delta(WorldUnstableStart, WorldUnstableEnd),
					post_window_complete = PostComplete,
					pre_attach_sidecar_history_unavailable = PreAttachSidecarHistoryUnavailable,
					source_fields_present = HasSourceIdentityFields,
					source_candidates_ambiguous = (SourceCandidateCount > 1),
					request_counter_restart = RequestCounterRestart
				}
			};
		}

		internal object ToReceipt(string session)
		{
			return new
			{
				schema = "native-automatic-dodge-receipt-v1",
				session = session,
				trigger = "native_dodge_requests_counter_increase",
				request_count = RequestCount,
				requests_start = RequestsStart,
				requests_end = RequestsEnd,
				started_at_local = StartedAtLocal,
				window = new
				{
					pre_ms = 2000,
					post_ms = 1000,
					post_complete = PostComplete
				},
				request_source_attribution = "unknown_unless_exact_trace_or_action_receipt",
				arrow_identity_receipts = (from t in (from t in AllRequestThreats()
						where t.ArrowInstance.HasValue || t.ArrowHandle.HasValue
						select t).Take(32)
					select new
					{
						Source = t.Source,
						Collision = t.Collision,
						Sequence = t.Sequence,
						Epoch = t.Epoch,
						Slot = t.Slot,
						arrow_instance = t.ArrowInstance,
						arrow_handle = t.ArrowHandle,
						arrow_generation = t.ArrowGeneration,
						arrow_identity_quality = t.ArrowIdentityQuality
					}).ToArray(),
				source_candidates = SourceCandidates(),
				request_states = RequestStates,
				start_status = StartStatus,
				last_request_status = LastRequestStatus,
				end_status = EndStatus,
				no_evade_world_points = WorldPoints.Where(IsNoEvadePoint).ToArray(),
				no_evade_world_point_attribution = NoEvadePointAttribution,
				world_points = WorldPoints,
				wave_transitions = WaveTransitions,
				wave_appends = WaveAppends,
				events = (SummaryOnly ? ((object)((IEnumerable<NativeExecutionTraceEvent>)Events).Select((Func<NativeExecutionTraceEvent, object>)((NativeExecutionTraceEvent e) => new
				{
					Header = e.Header,
					kind = e.KindName
				})).ToArray()) : ((object)Events)),
				overflow_receipts = OverflowReceipts,
				claims = new
				{
					iframe = "not_claimed_without_direct_native_or_gameplay_evidence",
					escaped = "not_claimed"
				},
				quality = new
				{
					capture_truncated = (Truncated || TraceTruncated || WorldTruncated || TransitionsTruncated || AppendsTruncated),
					trace_truncated = TraceTruncated,
					world_points_truncated = WorldTruncated,
					wave_transitions_truncated = TransitionsTruncated,
					wave_appends_truncated = AppendsTruncated,
					trace_lost = TraceLost,
					trace_dropped = TraceDropped,
					trace_read_errors = TraceReadErrors,
					size_limited = SizeLimited,
					trace_detail_summary_only = SummaryOnly,
					post_window_complete = PostComplete,
					dodge_status_missing = DodgeStatusMissing,
					counter_reset_observed = CounterResetObserved,
					world_motion_status_missing = WorldMotionStatusMissing,
					wave_transition_status_missing = WaveTransitionStatusMissing,
					wave_append_status_missing = WaveAppendStatusMissing,
					sidecar_history_truncated = SidecarHistoryTruncated,
					pre_attach_sidecar_history_unavailable = PreAttachSidecarHistoryUnavailable,
					native_source_data_gap = NativeSourceDataGap,
					world_motion_overwrites_delta = Delta(WorldOverwriteStart, WorldOverwriteEnd),
					world_motion_unavailable_delta = Delta(WorldUnavailableStart, WorldUnavailableEnd),
					world_motion_unstable_entries_delta = Delta(WorldUnstableStart, WorldUnstableEnd),
					wave_append_ring_overwrites_delta = Delta(WaveAppendOverwriteStart, WaveAppendOverwriteEnd),
					wave_append_unpaired_overwrites_delta = Delta(WaveAppendUnpairedStart, WaveAppendUnpairedEnd),
					wave_transition_lost_delta = Delta(WaveTransitionLostStart, WaveTransitionLostEnd),
					wave_transition_unknown_delta = Delta(WaveTransitionUnknownStart, WaveTransitionUnknownEnd),
					source_fields_present = HasSourceIdentityFields,
					source_candidates_ambiguous = (SourceCandidateCount > 1),
					request_counter_restart = RequestCounterRestart
				}
			};
		}

		private static bool HasCounterIncrease(ulong? start, ulong? end)
		{
			if (start.HasValue && end.HasValue && !(end < start))
			{
				return end > start;
			}
			return true;
		}

		private static ulong? Delta(ulong? start, ulong? end)
		{
			if (start.HasValue && end.HasValue && !(end < start))
			{
				return end - start;
			}
			return null;
		}

		private object SourceCandidates()
		{
			object[] array = CandidateFields().ToArray();
			if (array.Length != 0)
			{
				return new
				{
					status = ((array.Length > 1) ? "ambiguous_candidates" : "candidate_fields_observed"),
					attribution = "not_paired_to_request",
					fields = array
				};
			}
			return new
			{
				status = "unknown",
				reason = "native_source_collision_or_sequence_absent"
			};
		}

		private IEnumerable<NativeDodgeThreatSnapshot> AllRequestThreats()
		{
			return StartStatus.Threats.Concat(RequestStates.SelectMany((NativeDodgeSnapshot s) => s.Threats)).Concat(LastRequestStatus.Threats);
		}

		private IEnumerable<object> CandidateFields()
		{
			return (from t in AllRequestThreats()
				where (t.Source != 0L && t.Collision != 0L && t.Sequence != 0) || t.WaveInstance.HasValue
				select t).DistinctBy((NativeDodgeThreatSnapshot t) => (Source: t.Source, Collision: t.Collision, Sequence: t.Sequence, Epoch: t.Epoch, WaveInstance: t.WaveInstance)).Select((Func<NativeDodgeThreatSnapshot, object>)((NativeDodgeThreatSnapshot t) => new
			{
				status = "candidate_not_attributed",
				Source = t.Source,
				Collision = t.Collision,
				Sequence = t.Sequence,
				Epoch = t.Epoch,
				WaveInstance = t.WaveInstance
			}));
		}

		private bool IsNoEvadePoint(NativeWorldMotionEntryStatus point)
		{
			return AllRequestThreats().Any((NativeDodgeThreatSnapshot t) => t.NoEvade && t.Collision == point.Collision && (t.Epoch == 0L || t.Epoch == point.Epoch) && ((t.WaveInstance.HasValue && point.Instance != 0L && t.WaveInstance == point.Instance) || (t.Source != 0L && t.Source == point.Source && t.Sequence != 0 && t.Sequence == point.SourceSequence)));
		}
	}

	private sealed class Overflow
	{
		internal ulong Receipts;

		internal ulong FirstRequest;

		internal ulong LastRequest;

		internal void Add(Capture c)
		{
			Receipts++;
			if (FirstRequest == 0L)
			{
				FirstRequest = c.RequestsStart;
			}
			LastRequest = c.RequestsEnd;
		}

		internal Capture ToCapture(ulong ordinal, ulong requests)
		{
			return new Capture(ordinal, requests, Receipts, Environment.TickCount64, new NativeDodgeSnapshot(0uL, 0u, 0uL, requests, null, null, null, null, null, Array.Empty<NativeDodgeThreatSnapshot>()))
			{
				Truncated = true,
				PostComplete = false,
				RequestsStart = FirstRequest,
				RequestsEnd = LastRequest,
				OverflowReceipts = Receipts
			};
		}
	}

	private sealed record NativeDodgeSnapshot(ulong Epoch, uint FeatureMask, ulong BoundCreature, ulong DodgeRequests, uint? LastAction, uint? LastHitEvadeResult, ulong? ActiveMoveHash, ulong? DecisionChanges, NativeMotionStatus? Motion, IReadOnlyList<NativeDodgeThreatSnapshot> Threats);

	private sealed record NativeDodgeThreatSnapshot(ulong Source, ulong Collision, uint Sequence, int? Slot, ulong Epoch, ulong HitFlags, uint BlockPhase, uint Qualification, NativeDecisionAudit? Decision, NativeEvadeAttemptStatus? EvadeAttempt, bool NoEvade, ulong? WaveInstance, ulong? ArrowInstance, ulong? ArrowHandle, uint? ArrowGeneration, string ArrowIdentityQuality);

	private sealed record Timed<T>(long At, T Value);

	private readonly record struct TimedSidecarSample(long At, SidecarSample Value);

	private readonly record struct SidecarSample(bool WorldAvailable, ulong? WorldOverwrites, ulong? WorldUnavailable, ulong? WorldUnstable, bool TransitionsAvailable, ulong? TransitionLost, ulong? TransitionUnknown, bool AppendsAvailable, ulong? AppendOverwrites, ulong? AppendUnpaired)
	{
		internal static SidecarSample From(NativeWorldMotionStatus? world, NativeWaveTransitionStatus? transitions, NativeWaveAppendStatus? appends)
		{
			return new SidecarSample((object)world != null, world?.Overwrites, world?.Unavailable, world?.UnstableEntries, (object)transitions != null, transitions?.Lost, transitions?.Unknown, (object)appends != null, appends?.RingOverwrites, appends?.UnpairedOverwrites);
		}
	}

	private const int PreMilliseconds = 2000;

	private const int PostMilliseconds = 1000;

	private const int MaxTraceEvents = 256;

	private const int MaxWorldPoints = 256;

	private const int MaxWaveEntries = 64;

	private const int MaxReceiptsPerSession = 32;

	private const int MaxBytesPerReceipt = 262144;

	private const ulong HitNoEvade = 12884901888uL;

	private readonly string _directory;

	private readonly string _session;

	private readonly ProductLogQuota? _productQuota;

	private readonly List<Timed<NativeExecutionTraceEvent>> _trace = new List<Timed<NativeExecutionTraceEvent>>();

	private readonly List<Timed<NativeWorldMotionEntryStatus>> _world = new List<Timed<NativeWorldMotionEntryStatus>>();

	private readonly List<Timed<NativeWaveTransitionEntry>> _transitions = new List<Timed<NativeWaveTransitionEntry>>();

	private readonly List<Timed<NativeWaveAppendEntry>> _appends = new List<Timed<NativeWaveAppendEntry>>();

	private readonly List<TimedSidecarSample> _sidecarSamples = new List<TimedSidecarSample>();

	private readonly List<Capture> _pending = new List<Capture>();

	private readonly HashSet<ulong> _seenTrace = new HashSet<ulong>();

	private readonly Queue<ulong> _seenTraceOrder = new Queue<ulong>();

	private readonly HashSet<(ulong Epoch, ulong Revision, ulong Source, ulong Collision)> _seenWorld = new HashSet<(ulong, ulong, ulong, ulong)>();

	private readonly Queue<(ulong Epoch, ulong Revision, ulong Source, ulong Collision)> _seenWorldOrder = new Queue<(ulong, ulong, ulong, ulong)>();

	private readonly HashSet<(ulong Serial, uint Revision)> _seenTransitions = new HashSet<(ulong, uint)>();

	private readonly Queue<(ulong Serial, uint Revision)> _seenTransitionOrder = new Queue<(ulong, uint)>();

	private readonly HashSet<(ulong Sequence, uint Revision)> _seenAppends = new HashSet<(ulong, uint)>();

	private readonly Queue<(ulong Sequence, uint Revision)> _seenAppendOrder = new Queue<(ulong, uint)>();

	private readonly Channel<Capture> _writes = Channel.CreateBounded<Capture>(new BoundedChannelOptions(8)
	{
		SingleReader = true,
		SingleWriter = true,
		FullMode = BoundedChannelFullMode.Wait
	});

	private readonly Task _writer;

	private ulong _lastRequests;

	private ulong _lastTraceCaptured;

	private bool _hasRequestBaseline;

	private ulong _receiptOrdinal;

	private long _traceEvictedAt = long.MinValue;

	private long _worldEvictedAt = long.MinValue;

	private long _transitionEvictedAt = long.MinValue;

	private long _appendEvictedAt = long.MinValue;

	private long _lastDodgeUnavailableAt = long.MinValue;

	private long _lastCounterResetAt = long.MinValue;

	private ulong _lastWorldNext;

	private ulong _lastWorldCalls;

	private ulong _lastWorldLastEpoch;

	private ulong _lastTransitionSerial;

	private ulong _lastAppendSequence;

	private ulong _lastWorldRevision;

	private ulong _lastTransitionChanges;

	private ulong _lastAppendEntriesWritten;

	private ulong _lastAppendReturnCalls;

	private bool _hasWorldCursor;

	private bool _hasTransitionCursor;

	private bool _hasAppendCursor;

	private long? _worldBaselineAt;

	private long? _transitionBaselineAt;

	private long? _appendBaselineAt;

	private long _rateWindow = long.MinValue;

	private int _writesInWindow;

	private Overflow? _overflow;

	private bool _disabled;

	private bool _disposed;

	internal string? LastError { get; private set; }

	internal NativeDodgeReceiptJournal(string? researchDirectory = null, int gameProcessId = 0, ProductLogQuota? productQuota = null)
	{
		_directory = Path.Combine(researchDirectory ?? TrainerLogPaths.ResearchLogDirectory, "automatic-dodge-receipts");
		_session = $"{DateTime.Now:yyyyMMdd-HHmmss}-{gameProcessId}-{Guid.NewGuid():N}";
		_productQuota = productQuota;
		_writer = Task.Run((Func<Task?>)WriteAsync);
	}

	internal void Observe(NativeDefenseStatus status, long nowMilliseconds, NativeWorldMotionStatus? worldMotion = null, NativeWaveTransitionStatus? transitions = null, NativeWaveAppendStatus? appends = null)
	{
		if (_disabled || _disposed)
		{
			return;
		}
		if ((object)worldMotion == null)
		{
			worldMotion = status.WorldMotion;
		}
		if ((object)transitions == null)
		{
			transitions = status.WaveTransition;
		}
		if ((object)appends == null)
		{
			appends = status.WaveAppend;
		}
		try
		{
			ObserveCore(status, nowMilliseconds, worldMotion, transitions, appends);
		}
		catch (Exception exception)
		{
			Disable(exception);
		}
	}

	internal void Disable(Exception exception)
	{
		if (LastError == null)
		{
			string text = (LastError = exception.ToString());
		}
		_disabled = true;
	}

	private void ObserveCore(NativeDefenseStatus status, long nowMilliseconds, NativeWorldMotionStatus? worldMotion = null, NativeWaveTransitionStatus? transitions = null, NativeWaveAppendStatus? appends = null)
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		NativeExecutionTraceStatus executionTrace = status.ExecutionTrace;
		if ((object)executionTrace != null)
		{
			if (executionTrace.Captured < _lastTraceCaptured)
			{
				_seenTrace.Clear();
				_seenTraceOrder.Clear();
				foreach (Capture item in _pending)
				{
					item.TraceTruncated = true;
				}
			}
			_lastTraceCaptured = executionTrace.Captured;
			foreach (NativeExecutionTraceEvent @event in executionTrace.Events)
			{
				ulong sequence = @event.Header.Sequence;
				if (sequence != 0L && !_seenTrace.Add(sequence))
				{
					continue;
				}
				if (sequence != 0L)
				{
					_seenTraceOrder.Enqueue(sequence);
					if (_seenTraceOrder.Count > 8192)
					{
						_seenTrace.Remove(_seenTraceOrder.Dequeue());
					}
				}
				AddBounded(_trace, new Timed<NativeExecutionTraceEvent>(nowMilliseconds, @event), 256, delegate(Capture p)
				{
					p.TraceTruncated = true;
				}, delegate(long evictedAt)
				{
					_traceEvictedAt = evictedAt;
				});
			}
			foreach (Capture item2 in _pending)
			{
				item2.UpdateTraceQuality(executionTrace);
			}
		}
		if ((object)worldMotion != null)
		{
			bool flag = _hasWorldCursor && (worldMotion.Revision < _lastWorldRevision || worldMotion.Calls < _lastWorldCalls || worldMotion.LastEpoch < _lastWorldLastEpoch);
			bool flag2 = !_hasWorldCursor;
			bool flag3 = !flag2 && (flag || worldMotion.Next != _lastWorldNext || worldMotion.Revision != _lastWorldRevision || worldMotion.Calls != _lastWorldCalls || worldMotion.LastEpoch != _lastWorldLastEpoch);
			if (flag)
			{
				_seenWorld.Clear();
				_seenWorldOrder.Clear();
				foreach (Capture item3 in _pending)
				{
					item3.WorldTruncated = true;
				}
				_worldEvictedAt = nowMilliseconds;
				_worldBaselineAt = nowMilliseconds;
			}
			if (flag2 || flag)
			{
				foreach (NativeWorldMotionEntryStatus entry in worldMotion.Entries)
				{
					Remember(_seenWorld, _seenWorldOrder, (entry.Epoch, entry.Revision, entry.Source, entry.Collision), 512);
				}
			}
			else if (flag3)
			{
				foreach (NativeWorldMotionEntryStatus entry2 in worldMotion.Entries)
				{
					if (Remember(_seenWorld, _seenWorldOrder, (entry2.Epoch, entry2.Revision, entry2.Source, entry2.Collision), 512))
					{
						AddBounded(_world, new Timed<NativeWorldMotionEntryStatus>(nowMilliseconds, entry2), 256, delegate(Capture p)
						{
							p.WorldTruncated = true;
						}, delegate(long evictedAt)
						{
							_worldEvictedAt = evictedAt;
						});
					}
				}
			}
			long valueOrDefault = _worldBaselineAt.GetValueOrDefault();
			if (!_worldBaselineAt.HasValue)
			{
				valueOrDefault = nowMilliseconds;
				_worldBaselineAt = valueOrDefault;
			}
			_hasWorldCursor = true;
			_lastWorldNext = worldMotion.Next;
			_lastWorldRevision = worldMotion.Revision;
			_lastWorldCalls = worldMotion.Calls;
			_lastWorldLastEpoch = worldMotion.LastEpoch;
		}
		if ((object)transitions != null)
		{
			bool flag4 = _hasTransitionCursor && transitions.NextSerial < _lastTransitionSerial;
			bool flag5 = !_hasTransitionCursor;
			bool flag6 = !flag5 && (flag4 || transitions.NextSerial != _lastTransitionSerial || transitions.Changes != _lastTransitionChanges);
			if (flag4)
			{
				_seenTransitions.Clear();
				_seenTransitionOrder.Clear();
				foreach (Capture item4 in _pending)
				{
					item4.TransitionsTruncated = true;
				}
				_transitionEvictedAt = nowMilliseconds;
				_transitionBaselineAt = nowMilliseconds;
			}
			if (flag5 || flag4)
			{
				foreach (NativeWaveTransitionEntry entry3 in transitions.Entries)
				{
					Remember(_seenTransitions, _seenTransitionOrder, (entry3.Serial, entry3.Revision), 128);
				}
			}
			else if (flag6)
			{
				foreach (NativeWaveTransitionEntry entry4 in transitions.Entries)
				{
					if (Remember(_seenTransitions, _seenTransitionOrder, (entry4.Serial, entry4.Revision), 128))
					{
						AddBounded(_transitions, new Timed<NativeWaveTransitionEntry>(nowMilliseconds, entry4), 64, delegate(Capture p)
						{
							p.TransitionsTruncated = true;
						}, delegate(long evictedAt)
						{
							_transitionEvictedAt = evictedAt;
						});
					}
				}
			}
			long valueOrDefault = _transitionBaselineAt.GetValueOrDefault();
			if (!_transitionBaselineAt.HasValue)
			{
				valueOrDefault = nowMilliseconds;
				_transitionBaselineAt = valueOrDefault;
			}
			_hasTransitionCursor = true;
			_lastTransitionSerial = transitions.NextSerial;
			_lastTransitionChanges = transitions.Changes;
		}
		if ((object)appends != null)
		{
			bool flag7 = _hasAppendCursor && appends.NextSequence < _lastAppendSequence;
			bool flag8 = !_hasAppendCursor;
			bool flag9 = !flag8 && (flag7 || appends.NextSequence != _lastAppendSequence || appends.EntriesWritten != _lastAppendEntriesWritten || appends.ReturnCalls != _lastAppendReturnCalls);
			if (flag7)
			{
				_seenAppends.Clear();
				_seenAppendOrder.Clear();
				foreach (Capture item5 in _pending)
				{
					item5.AppendsTruncated = true;
				}
				_appendEvictedAt = nowMilliseconds;
				_appendBaselineAt = nowMilliseconds;
			}
			if (flag8 || flag7)
			{
				foreach (NativeWaveAppendEntry entry5 in appends.Entries)
				{
					if (entry5.Sequence != 0L)
					{
						Remember(_seenAppends, _seenAppendOrder, (entry5.Sequence, entry5.Revision), 128);
					}
				}
			}
			else if (flag9)
			{
				foreach (NativeWaveAppendEntry entry6 in appends.Entries)
				{
					if (entry6.Sequence != 0L && Remember(_seenAppends, _seenAppendOrder, (entry6.Sequence, entry6.Revision), 128))
					{
						AddBounded(_appends, new Timed<NativeWaveAppendEntry>(nowMilliseconds, entry6), 64, delegate(Capture p)
						{
							p.AppendsTruncated = true;
						}, delegate(long evictedAt)
						{
							_appendEvictedAt = evictedAt;
						});
					}
				}
			}
			long valueOrDefault = _appendBaselineAt.GetValueOrDefault();
			if (!_appendBaselineAt.HasValue)
			{
				valueOrDefault = nowMilliseconds;
				_appendBaselineAt = valueOrDefault;
			}
			_hasAppendCursor = true;
			_lastAppendSequence = appends.NextSequence;
			_lastAppendEntriesWritten = appends.EntriesWritten;
			_lastAppendReturnCalls = appends.ReturnCalls;
		}
		_sidecarSamples.Add(new TimedSidecarSample(nowMilliseconds, SidecarSample.From(worldMotion, transitions, appends)));
		if (_sidecarSamples.Count > 512)
		{
			long at = _sidecarSamples[0].At;
			_sidecarSamples.RemoveAt(0);
			foreach (Capture item6 in _pending)
			{
				if (at >= item6.StartedAt - 2000 && at <= item6.LastRequestAt + 1000)
				{
					item6.SidecarHistoryTruncated = true;
				}
			}
		}
		foreach (Capture item7 in _pending)
		{
			item7.EndStatus = Snapshot(status);
			if ((object)status.Dodge == null)
			{
				item7.DodgeStatusMissing = true;
			}
			item7.ObserveSidecarQuality(worldMotion, transitions, appends);
			CaptureCurrent(item7, nowMilliseconds);
		}
		if ((object)status.Dodge == null)
		{
			_lastDodgeUnavailableAt = nowMilliseconds;
		}
		else
		{
			ulong dodgeRequests = status.Dodge.DodgeRequests;
			if (!_hasRequestBaseline)
			{
				_lastRequests = dodgeRequests;
				_hasRequestBaseline = true;
			}
			if (dodgeRequests > _lastRequests)
			{
				ulong num = dodgeRequests - _lastRequests;
				Capture capture = _pending.LastOrDefault((Capture c) => nowMilliseconds - c.LastRequestAt <= 1000);
				if (capture != null)
				{
					checked
					{
						capture.RequestCount += num;
						capture.RequestsEnd = dodgeRequests;
						capture.LastRequestAt = nowMilliseconds;
						capture.LastRequestStatus = Snapshot(status);
						capture.AddRequestState(capture.LastRequestStatus);
						capture.PostComplete = false;
					}
				}
				else
				{
					Capture capture2 = new Capture(++_receiptOrdinal, dodgeRequests, num, nowMilliseconds, Snapshot(status));
					capture2.AddRequestState(capture2.StartStatus);
					capture2.PreAttachSidecarHistoryUnavailable = SidecarPrehistoryUnavailable(nowMilliseconds);
					capture2.DodgeStatusMissing = _lastDodgeUnavailableAt >= nowMilliseconds - 2000;
					capture2.CounterResetObserved = _lastCounterResetAt >= nowMilliseconds - 2000;
					TimedSidecarSample[] array = _sidecarSamples.Where((TimedSidecarSample s) => s.At >= nowMilliseconds - 2000).ToArray();
					if (array.Length != 0)
					{
						capture2.SetSidecarBaseline(array[0].Value);
					}
					if (array.Any((TimedSidecarSample s) => !s.Value.WorldAvailable))
					{
						capture2.WorldMotionStatusMissing = true;
					}
					if (array.Any((TimedSidecarSample s) => !s.Value.TransitionsAvailable))
					{
						capture2.WaveTransitionStatusMissing = true;
					}
					if (array.Any((TimedSidecarSample s) => !s.Value.AppendsAvailable))
					{
						capture2.WaveAppendStatusMissing = true;
					}
					capture2.ObserveSidecarQuality(worldMotion, transitions, appends);
					capture2.TraceTruncated = _traceEvictedAt >= nowMilliseconds - 2000;
					capture2.WorldTruncated = _worldEvictedAt >= nowMilliseconds - 2000;
					capture2.TransitionsTruncated = _transitionEvictedAt >= nowMilliseconds - 2000;
					capture2.AppendsTruncated = _appendEvictedAt >= nowMilliseconds - 2000;
					foreach (Timed<NativeExecutionTraceEvent> item8 in _trace.Where((Timed<NativeExecutionTraceEvent> e) => e.At >= nowMilliseconds - 2000))
					{
						capture2.Add(item8.Value);
					}
					foreach (Timed<NativeWorldMotionEntryStatus> item9 in _world.Where((Timed<NativeWorldMotionEntryStatus> e) => e.At >= nowMilliseconds - 2000))
					{
						capture2.AddWorld(item9.Value);
					}
					foreach (Timed<NativeWaveTransitionEntry> item10 in _transitions.Where((Timed<NativeWaveTransitionEntry> e) => e.At >= nowMilliseconds - 2000))
					{
						capture2.AddTransition(item10.Value);
					}
					foreach (Timed<NativeWaveAppendEntry> item11 in _appends.Where((Timed<NativeWaveAppendEntry> e) => e.At >= nowMilliseconds - 2000))
					{
						capture2.AddAppend(item11.Value);
					}
					_pending.Add(capture2);
				}
				_lastRequests = dodgeRequests;
			}
			else if (dodgeRequests < _lastRequests)
			{
				foreach (Capture item12 in _pending)
				{
					item12.Truncated = true;
					item12.CounterResetObserved = true;
					item12.RequestCounterRestart = true;
					item12.PostComplete = false;
					Enqueue(item12, nowMilliseconds);
				}
				_pending.Clear();
				_lastRequests = dodgeRequests;
				_lastCounterResetAt = nowMilliseconds;
			}
		}
		for (int num2 = _pending.Count - 1; num2 >= 0; num2--)
		{
			if (nowMilliseconds >= _pending[num2].LastRequestAt + 1000)
			{
				Capture capture3 = _pending[num2];
				_pending.RemoveAt(num2);
				capture3.PostComplete = true;
				Enqueue(capture3, nowMilliseconds);
			}
		}
		Prune(_trace, nowMilliseconds - 2000 - 1000);
		Prune(_world, nowMilliseconds - 2000 - 1000);
		Prune(_transitions, nowMilliseconds - 2000 - 1000);
		Prune(_appends, nowMilliseconds - 2000 - 1000);
		_sidecarSamples.RemoveAll((TimedSidecarSample sample) => sample.At < nowMilliseconds - 2000 - 1000 - 500);
	}

	private static NativeDodgeSnapshot Snapshot(NativeDefenseStatus status)
	{
		NativeDodgeStatus dodge = status.Dodge;
		IReadOnlyList<NativeDodgeThreat> source = dodge?.Threats ?? Array.Empty<NativeDodgeThreat>();
		return new NativeDodgeSnapshot(status.Epoch, status.FeatureMask, status.BoundCreature, dodge?.DodgeRequests ?? 0, dodge?.LastAction, dodge?.LastHitEvadeResult, dodge?.ActiveMoveHash, dodge?.DecisionChanges, dodge?.Motion, source.Select(delegate(NativeDodgeThreat t)
		{
			(uint? Generation, string Quality) tuple = ArrowGeneration(status, t);
			uint? item = tuple.Generation;
			string item2 = tuple.Quality;
			ulong source2 = t.Source;
			ulong collision = t.Collision;
			uint sequence = t.Sequence;
			int? slot = ((t.Slot >= 0) ? new int?(t.Slot) : ((int?)null));
			ulong epoch = t.Epoch;
			ulong hitFlags = t.HitFlags;
			uint blockPhase = t.BlockPhase;
			uint qualification = t.Qualification;
			NativeDecisionAudit? decision = t.Decision;
			NativeEvadeAttemptStatus? evadeAttempt = t.EvadeAttempt;
			bool noEvade = t.HitFlags != 0L && (t.HitFlags & 0x300000000L) == 12884901888L;
			ulong? concussionInstance = t.ConcussionInstance;
			ulong? waveInstance;
			if (!concussionInstance.HasValue)
			{
				ulong? num = t.PreparedWave?.EmittedInstance;
				waveInstance = ((num.HasValue && num.GetValueOrDefault() != 0) ? new ulong?(t.PreparedWave.EmittedInstance) : ((ulong?)null));
			}
			else
			{
				waveInstance = concussionInstance;
			}
			return new NativeDodgeThreatSnapshot(source2, collision, sequence, slot, epoch, hitFlags, blockPhase, qualification, decision, evadeAttempt, noEvade, waveInstance, t.ArrowInstance, t.ArrowHandle, item, item2);
		}).ToArray());
	}

	private static (uint? Generation, string Quality) ArrowGeneration(NativeDefenseStatus status, NativeDodgeThreat threat)
	{
		ulong? arrowInstance = threat.ArrowInstance;
		if (!arrowInstance.HasValue || arrowInstance.GetValueOrDefault() == 0)
		{
			arrowInstance = threat.ArrowHandle;
			if (!arrowInstance.HasValue || arrowInstance.GetValueOrDefault() == 0)
			{
				return (Generation: null, Quality: "not_matched_arrow_or_identity_missing");
			}
		}
		arrowInstance = threat.ArrowInstance;
		if (arrowInstance.HasValue && arrowInstance.GetValueOrDefault() != 0)
		{
			arrowInstance = threat.ArrowHandle;
			if (arrowInstance.HasValue && arrowInstance.GetValueOrDefault() != 0)
			{
				NativeArrowPhaseStatus arrowPhase = status.ArrowPhase;
				if ((object)arrowPhase == null)
				{
					return (Generation: null, Quality: "arrow_phase_unavailable");
				}
				if (!arrowPhase.SnapshotStable)
				{
					return (Generation: null, Quality: "arrow_phase_snapshot_unstable");
				}
				if (arrowPhase.Stage != 2)
				{
					return (Generation: null, Quality: "manager_scan_not_completed");
				}
				if (arrowPhase.RosterCount >= arrowPhase.RosterCapacity)
				{
					return (Generation: null, Quality: "manager_roster_at_capacity_completeness_unknown");
				}
				if (!arrowPhase.CompleteManagerRoster)
				{
					return (Generation: null, Quality: "manager_roster_incomplete");
				}
				if (status.Epoch == 0L || arrowPhase.Epoch != status.Epoch || threat.Epoch != status.Epoch)
				{
					return (Generation: null, Quality: "epoch_mismatch_or_unknown");
				}
				NativeArrowPhaseSampleStatus[] array = (from e in arrowPhase.Entries
					select e.CurrentPreOriginalManagerScan into s
					where s.Present == 1 && s.Arrow == threat.ArrowInstance && s.Handle == threat.ArrowHandle
					select s).ToArray();
				if (array.Length != 1)
				{
					return (Generation: null, Quality: (array.Length == 0) ? "arrow_identity_absent_from_current_roster" : "arrow_identity_ambiguous_in_current_roster");
				}
				NativeArrowPhaseSampleStatus nativeArrowPhaseSampleStatus = array[0];
				if (nativeArrowPhaseSampleStatus.Source != threat.Source || nativeArrowPhaseSampleStatus.Collision != threat.Collision)
				{
					return (Generation: null, Quality: "arrow_identity_source_or_collision_mismatch");
				}
				if (nativeArrowPhaseSampleStatus.Generation == 0)
				{
					return (Generation: null, Quality: "arrow_generation_unknown");
				}
				return (Generation: nativeArrowPhaseSampleStatus.Generation, Quality: "unique_same_epoch_complete_manager_roster");
			}
		}
		return (Generation: null, Quality: "partial_arrow_identity");
	}

	private void CaptureCurrent(Capture capture, long now)
	{
		long num = capture.StartedAt - 2000;
		long num2 = capture.LastRequestAt + 1000;
		foreach (Timed<NativeExecutionTraceEvent> item in _trace)
		{
			if (item.At >= num && item.At <= num2 && item.At <= now)
			{
				capture.Add(item.Value);
			}
		}
		foreach (Timed<NativeWorldMotionEntryStatus> item2 in _world)
		{
			if (item2.At >= num && item2.At <= num2 && item2.At <= now)
			{
				capture.AddWorld(item2.Value);
			}
		}
		foreach (Timed<NativeWaveTransitionEntry> transition in _transitions)
		{
			if (transition.At >= num && transition.At <= num2 && transition.At <= now)
			{
				capture.AddTransition(transition.Value);
			}
		}
		foreach (Timed<NativeWaveAppendEntry> append in _appends)
		{
			if (append.At >= num && append.At <= num2 && append.At <= now)
			{
				capture.AddAppend(append.Value);
			}
		}
	}

	private void AddBounded<T>(List<Timed<T>> list, Timed<T> item, int max, Action<Capture> markTruncated, Action<long> recordEviction)
	{
		if (list.Count == max)
		{
			Timed<T> timed = list[0];
			list.RemoveAt(0);
			recordEviction(timed.At);
			foreach (Capture item2 in _pending)
			{
				if (timed.At >= item2.StartedAt - 2000 && timed.At <= item2.LastRequestAt + 1000)
				{
					markTruncated(item2);
				}
			}
		}
		list.Add(item);
	}

	private static void Prune<T>(List<Timed<T>> list, long before)
	{
		list.RemoveAll((Timed<T> item) => item.At < before);
	}

	private bool SidecarPrehistoryUnavailable(long nowMilliseconds)
	{
		long? worldBaselineAt = _worldBaselineAt;
		if (worldBaselineAt.HasValue)
		{
			worldBaselineAt = _transitionBaselineAt;
			if (worldBaselineAt.HasValue)
			{
				worldBaselineAt = _appendBaselineAt;
				if (worldBaselineAt.HasValue && nowMilliseconds - _worldBaselineAt.Value >= 2000 && nowMilliseconds - _transitionBaselineAt.Value >= 2000)
				{
					return nowMilliseconds - _appendBaselineAt.Value < 2000;
				}
			}
		}
		return true;
	}

	private static bool Remember<TKey>(HashSet<TKey> seen, Queue<TKey> order, TKey key, int max) where TKey : notnull
	{
		if (!seen.Add(key))
		{
			return false;
		}
		order.Enqueue(key);
		if (order.Count > max)
		{
			seen.Remove(order.Dequeue());
		}
		return true;
	}

	private void Enqueue(Capture capture, long now)
	{
		if (_productQuota == null && _receiptOrdinal > 32)
		{
			(_overflow ?? (_overflow = new Overflow())).Add(capture);
			return;
		}
		if (_productQuota != null)
		{
			if (!_writes.Writer.TryWrite(capture))
			{
				(_overflow ?? (_overflow = new Overflow())).Add(capture);
			}
			return;
		}
		if (_rateWindow == long.MinValue || now - _rateWindow >= 1000)
		{
			_rateWindow = now;
			_writesInWindow = 0;
		}
		if (_writesInWindow >= 4 || !_writes.Writer.TryWrite(capture))
		{
			(_overflow ?? (_overflow = new Overflow())).Add(capture);
		}
		else
		{
			_writesInWindow++;
		}
	}

	private async Task WriteAsync()
	{
		await foreach (Capture item in _writes.Reader.ReadAllAsync())
		{
			try
			{
				Directory.CreateDirectory(_directory);
				byte[] array = JsonSerializer.SerializeToUtf8Bytes(item.ToReceipt(_session));
				int num = ((_productQuota == null) ? 262144 : 5242880);
				if (array.Length > num)
				{
					item.ReduceForSize(severe: false);
					array = JsonSerializer.SerializeToUtf8Bytes(item.ToReceipt(_session));
				}
				if (array.Length > num)
				{
					item.ReduceForSize(severe: true);
					array = JsonSerializer.SerializeToUtf8Bytes(item.ToReceipt(_session));
				}
				if (array.Length > num)
				{
					array = JsonSerializer.SerializeToUtf8Bytes(item.ToEmergencyReceipt(_session));
				}
				string path = Path.Combine(_directory, $"CottonTrainer-auto-dodge-{_session}-{item.Ordinal:D4}.json");
				if (_productQuota != null && !_productQuota.TryReserveReplace(path, array.Length))
				{
					throw new IOException("Product research log quota is full");
				}
				await File.WriteAllBytesAsync(path, array).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception ex)
			{
				LastError = ex.ToString();
			}
		}
	}

	public void Dispose()
	{
		if (_disposed)
		{
			return;
		}
		_disposed = true;
		try
		{
			foreach (Capture item2 in _pending)
			{
				item2.Truncated = true;
				item2.PostComplete = false;
				Enqueue(item2, Environment.TickCount64);
			}
			_pending.Clear();
			Overflow overflow = _overflow;
			if (overflow != null)
			{
				Capture item = overflow.ToCapture(++_receiptOrdinal, _lastRequests);
				_writes.Writer.WriteAsync(item).AsTask().GetAwaiter()
					.GetResult();
				_overflow = null;
			}
			_writes.Writer.TryComplete();
			if (!_writer.Wait(TimeSpan.FromSeconds(2L)))
			{
				if (LastError == null)
				{
					string text = (LastError = "dodge_receipt_flush_timeout_after_2s");
				}
			}
			else
			{
				_writer.GetAwaiter().GetResult();
			}
		}
		catch (Exception ex)
		{
			if (LastError == null)
			{
				string text = (LastError = ex.ToString());
			}
			_writes.Writer.TryComplete();
		}
	}
}
