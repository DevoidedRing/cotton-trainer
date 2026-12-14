using System.Linq;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense.Logging;

internal sealed class NativeEarlyRollGateCursor
{
	private ulong _lastOrdinal;

	private ulong _writes;

	private ulong _overwrites;

	private ulong _cacheReplacements;

	private ulong _capacityRejected;

	private ulong _readerUnstable;

	private uint _unstableEntries;

	private long _lastReaderQualityAt;

	private long _lastGeneralQualityAt;

	private long _lastCapacityQualityAt;

	private ulong _reportedCapacityRejected;

	private bool _generalQualityPending;

	internal NativeEarlyRollGatePoll Observe(NativeEarlyRollGateStatus status, long now)
	{
		if (status.Writes < _writes)
		{
			_lastOrdinal = (_writes = (_overwrites = (_cacheReplacements = (_capacityRejected = (_readerUnstable = 0uL)))));
			_unstableEntries = 0u;
			_lastReaderQualityAt = (_lastCapacityQualityAt = (_lastGeneralQualityAt = 0L));
			_reportedCapacityRejected = 0uL;
			_generalQualityPending = false;
		}
		NativeEarlyRollGateReceipt[] array = (from receipt in status.Receipts
			where receipt.Ordinal > _lastOrdinal
			orderby receipt.Ordinal
			select receipt).ToArray();
		ulong num = ((array.Length != 0 && array[0].Ordinal > _lastOrdinal + 1) ? (array[0].Ordinal - _lastOrdinal - 1) : 0);
		if (array.Length != 0)
		{
			_lastOrdinal = array[^1].Ordinal;
		}
		ulong num2 = status.Writes - _writes;
		_generalQualityPending |= status.Overwrites != _overwrites || status.CacheReplacements != _cacheReplacements || status.UnstableEntries != _unstableEntries || num != 0;
		bool flag = _generalQualityPending && (_lastGeneralQualityAt == 0L || now - _lastGeneralQualityAt >= 1000);
		if (flag)
		{
			_lastGeneralQualityAt = now;
			_generalQualityPending = false;
		}
		bool num3 = status.CapacityRejected != _reportedCapacityRejected;
		bool flag2 = _reportedCapacityRejected == 0L && status.CapacityRejected != 0;
		bool flag3 = status.CapacityRejected < _capacityRejected;
		if (num3 && (flag2 || flag3 || now - _lastCapacityQualityAt >= 1000))
		{
			flag = true;
			_reportedCapacityRejected = status.CapacityRejected;
			_lastCapacityQualityAt = now;
		}
		if (status.ReaderUnstable != _readerUnstable && (_lastReaderQualityAt == 0L || now - _lastReaderQualityAt >= 1000))
		{
			flag = true;
			_readerUnstable = status.ReaderUnstable;
			_lastReaderQualityAt = now;
		}
		_writes = status.Writes;
		_overwrites = status.Overwrites;
		_cacheReplacements = status.CacheReplacements;
		_capacityRejected = status.CapacityRejected;
		_unstableEntries = status.UnstableEntries;
		return new NativeEarlyRollGatePoll(array, flag, num2, num2 > (ulong)array.Length, num);
	}
}
