using System.Collections.Generic;
using System.Linq;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense.Logging;

internal sealed class NativeEarlyRollLifetimeCursor
{
	private readonly Dictionary<ulong, NativeEarlyRollLifetimeWitness> _latest = new Dictionary<ulong, NativeEarlyRollLifetimeWitness>();

	private ulong _writes;

	private ulong _incomplete;

	private ulong _retired;

	private ulong _readerUnstable;

	internal NativeEarlyRollLifetimePoll Observe(NativeEarlyRollLifetimeStatus status)
	{
		if (status.Writes < _writes)
		{
			_latest.Clear();
		}
		HashSet<ulong> activeGenerations = status.Witnesses.Select((NativeEarlyRollLifetimeWitness item) => item.SourceGeneration).ToHashSet();
		ulong[] array = _latest.Keys.Where((ulong item) => !activeGenerations.Contains(item)).ToArray();
		foreach (ulong key in array)
		{
			_latest.Remove(key);
		}
		List<NativeEarlyRollLifetimeWitness> list = new List<NativeEarlyRollLifetimeWitness>();
		foreach (NativeEarlyRollLifetimeWitness witness in status.Witnesses)
		{
			if (!_latest.TryGetValue(witness.SourceGeneration, out NativeEarlyRollLifetimeWitness value) || value.Quality != witness.Quality || value.Status != witness.Status || value.Reason != witness.Reason || value.Snapshot != witness.Snapshot || value.Definition != witness.Definition || value.Outer != witness.Outer || value.System != witness.System)
			{
				_latest[witness.SourceGeneration] = witness;
				list.Add(witness);
			}
			else
			{
				_latest[witness.SourceGeneration] = witness;
			}
		}
		ulong writesSincePreviousPoll = ((status.Writes >= _writes) ? (status.Writes - _writes) : status.Writes);
		bool qualityChanged = status.Incomplete != _incomplete || status.Retired != _retired || status.ReaderUnstable != _readerUnstable;
		_writes = status.Writes;
		_incomplete = status.Incomplete;
		_retired = status.Retired;
		_readerUnstable = status.ReaderUnstable;
		return new NativeEarlyRollLifetimePoll(list, qualityChanged, writesSincePreviousPoll);
	}
}
