using System;
using System.Collections.Generic;
using System.Linq;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense.Logging;

internal sealed class NativeLateArrowReceiptCursor
{
	private const ulong Capacity = 32uL;

	private readonly HashSet<ulong> _seen = new HashSet<ulong>();

	private readonly Queue<ulong> _seenOrder = new Queue<ulong>();

	private readonly Dictionary<ulong, ulong> _observedBySlot = new Dictionary<ulong, ulong>();

	private ulong _lastNext;

	private ulong _lastDropped;

	private ulong _unstable;

	private ulong _malformed;

	private ulong _revisionBefore;

	private ulong _revisionAfter;

	private bool _initialized;

	internal NativeLateArrowReceiptPoll Observe(NativeLateArrowReceiptStatus status)
	{
		ArgumentNullException.ThrowIfNull(status, "status");
		bool flag = !_initialized;
		bool flag2 = _initialized && (status.Next < _lastNext || status.Dropped < _lastDropped);
		if (flag2)
		{
			_seen.Clear();
			_seenOrder.Clear();
			_observedBySlot.Clear();
			_initialized = false;
			flag = true;
		}
		List<NativeLateArrowReceipt> list = new List<NativeLateArrowReceipt>();
		Dictionary<ulong, NativeLateArrowReceipt> dictionary = (from item in status.Receipts
			where item.RingSequence != 0
			group item by (item.RingSequence - 1) % 32).ToDictionary((IGrouping<ulong, NativeLateArrowReceipt> group) => group.Key, (IGrouping<ulong, NativeLateArrowReceipt> group) => group.OrderByDescending((NativeLateArrowReceipt item) => item.RingSequence).First());
		List<ulong> list2 = new List<ulong>();
		KeyValuePair<ulong, ulong>[] array = _observedBySlot.ToArray();
		for (int num = 0; num < array.Length; num++)
		{
			KeyValuePair<ulong, ulong> keyValuePair = array[num];
			var (num4, key) = keyValuePair;
			if (dictionary.TryGetValue(key, out var value) && value.RingSequence > num4)
			{
				list2.Add(num4);
				_observedBySlot.Remove(num4);
			}
		}
		foreach (NativeLateArrowReceipt item in status.Receipts.OrderBy((NativeLateArrowReceipt item) => item.RingSequence))
		{
			if (item.RingSequence != 0L && item.RingSequence < status.Next && _seen.Add(item.RingSequence))
			{
				_observedBySlot[item.RingSequence] = (item.RingSequence - 1) % 32;
				_seenOrder.Enqueue(item.RingSequence);
				while ((ulong)_seenOrder.Count > 256uL)
				{
					_seen.Remove(_seenOrder.Dequeue());
				}
				while ((ulong)_observedBySlot.Count > 32uL)
				{
					_observedBySlot.Remove(_observedBySlot.Keys.Min());
				}
				list.Add(item);
			}
		}
		List<NativeLateArrowLostRange> list3 = new List<NativeLateArrowLostRange>();
		List<NativeLateArrowUnknownRange> list4 = new List<NativeLateArrowUnknownRange>();
		IReadOnlyList<NativeLateArrowOverwrittenRange> readOnlyList = GroupOverwritten(list2, "previously_observed_slot_replaced_by_newer_sequence");
		HashSet<ulong> available = (from item in status.Receipts
			select item.RingSequence into sequence
			where sequence != 0
			select sequence).ToHashSet();
		ulong num5 = 0uL;
		if (flag && status.Next > 1)
		{
			ulong num6 = status.Next - 1;
			ulong num7 = ((status.Next > 32) ? (status.Next - 32) : 1);
			if (num7 > 1)
			{
				list4.Add(new NativeLateArrowUnknownRange(1uL, num7 - 1, num7 - 1, "pre_attach_assigned_history_outside_ring_publication_unknown"));
			}
			for (ulong num8 = num7; num8 <= num6; num8++)
			{
				if (!available.Contains(num8))
				{
					list4.Add(new NativeLateArrowUnknownRange(num8, num8, 1uL, "initial_snapshot_assigned_ticket_missing_cause_unknown"));
				}
				if (num8 == ulong.MaxValue)
				{
					break;
				}
			}
		}
		else if (!flag && status.Next > _lastNext)
		{
			ulong first = _lastNext;
			ulong num9 = status.Next - 1;
			ulong val = ((status.Next > 32) ? (status.Next - 32) : 1);
			ulong num10 = Math.Max(first, val);
			List<ulong> list5 = new List<ulong>();
			if (first < num10)
			{
				ulong oldLast = Math.Min(num9, num10 - 1);
				ulong num11 = ((oldLast >= first) ? (oldLast - first + 1) : 0);
				ulong num12 = (ulong)_seen.Count((ulong sequence) => sequence >= first && sequence <= oldLast && !available.Contains(sequence));
				ulong num13 = ((num11 > num12) ? (num11 - num12) : 0);
				if (num13 != 0L)
				{
					list3.Add(new NativeLateArrowLostRange(first, oldLast, num13, "assigned_ticket_missing_before_current_retention"));
					list4.Add(new NativeLateArrowUnknownRange(first, oldLast, num13, "ticket_missing_before_retention_busy_or_overwritten"));
				}
			}
			for (ulong num14 = num10; num14 <= num9 && num14 != 0L; num14++)
			{
				if (!available.Contains(num14) && !_seen.Contains(num14))
				{
					list5.Add(num14);
					list4.Add(new NativeLateArrowUnknownRange(num14, num14, 1uL, (status.UnstableSlots != 0L || status.MalformedSlots != 0L) ? "retained_ticket_not_stably_read" : "assigned_ticket_missing_busy_or_observation_gap"));
				}
				if (num14 == ulong.MaxValue)
				{
					break;
				}
			}
			list3.AddRange(GroupLost(list5, "assigned_sequence_not_read"));
		}
		if (!flag && status.Dropped > _lastDropped)
		{
			ulong num15 = readOnlyList.Aggregate(0uL, (ulong sum, NativeLateArrowOverwrittenRange range) => SaturatingAdd(sum, range.Count));
			ulong num16 = status.Dropped - _lastDropped;
			if (num16 > num15)
			{
				num5 = num16 - num15;
				list4.Add(new NativeLateArrowUnknownRange(0uL, 0uL, num5, "native_drop_counter_includes_unsequenced_or_unobserved_rows"));
			}
		}
		bool qualityChanged = flag || flag2 || status.Dropped != _lastDropped || status.UnstableSlots != _unstable || status.MalformedSlots != _malformed || status.RevisionBefore != _revisionBefore || status.RevisionAfter != _revisionAfter || list3.Count != 0 || list4.Count != 0 || readOnlyList.Count != 0;
		_lastNext = status.Next;
		_lastDropped = status.Dropped;
		_unstable = status.UnstableSlots;
		_malformed = status.MalformedSlots;
		_revisionBefore = status.RevisionBefore;
		_revisionAfter = status.RevisionAfter;
		_initialized = true;
		return new NativeLateArrowReceiptPoll(list, list3, list4, readOnlyList, qualityChanged, flag2, flag, num5);
	}

	private static IReadOnlyList<NativeLateArrowLostRange> GroupLost(IEnumerable<ulong> values, string reason)
	{
		ulong[] array = (from value in values.Distinct()
			orderby value
			select value).ToArray();
		if (array.Length == 0)
		{
			return Array.Empty<NativeLateArrowLostRange>();
		}
		List<NativeLateArrowLostRange> list = new List<NativeLateArrowLostRange>();
		ulong num = array[0];
		ulong num2 = num;
		for (int num3 = 1; num3 < array.Length; num3++)
		{
			if (num2 != ulong.MaxValue && array[num3] == num2 + 1)
			{
				num2 = array[num3];
				continue;
			}
			list.Add(new NativeLateArrowLostRange(num, num2, num2 - num + 1, reason));
			num = (num2 = array[num3]);
		}
		list.Add(new NativeLateArrowLostRange(num, num2, num2 - num + 1, reason));
		return list;
	}

	private static IReadOnlyList<NativeLateArrowOverwrittenRange> GroupOverwritten(IEnumerable<ulong> values, string reason)
	{
		ulong[] array = (from value in values.Distinct()
			orderby value
			select value).ToArray();
		if (array.Length == 0)
		{
			return Array.Empty<NativeLateArrowOverwrittenRange>();
		}
		List<NativeLateArrowOverwrittenRange> list = new List<NativeLateArrowOverwrittenRange>();
		ulong num = array[0];
		ulong num2 = num;
		for (int num3 = 1; num3 < array.Length; num3++)
		{
			if (num2 != ulong.MaxValue && array[num3] == num2 + 1)
			{
				num2 = array[num3];
				continue;
			}
			list.Add(new NativeLateArrowOverwrittenRange(num, num2, num2 - num + 1, reason));
			num = (num2 = array[num3]);
		}
		list.Add(new NativeLateArrowOverwrittenRange(num, num2, num2 - num + 1, reason));
		return list;
	}

	private static ulong SaturatingAdd(ulong left, ulong right)
	{
		if ((ulong)(-1L - (long)left) >= right)
		{
			return left + right;
		}
		return ulong.MaxValue;
	}
}
