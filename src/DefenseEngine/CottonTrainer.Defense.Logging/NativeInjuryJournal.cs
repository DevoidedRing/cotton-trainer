using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Channels;
using System.Threading.Tasks;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense.Logging;

internal sealed class NativeInjuryJournal : IDisposable
{
	private readonly record struct SourceKey(ulong Player, ulong Source, ulong Collision, uint AttackSequence);

	private readonly record struct TimedEvent(long At, NativeExecutionTraceEvent Event);

	private readonly record struct TimedGeometry(long At, NativeEarlyGeometry Geometry);

	private readonly record struct TimedWaveTransition(long At, NativeWaveTransitionEntry Entry);

	private readonly record struct TimedWaveAppend(long At, NativeWaveAppendEntry Entry);

	private readonly record struct TimedWorldMotion(long At, NativeWorldMotionEntryStatus Entry);

	private sealed record MeterChange(PlayerMeterObservation? Prior, PlayerMeterObservation Current, long At, DateTimeOffset AtLocal);

	private sealed record MeterValueChange(ulong Hash, float? Before, float? After, string Kind);

	private sealed record MeterSnapshotChange(ulong? PriorPlayer, ulong? PriorCreature, string? PriorQuality, PlayerMeterSnapshot Current, IReadOnlyList<MeterValueChange> Changes, bool Continuous, long At, DateTimeOffset AtLocal);

	private sealed class SourceHistory
	{
		internal readonly List<TimedEvent> Events = new List<TimedEvent>();

		internal readonly List<TimedGeometry> EarlyGeometry = new List<TimedGeometry>();

		internal long LastSeen;

		internal bool Truncated;

		internal bool EarlyGeometryTruncated;
	}

	private sealed class Capture
	{
		internal readonly SourceKey Key;

		internal readonly bool IdentityComplete;

		internal readonly ulong HitSequence;

		internal readonly ulong HitEpoch;

		internal readonly ulong HitStateHash;

		internal readonly ulong HitToken;

		internal readonly long HitAt;

		internal readonly DateTimeOffset CapturedAt;

		internal readonly NativeExecutionTraceHitResultData Hit;

		internal readonly bool StatusOnly;

		internal readonly List<HitReceipt> Hits;

		internal ulong LastHitSequence;

		internal ulong HitCount;

		internal double DamageSum;

		internal bool HitDetailsTruncated;

		internal readonly NativeExecutionTraceStatus HitStatus;

		internal readonly ulong EvictedSources;

		internal readonly ulong ReceiptsSummarizedAtHit;

		internal readonly ulong RepeatedAtHit;

		internal readonly ulong TraceGeneration;

		internal ulong RepeatedAtEnd;

		internal readonly int MaxEvents;

		internal readonly NativeEvadeExecutionEvent[] MatchingExecution;

		internal readonly NativeEvadeEvent[] DirectionCandidates;

		internal readonly NativeProtectionStartStatus? ProtectionStartAtHit;

		internal readonly NativeProtectionDecision[] ProtectionDecisions;

		internal readonly ArrowPhaseStatusPoll? ArrowPhaseStatusPollAtHit;

		internal readonly ArrowPhaseHistoryAtHit? ArrowPhaseHistoryAtHit;

		internal readonly List<TimedEvent> Events;

		internal readonly List<TimedGeometry> EarlyGeometry;

		internal readonly List<TimedWaveTransition> WaveTransitions;

		internal readonly List<TimedWaveAppend> WaveAppends;

		internal readonly List<TimedWorldMotion> WorldMotions;

		internal NativeExecutionTraceStatus EndStatus;

		internal bool Truncated;

		internal bool EarlyGeometryTruncated;

		internal bool WaveTransitionsTruncated;

		internal bool WaveAppendsTruncated;

		internal bool WorldMotionTruncated;

		internal bool PostComplete;

		public Capture(SourceKey key, bool identityComplete, ulong hitSequence, ulong hitEpoch, ulong hitStateHash, ulong hitToken, long hitAt, NativeExecutionTraceHitResultData hit, NativeExecutionTraceStatus hitStatus, ulong evictedSources, ulong receiptsSummarizedAtHit, ulong repeatedAtHit, ulong traceGeneration, int maxEvents, NativeDefenseStatus? defenseStatusAtHit, ArrowPhaseStatusPoll? arrowPhaseStatusPollAtHit, ArrowPhaseHistoryAtHit? arrowPhaseHistoryAtHit, bool statusOnly, HitSelectionAssociation selection, HitSourceAssociation sourceSnapshot)
		{
			Key = key;
			IdentityComplete = identityComplete;
			HitSequence = hitSequence;
			HitEpoch = hitEpoch;
			HitStateHash = hitStateHash;
			HitToken = hitToken;
			HitAt = hitAt;
			CapturedAt = DateTimeOffset.Now;
			Hit = hit;
			StatusOnly = statusOnly;
			int num = 1;
			List<HitReceipt> list = new List<HitReceipt>(num);
			CollectionsMarshal.SetCount(list, num);
			CollectionsMarshal.AsSpan(list)[0] = new HitReceipt(hitSequence, key, hit, hitEpoch, hitToken, selection.Receipt, selection.Association, sourceSnapshot.Receipt, sourceSnapshot.Association);
			Hits = list;
			LastHitSequence = hitSequence;
			HitCount = 1uL;
			DamageSum = hit.Damage.GetValueOrDefault();
			HitStatus = hitStatus;
			EvictedSources = evictedSources;
			ReceiptsSummarizedAtHit = receiptsSummarizedAtHit;
			RepeatedAtHit = repeatedAtHit;
			TraceGeneration = traceGeneration;
			RepeatedAtEnd = repeatedAtHit;
			MaxEvents = maxEvents;
			MatchingExecution = (from e in defenseStatusAtHit?.EvadeExecution?.Events
				where e.Player == key.Player && e.Source == key.Source && e.Collision == key.Collision && e.AttackSequence == key.AttackSequence && e.Epoch == hitEpoch
				orderby e.Sequence
				select e).TakeLast(8).ToArray() ?? Array.Empty<NativeEvadeExecutionEvent>();
			DirectionCandidates = defenseStatusAtHit?.Evade?.Events.Where(delegate(NativeEvadeEvent e)
			{
				ulong? primaryModifierPointer = hit.PrimaryModifierPointer;
				return primaryModifierPointer.HasValue && primaryModifierPointer.GetValueOrDefault() != 0 && e.Target == key.Player && e.Epoch == hitEpoch && e.Modifier == hit.PrimaryModifierPointer && e.HitFlags == hit.HitFlags;
			}).TakeLast(16).ToArray() ?? Array.Empty<NativeEvadeEvent>();
			ProtectionStartAtHit = defenseStatusAtHit?.ProtectionStart;
			ProtectionDecisions = defenseStatusAtHit?.Protection?.Decisions.Where(delegate(NativeProtectionDecision d)
			{
				if (d.Epoch == hitEpoch)
				{
					ulong? sourceGameObject = hit.SourceGameObject;
					if (sourceGameObject.HasValue && sourceGameObject.GetValueOrDefault() != 0)
					{
						return d.SourceGameObject == hit.SourceGameObject;
					}
				}
				return false;
			}).Take(16).ToArray() ?? Array.Empty<NativeProtectionDecision>();
			ArrowPhaseStatusPollAtHit = arrowPhaseStatusPollAtHit;
			ArrowPhaseHistoryAtHit = arrowPhaseHistoryAtHit;
			Events = new List<TimedEvent>();
			EarlyGeometry = new List<TimedGeometry>();
			WaveTransitions = new List<TimedWaveTransition>();
			WaveAppends = new List<TimedWaveAppend>();
			WorldMotions = new List<TimedWorldMotion>();
			EndStatus = hitStatus;
		}

		internal void AddHit(NativeExecutionTraceEventHeader header, NativeExecutionTraceHitResultData result, HitSelectionAssociation selection, HitSourceAssociation sourceSnapshot)
		{
			HitCount++;
			LastHitSequence = header.Sequence;
			DamageSum += result.Damage.GetValueOrDefault();
			if (Hits.Count < 512)
			{
				Hits.Add(new HitReceipt(header.Sequence, new SourceKey(header.Player, header.Source, header.Collision, header.AttackSequence), result, header.Epoch, header.Token, selection.Receipt, selection.Association, sourceSnapshot.Receipt, sourceSnapshot.Association));
			}
			else
			{
				HitDetailsTruncated = true;
			}
		}
	}

	private readonly record struct HitReceipt(ulong Sequence, SourceKey Source, NativeExecutionTraceHitResultData Result, ulong Epoch = 0uL, ulong Token = 0uL, NativeExecutionTraceHitSelectionReceiptData? Selection = null, string SelectionAssociation = "unknown_no_exact_pre_kind9_selection_receipt", NativeExecutionTraceHitSourceSnapshotData? SourceSnapshot = null, string SourceSnapshotAssociation = "unknown_no_exact_pre_kind9_source_snapshot");

	private readonly record struct HitSelectionAssociation(NativeExecutionTraceHitSelectionReceiptData? Receipt, string Association);

	private readonly record struct HitSourceAssociation(NativeExecutionTraceHitSourceSnapshotData? Receipt, string Association);

	private sealed record ArrowPhaseStatusPollSample(string Phase, NativeArrowPhaseSampleStatus Identity, string FilterRejectAssociation);

	private sealed record ArrowPhaseStatusPoll(long PolledAtMilliseconds, ulong StatusEpoch, uint Stage, uint SkipReason, ulong RangedScansBefore, ulong RangedScansAfter, ulong FilterCallsBefore, ulong FilterCallsAfter, ulong FilterRejectedBefore, ulong FilterRejectedAfter, ulong ScanGlobalRejectedHandle, ulong ScanGlobalRejectedBody, ulong ScanGlobalRejectedPart, float? ScanGlobalRejectedFraction, string FilterRejectAssociation, uint LateMatchCount, ulong LateSource, ulong LateCollision, ulong LateQueries, ulong LateCommits, ulong LateRejected, ulong LateSelection, int SourceCollisionSampleCount, int DistinctArrowIdentityCount, bool AllMatchingGenerationsKnown, bool SamplesTruncated, IReadOnlyList<ArrowPhaseStatusPollSample> MatchingSamples, string Timing = "status_poll_snapshot_not_hit_instant")
	{
		public string LateResponseAssociation => LateMatchCount switch
		{
			0u => "prior_response_no_source_collision_match", 
			1u => "prior_response_unique_source_collision_match_only", 
			_ => "prior_response_ambiguous_source_collision_match", 
		};

		public string LateResponseTiming => "previous_response_snapshot_at_next_pre_original_refresh_before_current_candidate_queries";

		public string ArrowConsumerScopeAssociation => "status_poll_not_exact_consumer_scope_see_per_hit_native_contact_state";
	}

	private sealed record TimedArrowPhaseSnapshot(long PolledAtMilliseconds, ArrowPhaseStatusPollSample Sample);

	private sealed record ArrowPhaseHistoryEntryAtHit(long PollTimeMilliseconds, long OffsetFromHitCaptureMilliseconds, ArrowPhaseStatusPollSample Sample);

	private sealed record ArrowPhaseHistoryAtHit(int WindowMilliseconds, int TotalAvailable, ulong GlobalWindowExpiredSamples, ulong GlobalCapacityEvictions, bool SourceHistoryMayBeEvicted, int DistinctArrowIdentityCount, bool AllMatchingGenerationsKnown, bool Truncated, string FilterRejectAssociation, IReadOnlyList<ArrowPhaseHistoryEntryAtHit> Samples, string Timing = "monotonic_status_poll_offsets_relative_to_hit_capture_not_hit_instant");

	private sealed class QueueOverflow
	{
		internal ulong Receipts;

		internal ulong CapturedHits;

		internal ulong StatusContacts;

		internal ulong HealthGaps;

		internal ulong HealthDeclineOverlaps;

		internal ulong MeterChanges;

		internal ulong MeterSnapshots;

		internal double DamageSum;

		internal ulong FirstHitSequence;

		internal ulong LastHitSequence;

		internal void Add(object receipt)
		{
			Receipts++;
			if (receipt is Capture capture)
			{
				if (capture.StatusOnly)
				{
					StatusContacts += capture.HitCount;
				}
				else
				{
					CapturedHits += capture.HitCount;
				}
				DamageSum += capture.DamageSum;
				if (FirstHitSequence == 0L)
				{
					FirstHitSequence = capture.HitSequence;
				}
				LastHitSequence = capture.LastHitSequence;
			}
			else if (receipt is HealthGap)
			{
				HealthGaps++;
			}
			else if (receipt is HealthDeclineOverlap)
			{
				HealthDeclineOverlaps++;
			}
			else if (receipt is MeterChange)
			{
				MeterChanges++;
			}
			else if (receipt is MeterSnapshotChange)
			{
				MeterSnapshots++;
			}
		}
	}

	private sealed class HealthGap
	{
		internal readonly ulong Player;

		internal readonly long FirstAt;

		internal long LastAt;

		internal readonly DateTimeOffset FirstAtLocal;

		internal DateTimeOffset LastAtLocal;

		internal readonly float FirstValue;

		internal float LastValue;

		internal ulong Samples;

		internal double DecreaseSum;

		internal readonly ulong ResultCallsAtStart;

		internal ulong ResultCallsEnd;

		public HealthGap(ulong player, float firstValue, float lastValue, ulong resultCalls, long firstAt, DateTimeOffset firstAtLocal)
		{
			Player = player;
			FirstAt = firstAt;
			LastAt = firstAt;
			FirstAtLocal = firstAtLocal;
			LastAtLocal = firstAtLocal;
			FirstValue = firstValue;
			LastValue = lastValue;
			Samples = 1uL;
			DecreaseSum = firstValue - lastValue;
			ResultCallsAtStart = resultCalls;
			ResultCallsEnd = resultCalls;
		}

		internal void Add(float previous, float current, long at, DateTimeOffset atLocal)
		{
			LastAt = at;
			LastAtLocal = atLocal;
			LastValue = current;
			Samples++;
			DecreaseSum += previous - current;
		}
	}

	private sealed class HealthDeclineOverlap
	{
		internal readonly ulong Player;

		internal readonly long FirstAt;

		internal long LastAt;

		internal readonly DateTimeOffset FirstAtLocal;

		internal DateTimeOffset LastAtLocal;

		internal readonly float FirstValue;

		internal float LastValue;

		internal ulong Samples;

		internal ulong OverlapSamples;

		internal double DecreaseSum;

		internal readonly ulong ResultCallsAtStart;

		internal ulong ResultCallsAtEnd;

		internal ulong ResultCallsAtClose;

		internal string CloseReason;

		public HealthDeclineOverlap(ulong player, float firstValue, float lastValue, ulong resultCallsAtStart, ulong resultCallsAtEnd, long firstAt, DateTimeOffset firstAtLocal)
		{
			Player = player;
			FirstAt = firstAt;
			LastAt = firstAt;
			FirstAtLocal = firstAtLocal;
			LastAtLocal = firstAtLocal;
			FirstValue = firstValue;
			LastValue = lastValue;
			Samples = 1uL;
			OverlapSamples = 1uL;
			DecreaseSum = firstValue - lastValue;
			ResultCallsAtStart = resultCallsAtStart;
			ResultCallsAtEnd = resultCallsAtEnd;
			ResultCallsAtClose = resultCallsAtEnd;
			CloseReason = "journal_disposed";
		}

		internal void Add(float previous, float current, ulong resultCalls, long at, DateTimeOffset atLocal)
		{
			LastAt = at;
			LastAtLocal = atLocal;
			LastValue = current;
			Samples++;
			OverlapSamples++;
			DecreaseSum += previous - current;
			ResultCallsAtEnd = resultCalls;
		}
	}

	private const int PreMilliseconds = 2000;

	private const int PostMilliseconds = 1000;

	private const int MaxSources = 32;

	private const int MaxPending = 16;

	private const int MaxDetailedFilesPerSecond = 16;

	private const int MaxHitDetails = 512;

	private const int MaxEarlyGeometrySamples = 32;

	private const int MaxWaveTransitionSamples = 64;

	private const int MaxWaveAppendSamples = 64;

	private const int MaxWorldMotionSamples = 256;

	private const int ArrowPhaseHistoryWindowMilliseconds = 2000;

	private const int MaxArrowPhaseHistorySamples = 256;

	private const int MaxArrowPhaseSamplesPerHit = 32;

	private const int MaxRecentTraceSequences = 65536;

	private const int MaxFileBytes = 5242880;

	private readonly string _directory;

	private readonly string _sessionId;

	private readonly ProductLogQuota? _productQuota;

	private readonly int _maxEvents;

	private readonly Dictionary<SourceKey, SourceHistory> _sources = new Dictionary<SourceKey, SourceHistory>();

	private readonly List<TimedWaveTransition> _waveTransitions = new List<TimedWaveTransition>();

	private long _lastWaveTransitionOverflowAt = long.MinValue;

	private readonly List<TimedWaveAppend> _waveAppends = new List<TimedWaveAppend>();

	private long _lastWaveAppendOverflowAt = long.MinValue;

	private readonly List<TimedWorldMotion> _worldMotions = new List<TimedWorldMotion>();

	private readonly LinkedList<TimedArrowPhaseSnapshot> _arrowPhaseHistory = new LinkedList<TimedArrowPhaseSnapshot>();

	private long _lastWorldMotionOverflowAt = long.MinValue;

	private readonly List<Capture> _pending = new List<Capture>();

	private readonly HashSet<ulong> _recentTraceSequences = new HashSet<ulong>();

	private readonly Queue<ulong> _recentTraceOrder = new Queue<ulong>();

	private readonly Channel<object> _writes = Channel.CreateBounded<object>(new BoundedChannelOptions(32)
	{
		SingleReader = true,
		SingleWriter = true,
		FullMode = BoundedChannelFullMode.Wait
	});

	private readonly Task _writer;

	private ulong _evictedSources;

	private ulong _lastTraceCaptured;

	private ulong _traceGeneration;

	private ulong _repeatedTraceSequences;

	private ulong _lastArrowPhaseCalls;

	private ulong _arrowPhaseHistoryExpired;

	private ulong _arrowPhaseHistoryCapacityEvicted;

	private ulong _receiptsSummarized;

	private QueueOverflow? _overflow;

	private long _fileWindowStart = long.MinValue;

	private int _detailedFilesInWindow;

	private ulong _lastHealthPlayer;

	private float? _lastHealth;

	private ulong _lastHealthResultCalls;

	private HealthGap? _healthGap;

	private HealthDeclineOverlap? _healthDeclineOverlap;

	private PlayerMeterObservation? _lastMeter;

	private PlayerMeterSnapshot? _lastMeters;

	private bool _disposed;

	internal string? LastError { get; private set; }

	internal ulong ReceiptsSummarized => _receiptsSummarized;

	internal NativeInjuryJournal(string? researchDirectory = null, int gameProcessId = 0, int maxEvents = 256, ProductLogQuota? productQuota = null)
	{
		if (maxEvents < 1 || maxEvents > 1024)
		{
			throw new ArgumentOutOfRangeException("maxEvents");
		}
		_maxEvents = maxEvents;
		_productQuota = productQuota;
		_directory = Path.Combine(researchDirectory ?? TrainerLogPaths.ResearchLogDirectory, "injury-evidence");
		_sessionId = $"{DateTime.Now:yyyyMMdd-HHmmss}-{gameProcessId}-{Guid.NewGuid():N}";
		_writer = Task.Run((Func<Task?>)WriteAsync);
	}

	internal void Observe(NativeExecutionTraceStatus status, long nowMilliseconds, NativeDefenseStatus? defenseStatus = null)
	{
		if (_disposed)
		{
			throw new ObjectDisposedException("NativeInjuryJournal");
		}
		ObserveArrowPhaseStatus(defenseStatus?.ArrowPhase, nowMilliseconds);
		bool flag = status.Events.Count != 0 && status.Captured < _lastTraceCaptured && status.Events[0].Header.Sequence <= status.Captured;
		if (flag)
		{
			_traceGeneration++;
			foreach (Capture item in _pending)
			{
				item.Truncated = true;
				Finish(item, item.EndStatus, postComplete: false, nowMilliseconds);
			}
			_pending.Clear();
			_sources.Clear();
			_recentTraceSequences.Clear();
			_recentTraceOrder.Clear();
		}
		_lastTraceCaptured = (flag ? status.Captured : Math.Max(_lastTraceCaptured, status.Captured));
		AdvanceFileWindow(nowMilliseconds);
		FlushCompleted(status, nowMilliseconds);
		foreach (NativeExecutionTraceEvent @event in status.Events)
		{
			if (!Relevant(@event))
			{
				continue;
			}
			NativeExecutionTraceEventHeader header = @event.Header;
			if (header.Sequence != 0L && !_recentTraceSequences.Add(header.Sequence))
			{
				_repeatedTraceSequences++;
				continue;
			}
			if (header.Sequence != 0L)
			{
				_recentTraceOrder.Enqueue(header.Sequence);
				if (_recentTraceOrder.Count > 65536)
				{
					_recentTraceSequences.Remove(_recentTraceOrder.Dequeue());
				}
			}
			bool completeIdentity = header.Player != 0L && header.Source != 0L && header.Collision != 0L && header.AttackSequence != 0;
			SourceKey key = new SourceKey(header.Player, header.Source, header.Collision, header.AttackSequence);
			if (completeIdentity)
			{
				if (!_sources.TryGetValue(key, out SourceHistory value))
				{
					if (_sources.Count == 32)
					{
						SourceKey key2 = _sources.MinBy<KeyValuePair<SourceKey, SourceHistory>, long>((KeyValuePair<SourceKey, SourceHistory> pair) => pair.Value.LastSeen).Key;
						_sources.Remove(key2);
						_evictedSources++;
					}
					_sources.Add(key, value = new SourceHistory());
				}
				value.LastSeen = nowMilliseconds;
				value.Events.Add(new TimedEvent(nowMilliseconds, @event));
				while (value.Events.Count > 0 && value.Events[0].At < nowMilliseconds - 2000)
				{
					value.Events.RemoveAt(0);
				}
				while (value.Events.Count > _maxEvents)
				{
					value.Events.RemoveAt(0);
					value.Truncated = true;
				}
			}
			foreach (Capture item2 in _pending)
			{
				if (item2.IdentityComplete && item2.Key == key && nowMilliseconds <= item2.HitAt + 1000)
				{
					Add(item2, new TimedEvent(nowMilliseconds, @event));
				}
			}
			if (header.Kind != 9 || !(@event.Data is NativeExecutionTraceHitResultData { Damage: var damage } nativeExecutionTraceHitResultData))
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
			float? damage2 = nativeExecutionTraceHitResultData.Damage;
			bool statusOnly = !damage2.HasValue || !(damage2.GetValueOrDefault() > 0f);
			Capture capture = _pending.FirstOrDefault((Capture capture4) => capture4.Key == key && capture4.IdentityComplete == completeIdentity && capture4.StatusOnly == statusOnly && nowMilliseconds <= capture4.HitAt + 1000);
			SourceHistory value2;
			HitSelectionAssociation selection = ((completeIdentity && header.Token != 0L && header.Sequence != 0L && _sources.TryGetValue(key, out value2)) ? FindHitSelection(value2.Events, header) : new HitSelectionAssociation(null, "unknown_incomplete_hit_identity_or_zero_token"));
			SourceHistory value3;
			HitSourceAssociation sourceSnapshot = ((completeIdentity && header.Token != 0L && header.Sequence != 0L && _sources.TryGetValue(key, out value3)) ? FindHitSourceSnapshot(value3.Events, header) : new HitSourceAssociation(null, "unknown_incomplete_hit_identity_or_zero_token"));
			if (capture != null)
			{
				capture.AddHit(header, nativeExecutionTraceHitResultData, selection, sourceSnapshot);
				if (!completeIdentity)
				{
					Add(capture, new TimedEvent(nowMilliseconds, @event));
				}
				continue;
			}
			ArrowPhaseStatusPoll arrowPhaseStatusPollAtHit = SnapshotArrowPhasePoll(defenseStatus?.ArrowPhase, key, nowMilliseconds);
			ArrowPhaseHistoryAtHit arrowPhaseHistoryAtHit = SnapshotArrowPhaseHistory(key, nowMilliseconds);
			Capture capture2 = new Capture(key, completeIdentity, header.Sequence, header.Epoch, header.StateHash, header.Token, nowMilliseconds, nativeExecutionTraceHitResultData, status, _evictedSources, _receiptsSummarized, _repeatedTraceSequences, _traceGeneration, _maxEvents, defenseStatus, arrowPhaseStatusPollAtHit, arrowPhaseHistoryAtHit, statusOnly, selection, sourceSnapshot);
			if (completeIdentity && _sources.TryGetValue(key, out SourceHistory value4))
			{
				capture2.Truncated = value4.Truncated;
				foreach (TimedEvent event2 in value4.Events)
				{
					Add(capture2, event2);
				}
				capture2.EarlyGeometryTruncated = value4.EarlyGeometryTruncated;
				foreach (TimedGeometry item3 in value4.EarlyGeometry)
				{
					AddGeometry(capture2, item3);
				}
			}
			else
			{
				Add(capture2, new TimedEvent(nowMilliseconds, @event));
			}
			if (completeIdentity)
			{
				capture2.WaveTransitionsTruncated = _lastWaveTransitionOverflowAt >= nowMilliseconds - 2000;
				foreach (TimedWaveTransition waveTransition in _waveTransitions)
				{
					if (waveTransition.At >= nowMilliseconds - 2000 && waveTransition.Entry.Player == key.Player && waveTransition.Entry.Owner == key.Source)
					{
						AddWaveTransition(capture2, waveTransition);
					}
				}
			}
			capture2.WaveAppendsTruncated = _lastWaveAppendOverflowAt >= nowMilliseconds - 2000;
			foreach (TimedWaveAppend waveAppend in _waveAppends)
			{
				if (waveAppend.At >= nowMilliseconds - 2000)
				{
					AddWaveAppend(capture2, waveAppend);
				}
			}
			capture2.WorldMotionTruncated = _lastWorldMotionOverflowAt >= nowMilliseconds - 2000;
			foreach (TimedWorldMotion worldMotion in _worldMotions)
			{
				if (worldMotion.At >= nowMilliseconds - 2000 && worldMotion.Entry.Player == key.Player)
				{
					AddWorldMotion(capture2, worldMotion);
				}
			}
			if (_pending.Count == 16)
			{
				Capture capture3 = _pending[0];
				_pending.RemoveAt(0);
				capture3.Truncated = true;
				Finish(capture3, status, postComplete: false, nowMilliseconds);
			}
			_pending.Add(capture2);
		}
		foreach (Capture item4 in _pending)
		{
			item4.EndStatus = status;
		}
		FlushCompleted(status, nowMilliseconds);
		SourceKey[] array = (from pair in _sources
			where nowMilliseconds - pair.Value.LastSeen > 2000
			select pair.Key).ToArray();
		foreach (SourceKey key3 in array)
		{
			_sources.Remove(key3);
		}
	}

	internal void ObserveEarlyGeometry(NativeEarlyGeometry geometry, long nowMilliseconds)
	{
		if (_disposed)
		{
			throw new ObjectDisposedException("NativeInjuryJournal");
		}
		if (geometry.Player == 0L || geometry.Source == 0L || geometry.Collision == 0L || geometry.Sequence == 0 || (geometry.Quality & 1) == 0)
		{
			return;
		}
		SourceKey sourceKey = new SourceKey(geometry.Player, geometry.Source, geometry.Collision, geometry.Sequence);
		if (!_sources.TryGetValue(sourceKey, out SourceHistory value))
		{
			if (_sources.Count == 32)
			{
				SourceKey key = _sources.MinBy<KeyValuePair<SourceKey, SourceHistory>, long>((KeyValuePair<SourceKey, SourceHistory> pair) => pair.Value.LastSeen).Key;
				_sources.Remove(key);
				_evictedSources++;
			}
			_sources.Add(sourceKey, value = new SourceHistory());
		}
		value.LastSeen = nowMilliseconds;
		value.EarlyGeometry.Add(new TimedGeometry(nowMilliseconds, geometry));
		while (value.EarlyGeometry.Count > 0 && value.EarlyGeometry[0].At < nowMilliseconds - 2000)
		{
			value.EarlyGeometry.RemoveAt(0);
		}
		while (value.EarlyGeometry.Count > 32)
		{
			value.EarlyGeometry.RemoveAt(0);
			value.EarlyGeometryTruncated = true;
		}
		foreach (Capture item in _pending)
		{
			if (item.IdentityComplete && item.Key == sourceKey && nowMilliseconds <= item.HitAt + 1000)
			{
				AddGeometry(item, new TimedGeometry(nowMilliseconds, geometry));
			}
		}
	}

	internal void ObserveWaveTransition(NativeWaveTransitionEntry entry, long nowMilliseconds)
	{
		if (_disposed)
		{
			throw new ObjectDisposedException("NativeInjuryJournal");
		}
		if (entry.Serial == 0L || entry.Player == 0L || entry.Owner == 0L)
		{
			return;
		}
		TimedWaveTransition item = new TimedWaveTransition(nowMilliseconds, entry);
		_waveTransitions.Add(item);
		while (_waveTransitions.Count > 0 && _waveTransitions[0].At < nowMilliseconds - 2000)
		{
			_waveTransitions.RemoveAt(0);
		}
		while (_waveTransitions.Count > 64)
		{
			_waveTransitions.RemoveAt(0);
			_lastWaveTransitionOverflowAt = nowMilliseconds;
		}
		foreach (Capture item2 in _pending)
		{
			if (item2.IdentityComplete && item2.Key.Player == entry.Player && item2.Key.Source == entry.Owner && nowMilliseconds <= item2.HitAt + 1000)
			{
				AddWaveTransition(item2, item);
			}
		}
	}

	internal void ObserveWaveAppend(NativeWaveAppendEntry entry, long nowMilliseconds)
	{
		if (_disposed)
		{
			throw new ObjectDisposedException("NativeInjuryJournal");
		}
		if (entry.Sequence == 0L)
		{
			return;
		}
		TimedWaveAppend item = new TimedWaveAppend(nowMilliseconds, entry);
		_waveAppends.Add(item);
		while (_waveAppends.Count > 0 && _waveAppends[0].At < nowMilliseconds - 2000)
		{
			_waveAppends.RemoveAt(0);
		}
		while (_waveAppends.Count > 64)
		{
			_waveAppends.RemoveAt(0);
			_lastWaveAppendOverflowAt = nowMilliseconds;
		}
		foreach (Capture item2 in _pending)
		{
			if (nowMilliseconds <= item2.HitAt + 1000)
			{
				AddWaveAppend(item2, item);
			}
		}
	}

	internal void ObserveWorldMotion(NativeWorldMotionEntryStatus entry, long nowMilliseconds)
	{
		if (_disposed)
		{
			throw new ObjectDisposedException("NativeInjuryJournal");
		}
		if (entry.Epoch == 0L || entry.Player == 0L)
		{
			return;
		}
		TimedWorldMotion item = new TimedWorldMotion(nowMilliseconds, entry);
		_worldMotions.Add(item);
		while (_worldMotions.Count > 0 && _worldMotions[0].At < nowMilliseconds - 2000)
		{
			_worldMotions.RemoveAt(0);
		}
		while (_worldMotions.Count > 256)
		{
			_worldMotions.RemoveAt(0);
			_lastWorldMotionOverflowAt = nowMilliseconds;
		}
		foreach (Capture item2 in _pending)
		{
			if (item2.Key.Player == entry.Player && nowMilliseconds <= item2.HitAt + 1000)
			{
				AddWorldMotion(item2, item);
			}
		}
	}

	internal void ObserveHealth(ulong player, float? current, ulong resultCalls, long nowMilliseconds)
	{
		if (_disposed)
		{
			throw new ObjectDisposedException("NativeInjuryJournal");
		}
		HealthDeclineOverlap healthDeclineOverlap = _healthDeclineOverlap;
		if (healthDeclineOverlap != null && (nowMilliseconds > healthDeclineOverlap.FirstAt + 1000 || player != healthDeclineOverlap.Player))
		{
			CloseHealthDeclineOverlap(resultCalls, nowMilliseconds, (player == healthDeclineOverlap.Player) ? "one_second_window_elapsed" : ((player == 0L) ? "invalid_player_binding" : "player_changed"));
		}
		HealthGap healthGap = _healthGap;
		if (healthGap != null && (nowMilliseconds > healthGap.FirstAt + 1000 || player != healthGap.Player))
		{
			healthGap.ResultCallsEnd = resultCalls;
			Enqueue(healthGap, nowMilliseconds);
			_healthGap = null;
		}
		AdvanceFileWindow(nowMilliseconds);
		float valueOrDefault;
		if (player != 0L && current.HasValue)
		{
			valueOrDefault = current.GetValueOrDefault();
			if (float.IsFinite(valueOrDefault) && !(valueOrDefault < 0f))
			{
				if (_lastHealthPlayer == player)
				{
					float? lastHealth = _lastHealth;
					if (lastHealth.HasValue)
					{
						float valueOrDefault2 = lastHealth.GetValueOrDefault();
						if (valueOrDefault < valueOrDefault2)
						{
							DateTimeOffset now = DateTimeOffset.Now;
							if (resultCalls == _lastHealthResultCalls)
							{
								HealthGap healthGap2 = _healthGap;
								if (healthGap2 != null)
								{
									ulong player2 = healthGap2.Player;
									if (player2 == player)
									{
										healthGap2.Add(valueOrDefault2, valueOrDefault, nowMilliseconds, now);
										goto IL_01bb;
									}
								}
								_healthGap = new HealthGap(player, valueOrDefault2, valueOrDefault, resultCalls, nowMilliseconds, now);
							}
							else
							{
								HealthDeclineOverlap healthDeclineOverlap2 = _healthDeclineOverlap;
								if (healthDeclineOverlap2 != null)
								{
									ulong player3 = healthDeclineOverlap2.Player;
									if (player3 == player)
									{
										healthDeclineOverlap2.Add(valueOrDefault2, valueOrDefault, resultCalls, nowMilliseconds, now);
										goto IL_01bb;
									}
								}
								_healthDeclineOverlap = new HealthDeclineOverlap(player, valueOrDefault2, valueOrDefault, _lastHealthResultCalls, resultCalls, nowMilliseconds, now);
							}
						}
					}
				}
				goto IL_01bb;
			}
		}
		if (_healthDeclineOverlap != null)
		{
			CloseHealthDeclineOverlap(resultCalls, nowMilliseconds, (player == 0L) ? "invalid_player_binding" : "health_sample_unavailable");
		}
		_lastHealthPlayer = 0uL;
		_lastHealth = null;
		return;
		IL_01bb:
		_lastHealthPlayer = player;
		_lastHealth = valueOrDefault;
		_lastHealthResultCalls = resultCalls;
		HealthGap healthGap3 = _healthGap;
		if (healthGap3 != null)
		{
			healthGap3.ResultCallsEnd = resultCalls;
		}
	}

	internal void ObserveMeter(PlayerMeterObservation observation, long nowMilliseconds)
	{
		if (_disposed)
		{
			throw new ObjectDisposedException("NativeInjuryJournal");
		}
		if (!(_lastMeter == observation))
		{
			PlayerMeterObservation lastMeter = _lastMeter;
			if ((object)lastMeter == null || lastMeter.Player != observation.Player || lastMeter.Creature != observation.Creature || lastMeter.Hash != observation.Hash || !(lastMeter.Quality == observation.Quality) || lastMeter.Value != observation.Value)
			{
				PlayerMeterObservation lastMeter2 = _lastMeter;
				_lastMeter = observation;
				Enqueue(new MeterChange(lastMeter2, observation, nowMilliseconds, DateTimeOffset.Now), nowMilliseconds);
			}
		}
	}

	internal void ObserveMeters(PlayerMeterSnapshot snapshot, long nowMilliseconds)
	{
		if (_disposed)
		{
			throw new ObjectDisposedException("NativeInjuryJournal");
		}
		PlayerMeterSnapshot lastMeters = _lastMeters;
		bool flag = (object)lastMeters != null && lastMeters.Known && snapshot.Known && lastMeters.Player == snapshot.Player && lastMeters.Creature == snapshot.Creature;
		List<MeterValueChange> list = new List<MeterValueChange>();
		if (flag)
		{
			Dictionary<ulong, float> dictionary = lastMeters.Meters.ToDictionary((PlayerMeterValue m) => m.Hash, (PlayerMeterValue m) => m.Value);
			Dictionary<ulong, float> dictionary2 = snapshot.Meters.ToDictionary((PlayerMeterValue m) => m.Hash, (PlayerMeterValue m) => m.Value);
			foreach (ulong item in dictionary.Keys.Union(dictionary2.Keys).Order())
			{
				float value;
				bool flag2 = dictionary.TryGetValue(item, out value);
				float value2;
				bool flag3 = dictionary2.TryGetValue(item, out value2);
				if (!(flag2 && flag3) || value != value2)
				{
					list.Add(new MeterValueChange(item, flag2 ? new float?(value) : ((float?)null), flag3 ? new float?(value2) : ((float?)null), (!flag2) ? "added" : ((!flag3) ? "removed" : "value_changed")));
				}
			}
		}
		bool num = (object)lastMeters == null || lastMeters.Player != snapshot.Player || lastMeters.Creature != snapshot.Creature || lastMeters.Quality != snapshot.Quality;
		_lastMeters = snapshot;
		if (num || list.Count != 0)
		{
			Enqueue(new MeterSnapshotChange(lastMeters?.Player, lastMeters?.Creature, lastMeters?.Quality, snapshot, flag ? list : new List<MeterValueChange>(), flag, nowMilliseconds, DateTimeOffset.Now), nowMilliseconds);
		}
	}

	private void CloseHealthDeclineOverlap(ulong resultCalls, long nowMilliseconds, string closeReason)
	{
		HealthDeclineOverlap healthDeclineOverlap = _healthDeclineOverlap;
		if (healthDeclineOverlap != null)
		{
			healthDeclineOverlap.ResultCallsAtClose = resultCalls;
			healthDeclineOverlap.CloseReason = closeReason;
			Enqueue(healthDeclineOverlap, nowMilliseconds);
			_healthDeclineOverlap = null;
		}
	}

	private void FlushCompleted(NativeExecutionTraceStatus status, long nowMilliseconds)
	{
		for (int num = _pending.Count - 1; num >= 0; num--)
		{
			if (nowMilliseconds > _pending[num].HitAt + 1000)
			{
				Capture capture = _pending[num];
				_pending.RemoveAt(num);
				Finish(capture, status, postComplete: true, nowMilliseconds);
			}
		}
	}

	private static bool Relevant(NativeExecutionTraceEvent item)
	{
		switch (item.Header.Kind)
		{
		case 1u:
		case 2u:
		case 6u:
		case 7u:
		case 8u:
		case 9u:
		case 10u:
		case 11u:
		case 13u:
		case 15u:
		case 16u:
			return true;
		case 3u:
		case 4u:
			return item.Data is NativeExecutionTraceBranchData nativeExecutionTraceBranchData && nativeExecutionTraceBranchData.Event == 25;
		default:
			return false;
		}
	}

	private static HitSelectionAssociation FindHitSelection(IReadOnlyList<TimedEvent> events, NativeExecutionTraceEventHeader hit)
	{
		TimedEvent[] array = (from e in events
			where e.Event.Header.Kind == 15 && e.Event.Data is NativeExecutionTraceHitSelectionReceiptData && e.Event.Header.Player == hit.Player && e.Event.Header.Source == hit.Source && e.Event.Header.Collision == hit.Collision && e.Event.Header.AttackSequence == hit.AttackSequence && e.Event.Header.Epoch == hit.Epoch && hit.Token != 0L && e.Event.Header.Token == hit.Token && e.Event.Header.Sequence != 0L && e.Event.Header.Sequence < hit.Sequence
			orderby e.Event.Header.Sequence
			select e).ToArray();
		return array.Length switch
		{
			1 => new HitSelectionAssociation((NativeExecutionTraceHitSelectionReceiptData)array[0].Event.Data, "exact_same_hit_key_epoch_and_nonzero_token_before_kind9"), 
			0 => new HitSelectionAssociation(null, "unknown_no_exact_pre_kind9_selection_receipt"), 
			_ => new HitSelectionAssociation(null, "ambiguous_multiple_exact_pre_kind9_selection_receipts"), 
		};
	}

	private static HitSourceAssociation FindHitSourceSnapshot(IReadOnlyList<TimedEvent> events, NativeExecutionTraceEventHeader hit)
	{
		TimedEvent[] array = (from e in events
			where e.Event.Header.Kind == 16 && e.Event.Data is NativeExecutionTraceHitSourceSnapshotData && e.Event.Header.Player == hit.Player && e.Event.Header.Source == hit.Source && e.Event.Header.Collision == hit.Collision && e.Event.Header.AttackSequence == hit.AttackSequence && e.Event.Header.Epoch == hit.Epoch && hit.Token != 0L && e.Event.Header.Token == hit.Token && e.Event.Header.Sequence != 0L && e.Event.Header.Sequence < hit.Sequence
			orderby e.Event.Header.Sequence
			select e).ToArray();
		return array.Length switch
		{
			1 => new HitSourceAssociation((NativeExecutionTraceHitSourceSnapshotData)array[0].Event.Data, "exact_same_hit_key_epoch_and_nonzero_token_before_kind9"), 
			0 => new HitSourceAssociation(null, "unknown_no_exact_pre_kind9_source_snapshot"), 
			_ => new HitSourceAssociation(null, "ambiguous_multiple_exact_pre_kind9_source_snapshots"), 
		};
	}

	private static void Add(Capture capture, TimedEvent item)
	{
		if (capture.Events.Count == capture.MaxEvents)
		{
			capture.Events.RemoveAt(0);
			capture.Truncated = true;
		}
		capture.Events.Add(item);
	}

	private static void AddGeometry(Capture capture, TimedGeometry item)
	{
		if (capture.EarlyGeometry.Count == 32)
		{
			capture.EarlyGeometry.RemoveAt(0);
			capture.EarlyGeometryTruncated = true;
		}
		capture.EarlyGeometry.Add(item);
	}

	private static void AddWaveTransition(Capture capture, TimedWaveTransition item)
	{
		if (capture.WaveTransitions.Count == 64)
		{
			capture.WaveTransitions.RemoveAt(0);
			capture.WaveTransitionsTruncated = true;
		}
		capture.WaveTransitions.Add(item);
	}

	private static void AddWaveAppend(Capture capture, TimedWaveAppend item)
	{
		if (capture.WaveAppends.Count == 64)
		{
			capture.WaveAppends.RemoveAt(0);
			capture.WaveAppendsTruncated = true;
		}
		capture.WaveAppends.Add(item);
	}

	private static void AddWorldMotion(Capture capture, TimedWorldMotion item)
	{
		if (capture.WorldMotions.Count == 256)
		{
			capture.WorldMotions.RemoveAt(0);
			capture.WorldMotionTruncated = true;
		}
		capture.WorldMotions.Add(item);
	}

	private void Finish(Capture capture, NativeExecutionTraceStatus status, bool postComplete, long nowMilliseconds)
	{
		capture.EndStatus = status;
		capture.RepeatedAtEnd = _repeatedTraceSequences;
		capture.PostComplete = postComplete;
		Enqueue(capture, nowMilliseconds);
	}

	private void Enqueue(object receipt, long nowMilliseconds)
	{
		AdvanceFileWindow(nowMilliseconds);
		if (_productQuota != null)
		{
			if (_writes.Writer.TryWrite(receipt))
			{
				return;
			}
		}
		else if (_detailedFilesInWindow < 16 && _writes.Writer.TryWrite(receipt))
		{
			_detailedFilesInWindow++;
			return;
		}
		_receiptsSummarized++;
		if (_overflow == null)
		{
			_overflow = new QueueOverflow();
		}
		_overflow.Add(receipt);
	}

	private void AdvanceFileWindow(long nowMilliseconds)
	{
		if (_fileWindowStart == long.MinValue || nowMilliseconds - _fileWindowStart >= 1000)
		{
			QueueOverflow overflow = _overflow;
			if (overflow != null && _writes.Writer.TryWrite(overflow))
			{
				_overflow = null;
			}
			_fileWindowStart = nowMilliseconds;
			_detailedFilesInWindow = 0;
		}
	}

	private async Task WriteAsync()
	{
		await foreach (object item in _writes.Reader.ReadAllAsync())
		{
			try
			{
				Directory.CreateDirectory(_directory);
				if (item is QueueOverflow queueOverflow)
				{
					byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(new
					{
						schema = "native-injury-evidence-v2",
						session = _sessionId,
						claim = "injury_journal_bounded_overflow",
						Receipts = queueOverflow.Receipts,
						CapturedHits = queueOverflow.CapturedHits,
						StatusContacts = queueOverflow.StatusContacts,
						HealthGaps = queueOverflow.HealthGaps,
						HealthDeclineOverlaps = queueOverflow.HealthDeclineOverlaps,
						MeterChanges = queueOverflow.MeterChanges,
						MeterSnapshots = queueOverflow.MeterSnapshots,
						DamageSum = queueOverflow.DamageSum,
						FirstHitSequence = queueOverflow.FirstHitSequence,
						LastHitSequence = queueOverflow.LastHitSequence,
						capture_truncated = true,
						source_attribution = "unknown",
						reason = "file_rate_or_queue_limit"
					});
					string path = Path.Combine(_directory, $"CottonTrainer-overflow-{_sessionId}-{queueOverflow.FirstHitSequence:D20}-{Guid.NewGuid():N}.json");
					await WriteBytesAsync(path, bytes).ConfigureAwait(continueOnCapturedContext: false);
					continue;
				}
				if (item is HealthGap healthGap)
				{
					byte[] bytes2 = JsonSerializer.SerializeToUtf8Bytes(new
					{
						schema = "native-injury-evidence-v2",
						session = _sessionId,
						claim = "observed_health_value_decline_unknown_gap",
						player = healthGap.Player,
						first_at = healthGap.FirstAt,
						last_at = healthGap.LastAt,
						first_at_local = healthGap.FirstAtLocal,
						last_at_local = healthGap.LastAtLocal,
						first_value = healthGap.FirstValue,
						last_value = healthGap.LastValue,
						decrease_samples = healthGap.Samples,
						summed_observed_decreases = healthGap.DecreaseSum,
						result_calls_at_decline = healthGap.ResultCallsAtStart,
						result_calls_at_close = healthGap.ResultCallsEnd,
						source_attribution = "unknown",
						direct_health_attribution = false
					});
					string path2 = Path.Combine(_directory, $"CottonTrainer-unknown-gap-{_sessionId}-{healthGap.FirstAt:D20}.json");
					await WriteBytesAsync(path2, bytes2).ConfigureAwait(continueOnCapturedContext: false);
					continue;
				}
				if (item is HealthDeclineOverlap healthDeclineOverlap)
				{
					byte[] array = JsonSerializer.SerializeToUtf8Bytes(new
					{
						schema = "native-injury-evidence-v2",
						session = _sessionId,
						claim = "observed_health_value_decline_result_overlap_unknown_source",
						player = healthDeclineOverlap.Player,
						first_at = healthDeclineOverlap.FirstAt,
						last_at = healthDeclineOverlap.LastAt,
						first_at_local = healthDeclineOverlap.FirstAtLocal,
						last_at_local = healthDeclineOverlap.LastAtLocal,
						first_value = healthDeclineOverlap.FirstValue,
						last_value = healthDeclineOverlap.LastValue,
						decrease_samples = healthDeclineOverlap.Samples,
						summed_observed_decreases = healthDeclineOverlap.DecreaseSum,
						result_calls_at_start = healthDeclineOverlap.ResultCallsAtStart,
						result_calls_at_end = healthDeclineOverlap.ResultCallsAtEnd,
						result_calls_at_close = healthDeclineOverlap.ResultCallsAtClose,
						result_overlap_samples = healthDeclineOverlap.OverlapSamples,
						close_reason = healthDeclineOverlap.CloseReason,
						source_attribution = "unknown",
						direct_health_attribution = false
					});
					if (array.Length > 5242880)
					{
						throw new InvalidDataException("Health decline overlap receipt exceeds its 5 MiB limit");
					}
					string path3 = Path.Combine(_directory, $"CottonTrainer-health-decline-overlap-{_sessionId}-{healthDeclineOverlap.FirstAt:D20}.json");
					await WriteBytesAsync(path3, array).ConfigureAwait(continueOnCapturedContext: false);
					continue;
				}
				if (item is MeterChange meterChange)
				{
					byte[] bytes3 = JsonSerializer.SerializeToUtf8Bytes(new
					{
						schema = "native-player-meter-observation-v1",
						session = _sessionId,
						claim = "observed_meter_change_unattributed",
						observed_at = meterChange.At,
						observed_at_local = meterChange.AtLocal,
						prior = meterChange.Prior,
						current = meterChange.Current,
						status_application = "unknown",
						direct_health_attribution = false
					});
					string path4 = Path.Combine(_directory, $"CottonTrainer-meter-change-{_sessionId}-{meterChange.At:D20}-{Guid.NewGuid():N}.json");
					await WriteBytesAsync(path4, bytes3).ConfigureAwait(continueOnCapturedContext: false);
					continue;
				}
				if (item is MeterSnapshotChange meterSnapshotChange)
				{
					byte[] array2 = JsonSerializer.SerializeToUtf8Bytes(new
					{
						schema = "native-player-meters-observation-v1",
						session = _sessionId,
						claim = "observed_meter_snapshot_change_unattributed",
						semantic = "neutral_meter_values_harm_unknown",
						observed_at = meterSnapshotChange.At,
						observed_at_local = meterSnapshotChange.AtLocal,
						prior_player = meterSnapshotChange.PriorPlayer,
						prior_creature = meterSnapshotChange.PriorCreature,
						prior_quality = meterSnapshotChange.PriorQuality,
						player = meterSnapshotChange.Current.Player,
						creature = meterSnapshotChange.Current.Creature,
						quality = meterSnapshotChange.Current.Quality,
						visited = meterSnapshotChange.Current.Visited,
						comparison = (meterSnapshotChange.Continuous ? "same_player_consecutive_known_samples" : "baseline_no_continuous_delta"),
						changes = meterSnapshotChange.Changes,
						current_meters = (meterSnapshotChange.Continuous ? null : meterSnapshotChange.Current.Meters),
						source_attribution = "unknown",
						status_application = "unknown",
						direct_health_attribution = false
					});
					if (array2.Length > 5242880)
					{
						throw new InvalidDataException("Meter snapshot receipt exceeds its 5 MiB limit");
					}
					string path5 = Path.Combine(_directory, $"CottonTrainer-meter-snapshot-change-{_sessionId}-{meterSnapshotChange.At:D20}-{Guid.NewGuid():N}.json");
					await WriteBytesAsync(path5, array2).ConfigureAwait(continueOnCapturedContext: false);
					continue;
				}
				Capture capture = (Capture)item;
				byte[] array3;
				while (true)
				{
					array3 = JsonSerializer.SerializeToUtf8Bytes(new
					{
						schema = (capture.StatusOnly ? "native-status-contact-v1" : "native-injury-evidence-v2"),
						session = _sessionId,
						trace_generation = capture.TraceGeneration,
						claim = (capture.StatusOnly ? "payload_observed_not_application_proof" : "captured_positive_hit_result_burst"),
						hit_sequence = capture.HitSequence,
						hit_last_sequence = capture.LastHitSequence,
						hit_count = capture.HitCount,
						positive_damage_sum = capture.DamageSum,
						status_application = (capture.StatusOnly ? "unknown_not_observed" : null),
						captured_at = capture.CapturedAt,
						source = capture.Key,
						identity_complete = capture.IdentityComplete,
						source_attribution = (capture.IdentityComplete ? "exact_trace_key" : "unknown_incomplete_trace_key"),
						aggregation = (capture.IdentityComplete ? "exact_source_burst" : "raw_key_bucket_without_source_claim"),
						hit = capture.Hit,
						hits = capture.Hits,
						combat_context = BuildCombatContext(capture),
						quality = new
						{
							captured = capture.EndStatus.Captured,
							read_through = capture.EndStatus.ReadThrough,
							lost = capture.EndStatus.Lost,
							dropped = capture.EndStatus.Dropped,
							read_errors = capture.EndStatus.ReadErrors,
							lost_at_hit = capture.HitStatus.Lost,
							dropped_at_hit = capture.HitStatus.Dropped,
							read_errors_at_hit = capture.HitStatus.ReadErrors,
							repeated_trace_sequences_at_hit = capture.RepeatedAtHit,
							repeated_trace_sequences_at_close = capture.RepeatedAtEnd,
							evicted_sources = capture.EvictedSources,
							receipts_summarized_before_hit = capture.ReceiptsSummarizedAtHit,
							capture_truncated = capture.Truncated,
							early_geometry_truncated = capture.EarlyGeometryTruncated,
							wave_transition_truncated = capture.WaveTransitionsTruncated,
							wave_append_truncated = capture.WaveAppendsTruncated,
							world_motion_truncated = capture.WorldMotionTruncated,
							hit_details_truncated = capture.HitDetailsTruncated,
							post_window_complete = capture.PostComplete,
							direct_health_attribution = false
						},
						events = capture.Events.Select((TimedEvent e) => e.Event).ToArray(),
						early_geometry_claim = "current_spheres_only_future_contact_unproven",
						early_geometry = capture.EarlyGeometry.ToArray(),
						wave_transition_claim = "candidate_by_player_source_only_hit_instance_unattributed",
						wave_transitions = capture.WaveTransitions.ToArray(),
						wave_append_claim = "candidate_by_time_only_hit_request_unattributed",
						wave_appends = capture.WaveAppends.ToArray(),
						world_motion_claim = "current_player_points_by_time_only_future_escape_unproven",
						world_motions = capture.WorldMotions.ToArray()
					});
					if (array3.Length <= 5242880)
					{
						break;
					}
					capture.Truncated = true;
					if (capture.Events.Count > 1)
					{
						capture.Events.RemoveAt(0);
						continue;
					}
					if (capture.EarlyGeometry.Count > 1)
					{
						capture.EarlyGeometry.RemoveAt(0);
						capture.EarlyGeometryTruncated = true;
						continue;
					}
					if (capture.WaveTransitions.Count > 1)
					{
						capture.WaveTransitions.RemoveAt(0);
						capture.WaveTransitionsTruncated = true;
						continue;
					}
					if (capture.WaveAppends.Count > 1)
					{
						capture.WaveAppends.RemoveAt(0);
						capture.WaveAppendsTruncated = true;
						continue;
					}
					if (capture.WorldMotions.Count > 1)
					{
						capture.WorldMotions.RemoveAt(0);
						capture.WorldMotionTruncated = true;
						continue;
					}
					if (capture.Hits.Count > 1)
					{
						capture.Hits.RemoveAt(0);
						capture.HitDetailsTruncated = true;
						continue;
					}
					throw new InvalidDataException("Injury receipt exceeds its 5 MiB limit");
				}
				string path6 = Path.Combine(_directory, $"CottonTrainer-{(capture.StatusOnly ? "status-contact" : "injury")}-{_sessionId}-g{capture.TraceGeneration}-{capture.HitSequence:D20}.json");
				await WriteBytesAsync(path6, array3).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is InvalidDataException) ? 1 : 0) != 0)
			{
				LastError = ex.Message;
			}
		}
	}

	private async Task WriteBytesAsync(string path, byte[] bytes)
	{
		if (_productQuota != null && !_productQuota.TryReserveReplace(path, bytes.Length))
		{
			throw new IOException("Product research log quota is full");
		}
		await File.WriteAllBytesAsync(path, bytes).ConfigureAwait(continueOnCapturedContext: false);
	}

	public void Dispose()
	{
		if (_disposed)
		{
			return;
		}
		_disposed = true;
		foreach (Capture item in _pending)
		{
			Finish(item, item.EndStatus, postComplete: false, Environment.TickCount64);
		}
		_pending.Clear();
		HealthGap healthGap = _healthGap;
		if (healthGap != null)
		{
			Enqueue(healthGap, Environment.TickCount64);
		}
		_healthGap = null;
		CloseHealthDeclineOverlap(_healthDeclineOverlap?.ResultCallsAtEnd ?? 0, Environment.TickCount64, "journal_disposed");
		_arrowPhaseHistory.Clear();
		QueueOverflow overflow = _overflow;
		if (overflow != null)
		{
			_writes.Writer.WriteAsync(overflow).AsTask().GetAwaiter()
				.GetResult();
		}
		_overflow = null;
		_writes.Writer.Complete();
		_writer.GetAwaiter().GetResult();
	}

	private static object BuildCombatContext(Capture capture)
	{
		SourceKey key = capture.Key;
		NativeEvadeExecutionEvent[] matchingExecution = capture.MatchingExecution;
		NativeEvadeEvent[] directionCandidates = capture.DirectionCandidates;
		var heading_transitions = (from e in capture.Events.Where((TimedEvent e) => e.Event.Header.Player == key.Player && e.Event.Header.Source == key.Source && e.Event.Header.Collision == key.Collision && e.Event.Header.AttackSequence == key.AttackSequence && e.Event.Data is NativeExecutionTraceMotionData).TakeLast(32)
			select new
			{
				sequence = e.Event.Header.Sequence,
				epoch = e.Event.Header.Epoch,
				exact_trace_identity = true,
				relative_to_hit = ((capture.HitSequence == 0L || e.Event.Header.Sequence == capture.HitSequence) ? "unknown" : ((e.Event.Header.Sequence < capture.HitSequence) ? "before_hit_native_sequence" : "after_hit_native_sequence")),
				data = (NativeExecutionTraceMotionData)e.Event.Data
			}).ToArray();
		TimedEvent[] source = (from e in capture.Events
			where e.Event.Header.Player == key.Player && e.Event.Header.Source == key.Source && e.Event.Header.Collision == key.Collision && e.Event.Header.AttackSequence == key.AttackSequence && e.Event.Header.Epoch <= capture.HitEpoch && (capture.HitSequence == 0L || e.Event.Header.Sequence < capture.HitSequence)
			orderby e.Event.Header.Sequence
			select e).ToArray();
		var array = (from e in source.Where((TimedEvent e) => e.Event.Header.Kind == 1 && e.Event.Data is NativeExecutionTraceScopeData).TakeLast(2)
			select new
			{
				sequence = e.Event.Header.Sequence,
				epoch = e.Event.Header.Epoch,
				state_hash = e.Event.Header.StateHash,
				scope = (NativeExecutionTraceScopeData)e.Event.Data
			}).ToArray();
		var last_observed_pre_hit_clock = (from e in source.Where((TimedEvent e) => e.Event.Header.Kind == 6 && e.Event.Data is NativeExecutionTraceClockData).TakeLast(2)
			select new
			{
				sequence = e.Event.Header.Sequence,
				epoch = e.Event.Header.Epoch,
				state_hash = e.Event.Header.StateHash,
				clock = (NativeExecutionTraceClockData)e.Event.Data
			}).ToArray();
		var hits = capture.Hits.Select(delegate(HitReceipt hit)
		{
			var array2 = (from e in (from e in capture.Events
					where e.Event.Header.Kind == 13 && e.Event.Data is NativeExecutionTraceContactStateData && e.Event.Header.Player == hit.Source.Player && e.Event.Header.Source == hit.Source.Source && e.Event.Header.Collision == hit.Source.Collision && e.Event.Header.AttackSequence == hit.Source.AttackSequence && hit.Token != 0L && e.Event.Header.Token == hit.Token && e.Event.Header.Epoch == hit.Epoch && e.Event.Header.Sequence < hit.Sequence
					orderby e.Event.Header.Sequence
					select e).TakeLast(4)
				select new
				{
					sequence = e.Event.Header.Sequence,
					epoch = e.Event.Header.Epoch,
					scope_token = e.Event.Header.Token,
					exact_hit_key = true,
					data = (NativeExecutionTraceContactStateData)e.Event.Data
				}).ToArray();
			ulong sequence = hit.Sequence;
			ulong epoch = hit.Epoch;
			ulong? hit_token = ((hit.Token == 0L) ? ((ulong?)null) : new ulong?(hit.Token));
			var observations = array2;
			return new
			{
				hit_sequence = sequence,
				hit_epoch = epoch,
				hit_token = hit_token,
				observations = observations,
				association = array2.Length switch
				{
					0 => "unknown_no_exact_pre_original_contact_state_for_hit_token", 
					1 => "exact_same_trace_key_epoch_and_nonzero_hit_token_before_kind9", 
					_ => "multiple_exact_key_contact_states_same_hit_token", 
				}
			};
		}).ToArray();
		NativeProtectionDecision[] protectionDecisions = capture.ProtectionDecisions;
		NativeProtectionStartStatus protectionStartAtHit = capture.ProtectionStartAtHit;
		var source_identity = new
		{
			player = key.Player,
			source = key.Source,
			collision = key.Collision,
			attack_sequence = key.AttackSequence,
			quality = (capture.IdentityComplete ? "exact_trace_key" : "unknown_incomplete_trace_key")
		};
		var initial_hit_outcome = new
		{
			capture.Hit.Damage,
			capture.Hit.EvadeResult,
			capture.Hit.InitialBlocked,
			capture.Hit.FinalBlocked,
			capture.Hit.HitFlags,
			capture.Hit.TargetPartFlags,
			capture.Hit.ModifierSnapshot,
			capture.Hit.PrimaryModifierPointer,
			capture.Hit.PrimaryModifierSlotIndex,
			capture.Hit.PrimaryModifierSlotMatchCount,
			capture.Hit.PrimaryModifierSlotStatus
		};
		var player_action = new
		{
			hit_result_state_hash = capture.HitStateHash,
			hit_result_state_hash_association = "exact_hit_result_trace_header",
			state_hash_before_hit = array.LastOrDefault()?.state_hash,
			state_observations = array,
			action_progress = "unknown_at_contact",
			last_observed_pre_hit_clock = last_observed_pre_hit_clock,
			evade_execution_status_snapshot = matchingExecution,
			evade_execution_identity = ((matchingExecution.Length == 0) ? "unknown_no_exact_attack_identity_match" : "exact_attack_identity"),
			evade_execution_relative_to_hit = "unknown_status_poll_snapshot_order_not_captured",
			state_association = ((array.Length == 0) ? "unknown_no_exact_pre_hit_state_event" : "exact_trace_identity")
		};
		var native_contact_state_by_hit = new
		{
			hits = hits,
			association = "each_hit_detail_uses_its_own_nonzero_token_epoch_and_pre_kind9_order",
			move_clock_semantics = "raw_move_clock_fields_not_normalized_time"
		};
		var modifier = new
		{
			hit_snapshot = capture.Hit.ModifierSnapshot,
			primary_modifier_pointer = capture.Hit.PrimaryModifierPointer,
			selected_slot_identity = capture.Hit.PrimaryModifierSlotStatus,
			selected_registered_slot_index = capture.Hit.PrimaryModifierSlotIndex,
			selected_slot_match_count = capture.Hit.PrimaryModifierSlotMatchCount,
			selected_slot_lifecycle = ((capture.Hit.PrimaryModifierSlotMatchCount == 1 && capture.Hit.PrimaryModifierSlotIndex.HasValue) ? "selected_at_hit_but_start_cleanup_unknown" : "start_cleanup_unknown"),
			lifecycle_snapshot = (((object)protectionStartAtHit == null) ? null : new
			{
				Bound = protectionStartAtHit.Bound,
				Calls = protectionStartAtHit.Calls,
				Attempts = protectionStartAtHit.Attempts,
				Started = protectionStartAtHit.Started,
				Pending = protectionStartAtHit.Pending,
				Rejected = protectionStartAtHit.Rejected,
				PlayerState = protectionStartAtHit.PlayerState,
				Epoch = protectionStartAtHit.Epoch,
				Reason = protectionStartAtHit.Reason,
				Active = protectionStartAtHit.Active,
				association = "status_snapshot_only_no_source_or_attack_identity",
				relative_to_hit = "unknown_status_poll_snapshot_order_not_captured"
			}),
			source_object_decisions = protectionDecisions,
			source_object_decision_association = ((protectionDecisions.Length == 0) ? "unknown_no_epoch_source_object_match" : "epoch_and_source_game_object_candidate_no_collision_or_attack_sequence"),
			source_object_decisions_relative_to_hit = "unknown_status_poll_snapshot_order_not_captured"
		};
		ArrowPhaseStatusPoll? arrowPhaseStatusPollAtHit = capture.ArrowPhaseStatusPollAtHit;
		ArrowPhaseHistoryAtHit? arrowPhaseHistoryAtHit = capture.ArrowPhaseHistoryAtHit;
		string arrow_phase_status_poll_association = (((object)capture.ArrowPhaseStatusPollAtHit == null) ? "unavailable_no_status_snapshot" : ((capture.ArrowPhaseStatusPollAtHit.DistinctArrowIdentityCount == 1 && capture.ArrowPhaseStatusPollAtHit.AllMatchingGenerationsKnown) ? "one_arrow_handle_generation_match_source_collision_only_status_poll_not_exact_hit_timing" : ((capture.ArrowPhaseStatusPollAtHit.DistinctArrowIdentityCount == 1) ? "one_arrow_handle_match_generation_unknown_status_poll_only" : ((capture.ArrowPhaseStatusPollAtHit.DistinctArrowIdentityCount == 0) ? "no_source_collision_match_status_snapshot_only" : "multiple_arrow_handle_or_generation_matches_status_poll_ambiguous"))));
		object native_direction_association;
		if (directionCandidates.Length != 0)
		{
			native_direction_association = "target_epoch_modifier_hitflags_match_source_collision_attackseq_unavailable_relative_to_hit_unknown";
		}
		else
		{
			ulong? primaryModifierPointer = capture.Hit.PrimaryModifierPointer;
			native_direction_association = ((primaryModifierPointer.HasValue && primaryModifierPointer.GetValueOrDefault() != 0) ? "unknown_no_target_epoch_modifier_hitflags_match" : "unknown_primary_modifier_cannot_filter_direction_candidates");
		}
		return new
		{
			source_identity = source_identity,
			initial_hit_outcome = initial_hit_outcome,
			player_action = player_action,
			native_contact_state_by_hit = native_contact_state_by_hit,
			modifier = modifier,
			arrow_phase_status_poll = arrowPhaseStatusPollAtHit,
			arrow_phase_status_history = arrowPhaseHistoryAtHit,
			arrow_phase_status_poll_association = arrow_phase_status_poll_association,
			native_direction_candidates = directionCandidates,
			native_direction_association = (string)native_direction_association,
			native_direction_relative_to_hit = "unknown_within_epoch_event_order_not_captured",
			heading_transitions = heading_transitions,
			heading_transition_association = "exact_trace_identity"
		};
	}

	private void ObserveArrowPhaseStatus(NativeArrowPhaseStatus? phase, long nowMilliseconds)
	{
		PruneArrowPhaseHistory(nowMilliseconds);
		if ((object)phase == null || phase.Calls == 0L)
		{
			return;
		}
		if (phase.Calls <= _lastArrowPhaseCalls)
		{
			if (phase.Calls < _lastArrowPhaseCalls)
			{
				_arrowPhaseHistory.Clear();
				_lastArrowPhaseCalls = phase.Calls;
			}
			return;
		}
		_lastArrowPhaseCalls = phase.Calls;
		if (phase.Stage != 2)
		{
			return;
		}
		NativeArrowPhaseSampleStatus[] source = (from e in phase.Entries
			select e.CurrentPreOriginalManagerScan into s
			where s.Arrow != 0L && s.Handle != 0L && s.Present != 0
			select s).ToArray();
		foreach (NativeArrowPhaseEntryStatus entry in phase.Entries)
		{
			NativeArrowPhaseSampleStatus sample = entry.CurrentPreOriginalManagerScan;
			if (sample.Arrow != 0L && sample.Handle != 0L && sample.Source != 0L && sample.Collision != 0L && sample.Present != 0)
			{
				int num = source.Count((NativeArrowPhaseSampleStatus s) => s.Handle == sample.Handle);
				string filterRejectAssociation = ((phase.FilterRejectedAfter <= phase.FilterRejectedBefore || phase.RejectedHandle == 0L) ? "no_new_filter_reject_or_no_handle" : ((num == 1 && sample.Handle == phase.RejectedHandle) ? "unique_current_scan_handle_match_generation_from_scan_not_filter_payload" : "scan_global_filter_reject_handle_not_unique_or_not_this_arrow"));
				ArrowPhaseStatusPollSample sample2 = new ArrowPhaseStatusPollSample("current_pre_original_manager_scan", sample, filterRejectAssociation);
				_arrowPhaseHistory.AddLast(new TimedArrowPhaseSnapshot(nowMilliseconds, sample2));
				while (_arrowPhaseHistory.Count > 256)
				{
					_arrowPhaseHistory.RemoveFirst();
					_arrowPhaseHistoryCapacityEvicted++;
				}
			}
		}
	}

	private void PruneArrowPhaseHistory(long nowMilliseconds)
	{
		long num = nowMilliseconds - 2000;
		while (true)
		{
			LinkedListNode<TimedArrowPhaseSnapshot> first = _arrowPhaseHistory.First;
			if (first != null && first.Value.PolledAtMilliseconds < num)
			{
				_arrowPhaseHistory.RemoveFirst();
				_arrowPhaseHistoryExpired++;
				continue;
			}
			break;
		}
	}

	private ArrowPhaseHistoryAtHit? SnapshotArrowPhaseHistory(SourceKey key, long nowMilliseconds)
	{
		PruneArrowPhaseHistory(nowMilliseconds);
		if (key.Source == 0L || key.Collision == 0L)
		{
			return null;
		}
		TimedArrowPhaseSnapshot[] array = _arrowPhaseHistory.Where((TimedArrowPhaseSnapshot item) => item.Sample.Identity.Source == key.Source && item.Sample.Identity.Collision == key.Collision).ToArray();
		if (array.Length == 0)
		{
			return null;
		}
		ArrowPhaseHistoryEntryAtHit[] array2 = (from item in array.TakeLast(32)
			select new ArrowPhaseHistoryEntryAtHit(item.PolledAtMilliseconds, item.PolledAtMilliseconds - nowMilliseconds, item.Sample)).ToArray();
		int num = array.Select((TimedArrowPhaseSnapshot item) => IdentityKey(item.Sample.Identity)).Distinct().Count();
		bool flag = array.All((TimedArrowPhaseSnapshot item) => item.Sample.Identity.Generation != 0);
		string filterRejectAssociation = ((num == 1 && flag && array.Any((TimedArrowPhaseSnapshot s) => s.Sample.FilterRejectAssociation == "unique_current_scan_handle_match_generation_from_scan_not_filter_payload")) ? "unique_arrow_identity_scan_filter_reject_matches_handle_generation_from_same_scan" : ((num == 0) ? "no_arrow_identity_for_scan_global_filter_reject" : ((num == 1 && !flag) ? "generation_unknown_scan_global_filter_reject_not_attributed" : "scan_global_filter_reject_not_attributed_to_one_injury_arrow_identity")));
		return new ArrowPhaseHistoryAtHit(2000, array.Length, _arrowPhaseHistoryExpired, _arrowPhaseHistoryCapacityEvicted, _arrowPhaseHistoryCapacityEvicted != 0, num, flag, array.Length > array2.Length || _arrowPhaseHistoryCapacityEvicted != 0, filterRejectAssociation, array2);
	}

	private static ArrowPhaseStatusPoll? SnapshotArrowPhasePoll(NativeArrowPhaseStatus? phase, SourceKey key, long polledAtMilliseconds)
	{
		if ((object)phase == null)
		{
			return null;
		}
		List<ArrowPhaseStatusPollSample> list = new List<ArrowPhaseStatusPollSample>();
		if (key.Source != 0L && key.Collision != 0L)
		{
			foreach (NativeArrowPhaseEntryStatus entry in phase.Entries)
			{
				if (SameSourceCollision(entry.PreviousPublishedCache, key))
				{
					list.Add(new ArrowPhaseStatusPollSample("previous_published_cache", entry.PreviousPublishedCache, "filter_association_unavailable_for_old_cache"));
				}
				if (SameSourceCollision(entry.CurrentPreOriginalManagerScan, key))
				{
					list.Add(new ArrowPhaseStatusPollSample("current_pre_original_manager_scan", entry.CurrentPreOriginalManagerScan, FilterRejectAssociation(phase, entry.CurrentPreOriginalManagerScan)));
				}
			}
		}
		int num = list.Select((ArrowPhaseStatusPollSample s) => IdentityKey(s.Identity)).Distinct().Count();
		bool flag = list.All((ArrowPhaseStatusPollSample s) => s.Identity.Generation != 0);
		int num2 = (from e in phase.Entries
			select e.CurrentPreOriginalManagerScan into s
			where s.Arrow != 0L && s.Handle != 0L && s.Present != 0
			select s).ToArray().Count((NativeArrowPhaseSampleStatus s) => s.Handle == phase.RejectedHandle);
		string filterRejectAssociation = ((phase.FilterRejectedAfter <= phase.FilterRejectedBefore || phase.RejectedHandle == 0L) ? "no_new_filter_reject_or_no_handle" : ((num == 1 && flag && num2 == 1 && list.Any((ArrowPhaseStatusPollSample s) => s.Phase == "current_pre_original_manager_scan" && s.Identity.Handle == phase.RejectedHandle && s.Identity.Present != 0)) ? "unique_current_scan_handle_match_generation_from_scan_not_filter_payload" : "scan_global_filter_reject_unknown_for_this_source_collision"));
		return new ArrowPhaseStatusPoll(polledAtMilliseconds, phase.Epoch, phase.Stage, phase.SkipReason, phase.RangedScansBefore, phase.RangedScansAfter, phase.FilterCallsBefore, phase.FilterCallsAfter, phase.FilterRejectedBefore, phase.FilterRejectedAfter, phase.RejectedHandle, phase.RejectedBody, phase.RejectedPart, phase.RejectedFraction, filterRejectAssociation, phase.LateMatchCount, phase.LateSource, phase.LateCollision, phase.LateQueries, phase.LateCommits, phase.LateRejected, phase.LateSelection, list.Count, num, flag, list.Count > 8, list.Take(8).ToArray());
	}

	private static bool SameSourceCollision(NativeArrowPhaseSampleStatus sample, SourceKey key)
	{
		if (sample.Arrow != 0L && sample.Handle != 0L && sample.Source == key.Source)
		{
			return sample.Collision == key.Collision;
		}
		return false;
	}

	private static (ulong Arrow, ulong Handle, ulong Source, ulong Collision, uint Generation) IdentityKey(NativeArrowPhaseSampleStatus sample)
	{
		return (Arrow: sample.Arrow, Handle: sample.Handle, Source: sample.Source, Collision: sample.Collision, Generation: sample.Generation);
	}

	private static string FilterRejectAssociation(NativeArrowPhaseStatus phase, NativeArrowPhaseSampleStatus sample)
	{
		int num = (from e in phase.Entries
			select e.CurrentPreOriginalManagerScan into s
			where s.Arrow != 0L && s.Handle != 0L && s.Present != 0
			select s).ToArray().Count((NativeArrowPhaseSampleStatus s) => s.Handle == phase.RejectedHandle);
		if (phase.FilterRejectedAfter > phase.FilterRejectedBefore && phase.RejectedHandle != 0L)
		{
			if (num != 1 || sample.Generation == 0 || sample.Handle != phase.RejectedHandle)
			{
				return "scan_global_filter_reject_handle_not_unique_or_not_this_arrow";
			}
			return "unique_current_scan_handle_match_generation_from_scan_not_filter_payload";
		}
		return "no_new_filter_reject_or_no_handle";
	}
}
