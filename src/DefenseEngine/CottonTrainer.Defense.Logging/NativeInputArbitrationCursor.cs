using System.Linq;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense.Logging;

internal sealed class NativeInputArbitrationCursor
{
	private ulong _lastOrdinal;

	private ulong _writes;

	private ulong _reportedDropped;

	private ulong _reportedReaderUnstable;

	private bool _qualityPending;

	private long _lastQualityAt;

	internal NativeInputArbitrationPoll Observe(NativeInputArbitrationStatus status, long now)
	{
		if (status.Writes < _writes)
		{
			_lastOrdinal = (_writes = (_reportedDropped = (_reportedReaderUnstable = 0uL)));
			_qualityPending = false;
			_lastQualityAt = 0L;
		}
		NativeInputArbitrationReceipt[] array = (from item in status.Receipts
			where item.Ordinal > _lastOrdinal
			orderby item.Ordinal
			select item).ToArray();
		ulong num = ((array.Length != 0 && array[0].Ordinal > _lastOrdinal + 1) ? (array[0].Ordinal - _lastOrdinal - 1) : 0);
		if (array.Length != 0)
		{
			_lastOrdinal = array[^1].Ordinal;
		}
		ulong num2 = status.Writes - _writes;
		_qualityPending |= status.Dropped != _reportedDropped || status.ReaderUnstable != _reportedReaderUnstable || num != 0;
		bool flag = _qualityPending && (_lastQualityAt == 0L || now - _lastQualityAt >= 1000);
		if (flag)
		{
			_reportedDropped = status.Dropped;
			_reportedReaderUnstable = status.ReaderUnstable;
			_lastQualityAt = now;
			_qualityPending = false;
		}
		_writes = status.Writes;
		return new NativeInputArbitrationPoll(array, flag, num2, num2 > (ulong)array.Length, num);
	}
}
