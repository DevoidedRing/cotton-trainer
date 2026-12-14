using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense.Logging;

internal sealed class NativeProductCombatContext
{
	private readonly record struct SourceKey(ulong Player, ulong Source, ulong Collision, uint AttackSequence)
	{
		internal bool IsComplete
		{
			get
			{
				if (Player != 0L && Source != 0L && Collision != 0L)
				{
					return AttackSequence != 0;
				}
				return false;
			}
		}

		[CompilerGenerated]
		private bool PrintMembers(StringBuilder builder)
		{
			builder.Append("Player = ");
			builder.Append(Player.ToString());
			builder.Append(", Source = ");
			builder.Append(Source.ToString());
			builder.Append(", Collision = ");
			builder.Append(Collision.ToString());
			builder.Append(", AttackSequence = ");
			builder.Append(AttackSequence.ToString());
			return true;
		}
	}

	private sealed class SourceHistory
	{
		internal readonly List<TimedEvent> Events = new List<TimedEvent>();

		internal long LastSeen;

		internal long EstimatedBytes;

		internal bool Truncated;
	}

	private readonly record struct TimedEvent(long At, NativeExecutionTraceEvent Event, int EstimatedBytes);

	internal const int PreWindowMilliseconds = 2000;

	internal const int MaximumSources = 32;

	internal const int MaximumEventsPerSource = 64;

	internal const long MaximumEstimatedCacheBytes = 2097152L;

	private readonly Dictionary<SourceKey, SourceHistory> _sources = new Dictionary<SourceKey, SourceHistory>();

	private ulong _lastCaptured;

	private ulong _lastProcessedSequence;

	private ulong _traceGeneration;

	private ulong _sourceEvictions;

	private long _estimatedCacheBytes;

	internal IReadOnlyDictionary<ulong, NativeProductCombatContextReceipt> Observe(NativeExecutionTraceStatus status, long monotonicNow, NativeDefenseStatus? native = null)
	{
		ArgumentNullException.ThrowIfNull(status, "status");
		bool flag = status.Events.Count != 0 && status.Captured < _lastCaptured && status.Events[0].Header.Sequence <= status.Captured;
		if (flag)
		{
			_traceGeneration++;
			_sources.Clear();
			_estimatedCacheBytes = 0L;
			_lastProcessedSequence = 0uL;
		}
		_lastCaptured = (flag ? status.Captured : Math.Max(_lastCaptured, status.Captured));
		Expire(monotonicNow);
		Dictionary<ulong, NativeProductCombatContextReceipt> dictionary = new Dictionary<ulong, NativeProductCombatContextReceipt>();
		foreach (NativeExecutionTraceEvent item in status.Events.OrderBy((NativeExecutionTraceEvent item) => item.Header.Sequence))
		{
			NativeExecutionTraceEventHeader header = item.Header;
			if (header.Sequence != 0L && header.Sequence <= _lastProcessedSequence)
			{
				continue;
			}
			if (header.Sequence != 0L)
			{
				_lastProcessedSequence = header.Sequence;
			}
			SourceKey key = new SourceKey(header.Player, header.Source, header.Collision, header.AttackSequence);
			bool isComplete = key.IsComplete;
			if (header.Kind == 9 && item.Data is NativeExecutionTraceHitResultData { Damage: >0f })
			{
				SourceHistory value;
				SourceHistory sourceHistory = ((isComplete && _sources.TryGetValue(key, out value)) ? value : null);
				NativeExecutionTraceEvent[] array = ((sourceHistory == null) ? Array.Empty<NativeExecutionTraceEvent>() : (from entry in sourceHistory.Events
					where entry.At >= monotonicNow - 2000 && entry.Event.Header.Sequence < header.Sequence && SameKey(entry.Event.Header, key)
					orderby entry.Event.Header.Sequence
					select entry.Event).ToArray());
				NativeProductDecisionPoll decisionPoll = null;
				if (isComplete && (object)native != null)
				{
					if (native.BoundCreature == header.Player)
					{
						NativeProductThreatDecision[] array2 = (from threat in native.Dodge?.Threats
							where threat.Source == header.Source && threat.Collision == header.Collision && threat.Sequence == header.AttackSequence
							select new NativeProductThreatDecision(threat.Source, threat.Collision, threat.Sequence, threat.Epoch, threat.BlockPhase, threat.Qualification, threat.Consumed, threat.MoveHash, threat.SourceGameObject, threat.TargetHandle, threat.SourceKind, threat.Decision, threat.EvadeAttempt)).Take(8).ToArray() ?? Array.Empty<NativeProductThreatDecision>();
						if (array2.Length != 0)
						{
							decisionPoll = new NativeProductDecisionPoll("poll_after_hit", native.Epoch, native.FeatureMask, array2);
						}
					}
				}
				NativeProductCombatContextReceipt value2 = new NativeProductCombatContextReceipt("native-product-combat-context-v1", _traceGeneration, Array.AsReadOnly(array), decisionPoll, new NativeProductCombatContextQuality(status.Captured, status.ReadThrough, status.Dropped, status.Lost, status.ReadErrors, array.Length, 2000, isComplete, sourceHistory?.Truncated ?? false, isComplete && sourceHistory == null && _sourceEvictions != 0, !isComplete || sourceHistory == null || sourceHistory.Events.Count == 0 || status.Dropped != 0L || status.Lost != 0L || status.ReadErrors != 0L || (sourceHistory != null && sourceHistory.Truncated) || (isComplete && sourceHistory == null && _sourceEvictions != 0), _sourceEvictions, _estimatedCacheBytes, "native_sequence_before_hit"));
				dictionary.TryAdd(header.Sequence, value2);
			}
			else
			{
				bool flag2 = !isComplete;
				if (!flag2)
				{
					uint kind = header.Kind;
					bool flag3 = ((kind < 1 || kind > 12) ? true : false);
					flag2 = flag3;
				}
				if (!flag2 && header.Kind != 9)
				{
					Add(key, item, monotonicNow);
				}
			}
		}
		return dictionary;
	}

	private void Add(SourceKey key, NativeExecutionTraceEvent item, long now)
	{
		if (!_sources.TryGetValue(key, out SourceHistory value))
		{
			if (_sources.Count == 32)
			{
				KeyValuePair<SourceKey, SourceHistory> keyValuePair = _sources.MinBy<KeyValuePair<SourceKey, SourceHistory>, long>((KeyValuePair<SourceKey, SourceHistory> pair) => pair.Value.LastSeen);
				_estimatedCacheBytes -= keyValuePair.Value.EstimatedBytes;
				_sources.Remove(keyValuePair.Key);
				_sourceEvictions++;
			}
			_sources.Add(key, value = new SourceHistory());
		}
		if (value.Events.Any((TimedEvent entry) => entry.Event.Header.Sequence == item.Header.Sequence))
		{
			value.LastSeen = now;
			return;
		}
		TimedEvent item2 = new TimedEvent(now, item, EstimateEventBytes(item.Header.Kind));
		value.Events.Add(item2);
		value.LastSeen = now;
		value.EstimatedBytes += item2.EstimatedBytes;
		_estimatedCacheBytes += item2.EstimatedBytes;
		if (value.Events.Count > 64)
		{
			RemoveOldest(value);
			value.Truncated = true;
		}
		while (_estimatedCacheBytes > 2097152)
		{
			KeyValuePair<SourceKey, SourceHistory>[] array = _sources.Where<KeyValuePair<SourceKey, SourceHistory>>((KeyValuePair<SourceKey, SourceHistory> pair) => pair.Value.Events.Count != 0).ToArray();
			if (array.Length != 0)
			{
				KeyValuePair<SourceKey, SourceHistory> keyValuePair2 = array.MinBy((KeyValuePair<SourceKey, SourceHistory> pair) => pair.Value.Events[0].At);
				RemoveOldest(keyValuePair2.Value);
				keyValuePair2.Value.Truncated = true;
				continue;
			}
			break;
		}
	}

	private void Expire(long now)
	{
		KeyValuePair<SourceKey, SourceHistory>[] array = _sources.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			KeyValuePair<SourceKey, SourceHistory> keyValuePair = array[i];
			SourceHistory value = keyValuePair.Value;
			while (value.Events.Count != 0 && value.Events[0].At < now - 2000)
			{
				RemoveOldest(value);
			}
			if (value.Events.Count == 0 && now - value.LastSeen > 2000)
			{
				_sources.Remove(keyValuePair.Key);
			}
		}
	}

	private void RemoveOldest(SourceHistory history)
	{
		TimedEvent timedEvent = history.Events[0];
		history.Events.RemoveAt(0);
		history.EstimatedBytes -= timedEvent.EstimatedBytes;
		_estimatedCacheBytes -= timedEvent.EstimatedBytes;
	}

	private static bool SameKey(NativeExecutionTraceEventHeader header, SourceKey key)
	{
		if (header.Player == key.Player && header.Source == key.Source && header.Collision == key.Collision)
		{
			return header.AttackSequence == key.AttackSequence;
		}
		return false;
	}

	private static int EstimateEventBytes(uint kind)
	{
		switch (kind)
		{
		case 1u:
		case 2u:
		case 5u:
			return 256;
		case 3u:
		case 4u:
			return 1280;
		case 6u:
		case 8u:
			return 512;
		case 7u:
		case 12u:
			return 1536;
		case 10u:
		case 11u:
			return 640;
		default:
			return 512;
		}
	}
}
