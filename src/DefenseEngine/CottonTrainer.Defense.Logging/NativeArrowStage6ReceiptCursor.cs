using System.Collections.Generic;
using System.Linq;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense.Logging;

internal sealed class NativeArrowStage6ReceiptCursor
{
	private readonly record struct ScopeKey(ulong Epoch, ulong AttemptToken, ulong QueryToken, ulong Source, ulong TargetGameObject, ulong Collision, ulong SourceSequence, ulong Arrow, ulong ArrowHandle, ulong ArrowGeneration);

	private readonly record struct AttemptKey(ulong AttemptToken, ulong Source, ulong Collision, ulong SourceSequence, ulong Arrow, ulong ArrowHandle, ulong ArrowGeneration);

	private sealed record PendingAttempt(NativeArrowStage6Receipt Latest, bool FirstMissLogged);

	private const ulong Capacity = 32uL;

	private readonly HashSet<ulong> _seen = new HashSet<ulong>();

	private readonly Queue<ulong> _seenOrder = new Queue<ulong>();

	private readonly HashSet<ScopeKey> _reportedScopes = new HashSet<ScopeKey>();

	private readonly Queue<ScopeKey> _scopeOrder = new Queue<ScopeKey>();

	private readonly HashSet<ulong> _observedBeforeRetention = new HashSet<ulong>();

	private readonly Dictionary<AttemptKey, PendingAttempt> _pendingAttempts = new Dictionary<AttemptKey, PendingAttempt>();

	private readonly Queue<AttemptKey> _pendingAttemptOrder = new Queue<AttemptKey>();

	private ulong _lostThrough;

	private ulong _dropped;

	private ulong _unstable;

	private ulong _malformed;

	private ulong _lastNext;

	private ulong _pendingEvictions;

	private bool _initialized;

	internal NativeArrowStage6ReceiptPoll Observe(NativeArrowStage6ReceiptStatus status)
	{
		bool flag = _initialized && status.Next < _lastNext;
		ulong pendingEvictions = _pendingEvictions;
		ulong pendingAttemptsInvalidatedByReset = (ulong)(flag ? _pendingAttempts.Count : 0);
		if (flag)
		{
			_seen.Clear();
			_seenOrder.Clear();
			_reportedScopes.Clear();
			_scopeOrder.Clear();
			_observedBeforeRetention.Clear();
			_pendingAttempts.Clear();
			_pendingAttemptOrder.Clear();
			_lostThrough = 0uL;
			_initialized = false;
		}
		List<NativeArrowStage6Receipt> list = new List<NativeArrowStage6Receipt>();
		foreach (NativeArrowStage6Receipt item in status.Receipts.OrderBy((NativeArrowStage6Receipt item) => item.RingSequence))
		{
			if (item.RingSequence != 0L && _seen.Add(item.RingSequence))
			{
				if (item.RingSequence > _lostThrough)
				{
					_observedBeforeRetention.Add(item.RingSequence);
				}
				_seenOrder.Enqueue(item.RingSequence);
				while ((ulong)_seenOrder.Count > 256uL)
				{
					_seen.Remove(_seenOrder.Dequeue());
				}
				if (ShouldEmit(item))
				{
					list.Add(item);
				}
			}
		}
		List<NativeArrowStage6LostRange> list2 = new List<NativeArrowStage6LostRange>();
		ulong safeLostThrough = ((status.Next > 32) ? (status.Next - 32) : 0);
		if (!_initialized)
		{
			_lostThrough = safeLostThrough;
			_initialized = true;
		}
		else if (safeLostThrough > _lostThrough)
		{
			ulong start = _lostThrough + 1;
			ulong num = start;
			foreach (ulong item2 in from sequence in (from sequence in status.Receipts.Select((NativeArrowStage6Receipt item) => item.RingSequence).Concat(_observedBeforeRetention).Distinct()
					orderby sequence
					select sequence).ToArray()
				where sequence >= start && sequence <= safeLostThrough
				select sequence)
			{
				if (item2 > num)
				{
					list2.Add(new NativeArrowStage6LostRange(num, item2 - 1, item2 - num));
				}
				if (item2 == ulong.MaxValue)
				{
					num = ulong.MaxValue;
					break;
				}
				num = item2 + 1;
			}
			if (num <= safeLostThrough)
			{
				list2.Add(new NativeArrowStage6LostRange(num, safeLostThrough, safeLostThrough - num + 1));
			}
			_lostThrough = safeLostThrough;
		}
		_observedBeforeRetention.RemoveWhere((ulong sequence) => sequence <= _lostThrough);
		bool qualityChanged = flag || status.Dropped != _dropped || status.UnstableSlots != _unstable || status.MalformedSlots != _malformed || list2.Count != 0 || _pendingEvictions != pendingEvictions;
		_dropped = status.Dropped;
		_unstable = status.UnstableSlots;
		_malformed = status.MalformedSlots;
		_lastNext = status.Next;
		return new NativeArrowStage6ReceiptPoll(list, list2, qualityChanged, flag, pendingAttemptsInvalidatedByReset, _pendingEvictions);
	}

	private bool ShouldEmit(NativeArrowStage6Receipt receipt)
	{
		uint num = receipt.Event;
		if (num - 1 <= 1)
		{
			if (receipt.FollowupPending && TryAttemptKey(receipt, out var key))
			{
				RememberPending(key, receipt, firstMissLogged: false);
			}
			return true;
		}
		if (receipt.Event == 3)
		{
			if (!TryAttemptKey(receipt, out var key2))
			{
				return true;
			}
			if (receipt.FollowupPending)
			{
				if (_pendingAttempts.TryGetValue(key2, out PendingAttempt value))
				{
					if (value.FirstMissLogged)
					{
						return false;
					}
					_pendingAttempts[key2] = value with
					{
						FirstMissLogged = true,
						Latest = receipt
					};
					return true;
				}
				RememberPending(key2, receipt, firstMissLogged: true);
				return true;
			}
			if (receipt.FollowupConsumed && receipt.HasCompleteArrowIdentity && _pendingAttempts.TryGetValue(key2, out PendingAttempt value2) && Compatible(value2.Latest, receipt))
			{
				_pendingAttempts.Remove(key2);
				return true;
			}
			return FirstScopedEvent(receipt);
		}
		if (receipt.Event == 4 && receipt.Reason == 8 && receipt.FollowupConsumed && receipt.ManagerListClosed && receipt.HasCompleteArrowIdentity && TryAttemptKey(receipt, out var key3))
		{
			if (_pendingAttempts.TryGetValue(key3, out PendingAttempt value3) && Compatible(value3.Latest, receipt))
			{
				_pendingAttempts.Remove(key3);
			}
			return true;
		}
		return false;
	}

	private void RememberPending(AttemptKey key, NativeArrowStage6Receipt receipt, bool firstMissLogged)
	{
		if (_pendingAttempts.ContainsKey(key))
		{
			return;
		}
		_pendingAttempts.Add(key, new PendingAttempt(receipt, firstMissLogged));
		_pendingAttemptOrder.Enqueue(key);
		AttemptKey result;
		while (_pendingAttempts.Count > 128 && _pendingAttemptOrder.TryDequeue(out result))
		{
			if (_pendingAttempts.Remove(result))
			{
				_pendingEvictions++;
			}
		}
	}

	private static bool TryAttemptKey(NativeArrowStage6Receipt receipt, out AttemptKey key)
	{
		if (receipt.Epoch != 0L && receipt.AttemptTokenValid && receipt.AttemptToken != 0L)
		{
			key = new AttemptKey(receipt.AttemptToken, receipt.Source, receipt.Collision, receipt.SourceSequence, receipt.HasCompleteArrowIdentity ? receipt.Arrow : 0, receipt.HasCompleteArrowIdentity ? receipt.ArrowHandle : 0, receipt.HasCompleteArrowIdentity ? receipt.ArrowGeneration : 0);
			return true;
		}
		key = default(AttemptKey);
		return false;
	}

	private static bool Compatible(NativeArrowStage6Receipt prior, NativeArrowStage6Receipt current)
	{
		if (current.Epoch >= prior.Epoch && prior.AttemptToken == current.AttemptToken && CompatibleValue(prior.Source, current.Source) && CompatibleValue(prior.Collision, current.Collision) && CompatibleValue(prior.SourceSequence, current.SourceSequence) && CompatibleValue(prior.TargetGameObjectValid ? prior.TargetGameObject : 0, current.TargetGameObjectValid ? current.TargetGameObject : 0) && CompatibleValue(prior.HasCompleteArrowIdentity ? prior.Arrow : 0, current.HasCompleteArrowIdentity ? current.Arrow : 0) && CompatibleValue(prior.HasCompleteArrowIdentity ? prior.ArrowHandle : 0, current.HasCompleteArrowIdentity ? current.ArrowHandle : 0))
		{
			return CompatibleValue(prior.HasCompleteArrowIdentity ? prior.ArrowGeneration : 0, current.HasCompleteArrowIdentity ? current.ArrowGeneration : 0);
		}
		return false;
	}

	private static bool CompatibleValue(ulong prior, ulong current)
	{
		if (prior != 0L && current != 0L)
		{
			return prior == current;
		}
		return true;
	}

	private bool FirstScopedEvent(NativeArrowStage6Receipt receipt)
	{
		if (receipt.Epoch == 0L || !receipt.AttemptTokenValid || receipt.AttemptToken == 0L || receipt.QueryToken == 0L || !receipt.RequestEpochValid || receipt.Source == 0L || receipt.RequestEpoch == 0L || !receipt.TargetGameObjectValid || receipt.TargetGameObject == 0L || receipt.Collision == 0L || receipt.SourceSequence == 0L || !receipt.HasCompleteArrowIdentity)
		{
			return true;
		}
		ScopeKey item = new ScopeKey(receipt.Epoch, receipt.AttemptToken, receipt.QueryToken, receipt.Source, receipt.TargetGameObject, receipt.Collision, receipt.SourceSequence, receipt.Arrow, receipt.ArrowHandle, receipt.ArrowGeneration);
		if (!_reportedScopes.Add(item))
		{
			return false;
		}
		_scopeOrder.Enqueue(item);
		while (_scopeOrder.Count > 128)
		{
			_reportedScopes.Remove(_scopeOrder.Dequeue());
		}
		return true;
	}
}
