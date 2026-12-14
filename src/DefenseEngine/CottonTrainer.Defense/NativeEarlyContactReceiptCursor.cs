using System.Collections.Generic;
using System.Linq;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense;

internal sealed class NativeEarlyContactReceiptCursor
{
	private readonly Dictionary<int, (ulong Generation, ulong Status2, ulong Candidate, ulong? Action, ulong Hit, uint Status, uint Eligibility, uint Quality, uint BQuality, bool ContinuityEnded)> _seen = new Dictionary<int, (ulong, ulong, ulong, ulong?, ulong, uint, uint, uint, uint, bool)>();

	private ulong _lastWrites;

	private ulong _lastGeneration;

	private ulong _lastOverwrites;

	private ulong _lastDropped;

	private ulong _lastUnknown;

	private ulong _reportedReaderUnstable;

	private long _lastUnstableLog;

	internal void Reset()
	{
		_seen.Clear();
		_lastWrites = (_lastGeneration = (_lastOverwrites = (_lastDropped = (_lastUnknown = 0uL))));
		_reportedReaderUnstable = 0uL;
		_lastUnstableLog = 0L;
	}

	internal NativeEarlyContactReceiptPoll Observe(NativeEarlyContactReceiptStatus status, long nowMilliseconds)
	{
		if (status.Writes < _lastWrites || status.NextGeneration < _lastGeneration)
		{
			Reset();
		}
		List<NativeEarlyContactReceipt> list = new List<NativeEarlyContactReceipt>(8);
		foreach (NativeEarlyContactReceipt item in status.Entries.OrderBy((NativeEarlyContactReceipt item) => item.Generation))
		{
			(ulong, ulong, ulong, ulong?, ulong, uint, uint, uint, uint, bool) tuple = (item.Generation, item.Status2Epoch, item.CandidateEpoch, item.AutoDefenseActionEpoch, item.HitEpoch, item.ContactStatus, item.Eligibility, item.Quality, item.BQuality, item.LastEpoch == 0);
			if (_seen.TryGetValue(item.Slot, out (ulong, ulong, ulong, ulong?, ulong, uint, uint, uint, uint, bool) value))
			{
				(ulong, ulong, ulong, ulong?, ulong, uint, uint, uint, uint, bool) tuple2 = value;
				(ulong, ulong, ulong, ulong?, ulong, uint, uint, uint, uint, bool) tuple3 = tuple;
				if (tuple2.Item1 == tuple3.Item1 && tuple2.Item2 == tuple3.Item2 && tuple2.Item3 == tuple3.Item3 && tuple2.Item4 == tuple3.Item4 && tuple2.Item5 == tuple3.Item5 && tuple2.Item6 == tuple3.Item6 && tuple2.Item7 == tuple3.Item7 && tuple2.Rest.Item1 == tuple3.Rest.Item1 && tuple2.Rest.Item2 == tuple3.Rest.Item2 && tuple2.Rest.Item3 == tuple3.Rest.Item3)
				{
					continue;
				}
			}
			_seen[item.Slot] = tuple;
			list.Add(item);
		}
		ulong num = status.Writes - _lastWrites;
		bool qualityChanged = status.Overwrites != _lastOverwrites || status.Dropped != _lastDropped || status.Unknown != _lastUnknown;
		if (status.ReaderUnstable != _reportedReaderUnstable && (_lastUnstableLog == 0L || nowMilliseconds - _lastUnstableLog >= 1000))
		{
			qualityChanged = true;
			_reportedReaderUnstable = status.ReaderUnstable;
			_lastUnstableLog = nowMilliseconds;
		}
		_lastWrites = status.Writes;
		_lastGeneration = status.NextGeneration;
		_lastOverwrites = status.Overwrites;
		_lastDropped = status.Dropped;
		_lastUnknown = status.Unknown;
		return new NativeEarlyContactReceiptPoll(list, qualityChanged, num, num > (ulong)list.Count);
	}
}
