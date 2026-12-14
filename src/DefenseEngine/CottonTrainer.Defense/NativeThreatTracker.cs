using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense;

public sealed class NativeThreatTracker
{
	private readonly record struct EpisodeKey(ulong Enemy, uint Sequence, ulong Hash);

	private sealed class Episode
	{
		public ulong EnemyCreature { get; }

		public ulong EnemyGo { get; set; }

		public ulong TargetHandle { get; }

		public ulong OwnerHandle { get; set; }

		public uint MoveSequence { get; }

		public ulong MoveHash { get; }

		public ulong LastSeen { get; set; }

		public ulong TriggerTime { get; set; }

		public ulong CueEffect { get; set; }

		public ulong CueOwner { get; set; }

		public CueKind CueKind { get; set; }

		public Episode(ulong enemy, ulong enemyGo, ulong owner, uint sequence, ulong hash)
		{
			EnemyCreature = enemy;
			EnemyGo = enemyGo;
			TargetHandle = owner;
			OwnerHandle = owner;
			MoveSequence = sequence;
			MoveHash = hash;
		}
	}

	private sealed record Cue(ulong Effect, ulong Owner, ulong OwnerGo, CueKind Kind, ulong Time)
	{
		public bool Submitted { get; set; }
	}

	private enum CueKind
	{
		None,
		Red,
		Yellow,
		Blue
	}

	private const ulong ObjectTableRva = 60624160uL;

	private const ulong HandleTypeRva = 100485128uL;

	private const ulong CandidateMaxAge = 3000000uL;

	private const ulong EventMaxAge = 2500000uL;

	private const ulong CueMaxAge = 50000000uL;

	private const ulong RedHash = 1260472495890347359uL;

	private const ulong YellowHash = 8445319710891543295uL;

	private const ulong BlueHash = 15712947466157903186uL;

	private readonly IGameMemoryReader _memory;

	private readonly ulong _objectTable;

	private readonly ulong _handleTypeGlobal;

	private readonly Dictionary<EpisodeKey, Episode> _episodes = new Dictionary<EpisodeKey, Episode>();

	private readonly Dictionary<ulong, Cue> _cues = new Dictionary<ulong, Cue>();

	private ulong _playerCreature;

	public NativeThreatTracker(IGameMemoryReader memory, ulong moduleBase)
	{
		_memory = memory ?? throw new ArgumentNullException("memory");
		checked
		{
			_objectTable = moduleBase + 60624160;
			_handleTypeGlobal = moduleBase + 100485128;
		}
	}

	public NativeThreatTracker(IGameMemoryReader memory, ResolvedGameAddresses addresses)
	{
		_memory = memory ?? throw new ArgumentNullException("memory");
		ArgumentNullException.ThrowIfNull(addresses, "addresses");
		_objectTable = addresses.ResolveAddress(60624160u);
		_handleTypeGlobal = addresses.ResolveAddress(100485128u);
	}

	public void Observe(IEnumerable<NativeHookEvent> events, ulong playerCreature, ulong now100ns)
	{
		ArgumentNullException.ThrowIfNull(events, "events");
		if (playerCreature == 0L || now100ns == 0L)
		{
			Reset();
			return;
		}
		if (_playerCreature != 0L && _playerCreature != playerCreature)
		{
			Reset();
		}
		_playerCreature = playerCreature;
		foreach (NativeHookEvent item in events.OrderBy((NativeHookEvent x) => x.Sequence))
		{
			if (!IsRecent(item.InterruptTime100ns, now100ns, 2500000uL))
			{
				continue;
			}
			switch (item.Kind)
			{
			case NativeEventKind.AttackCandidate:
				ObserveCandidate(item, playerCreature);
				break;
			case NativeEventKind.CueBegin:
				ObserveCueBegin(item, playerCreature);
				break;
			case NativeEventKind.CueEnd:
			{
				if (!_cues.TryGetValue(item.A, out Cue value) || (item.B != 0L && value.Owner != item.B))
				{
					break;
				}
				_cues.Remove(item.A);
				foreach (Episode value2 in _episodes.Values)
				{
					if (value2.CueEffect == item.A && (item.B == 0L || value2.CueOwner == item.B))
					{
						value2.CueEffect = 0uL;
						value2.CueOwner = 0uL;
						value2.CueKind = CueKind.None;
					}
				}
				break;
			}
			}
		}
		EpisodeKey[] array = (from p in _episodes
			where now100ns > p.Value.LastSeen + 3000000
			select p.Key).ToArray();
		foreach (EpisodeKey key in array)
		{
			_episodes.Remove(key);
		}
		ulong[] array2 = (from p in _cues
			where now100ns > p.Value.Time + 50000000
			select p.Key).ToArray();
		foreach (ulong key2 in array2)
		{
			_cues.Remove(key2);
			foreach (Episode item2 in _episodes.Values.Where((Episode x) => x.CueEffect == key2))
			{
				ClearCue(item2);
			}
		}
	}

	public IReadOnlyList<DefenseReaction> GetReactions(ulong playerCreature, ulong now100ns, bool blockEnabled, bool dodgeEnabled, bool shieldStrikeEnabled, int blockDelayMs, int dodgeDelayMs, int shieldStrikeDelayMs)
	{
		if (playerCreature == 0L || playerCreature != _playerCreature || now100ns == 0L)
		{
			return Array.Empty<DefenseReaction>();
		}
		List<(Episode, DefenseAction, ulong)> list = new List<(Episode, DefenseAction, ulong)>();
		Episode[] array = _episodes.Values.ToArray();
		foreach (Episode episode in array)
		{
			if (now100ns < episode.LastSeen || now100ns - episode.LastSeen > 3000000)
			{
				continue;
			}
			if (!IsCandidateForPlayer(episode.EnemyCreature, episode.EnemyGo, playerCreature, out var targetHandle) || targetHandle != episode.TargetHandle || !TryReadMoveIdentity(episode.EnemyCreature, out var sequence, out var hash) || sequence != episode.MoveSequence || hash != episode.MoveHash)
			{
				_episodes.Remove(new EpisodeKey(episode.EnemyCreature, episode.MoveSequence, episode.MoveHash));
				continue;
			}
			if (episode.CueEffect != 0L && (!_cues.TryGetValue(episode.CueEffect, out Cue value) || value.Owner != episode.CueOwner || !TryResolveOwnerGo(value.Owner, out var go) || go != episode.EnemyGo))
			{
				ClearCue(episode);
			}
			if (episode.CueEffect == 0L || !_cues.TryGetValue(episode.CueEffect, out Cue value2) || value2.Submitted)
			{
				continue;
			}
			DefenseAction? defenseAction = episode.CueKind switch
			{
				CueKind.Blue => DefenseAction.ShieldStrike, 
				CueKind.Red => DefenseAction.Dodge, 
				CueKind.Yellow => DefenseAction.Block, 
				_ => null, 
			};
			if (defenseAction.HasValue && Enabled(defenseAction.Value, blockEnabled, dodgeEnabled, shieldStrikeEnabled))
			{
				DefenseAction value3 = defenseAction.Value;
				ulong num = episode.TriggerTime + To100ns(value3 switch
				{
					DefenseAction.Block => blockDelayMs, 
					DefenseAction.Dodge => dodgeDelayMs, 
					_ => shieldStrikeDelayMs, 
				});
				if (now100ns >= num)
				{
					list.Add((episode, defenseAction.Value, num));
				}
			}
		}
		(Episode, DefenseAction, ulong) tuple = (from x in list
			orderby Rank(x.Item2) descending, x.Item3
			select x).FirstOrDefault();
		if (tuple.Item1 == null)
		{
			return Array.Empty<DefenseReaction>();
		}
		_cues[tuple.Item1.CueEffect].Submitted = true;
		return new _003C_003Ez__ReadOnlySingleElementList<DefenseReaction>(new DefenseReaction(tuple.Item2, tuple.Item1.EnemyCreature, tuple.Item1.OwnerHandle, tuple.Item1.MoveSequence, Reason(tuple.Item1), tuple.Item1.MoveHash, tuple.Item1.CueEffect, tuple.Item1.CueKind.ToString(), tuple.Item1.TriggerTime));
	}

	public void Reset()
	{
		_episodes.Clear();
		_cues.Clear();
		_playerCreature = 0uL;
	}

	private void ObserveCandidate(NativeHookEvent e, ulong player)
	{
		if (e.A == 0L || e.B != player || e.E == 0L || e.C == 0L || e.D != 0L || !IsCandidateForPlayer(e.A, e.E, player, out var targetHandle))
		{
			RemoveEnemy(e.A);
		}
		else
		{
			if (!TryReadMoveIdentity(e.A, out var sequence, out var hash))
			{
				return;
			}
			EpisodeKey key = new EpisodeKey(e.A, sequence, hash);
			if (!_episodes.TryGetValue(key, out Episode value))
			{
				EpisodeKey[] array = (from x in _episodes
					where x.Key.Enemy == e.A
					select x.Key).ToArray();
				foreach (EpisodeKey key2 in array)
				{
					_episodes.Remove(key2);
				}
				value = new Episode(e.A, e.E, targetHandle, sequence, hash);
				value.TriggerTime = e.InterruptTime100ns;
				_episodes[key] = value;
				AttachBestCue(value, e.InterruptTime100ns);
			}
			value.LastSeen = e.InterruptTime100ns;
			value.EnemyGo = e.E;
		}
	}

	private void ObserveCueBegin(NativeHookEvent e, ulong player)
	{
		if (e.A == 0L || e.B == 0L || !TryResolveOwnerGo(e.B, out var ownerGo))
		{
			return;
		}
		CueKind cueKind = e.C switch
		{
			1260472495890347359uL => CueKind.Red, 
			8445319710891543295uL => CueKind.Yellow, 
			15712947466157903186uL => CueKind.Blue, 
			_ => CueKind.None, 
		};
		if (cueKind != CueKind.None)
		{
			if (!_cues.TryGetValue(e.A, out Cue value) || value.Owner != e.B || value.OwnerGo != ownerGo || value.Kind != cueKind)
			{
				_cues[e.A] = new Cue(e.A, e.B, ownerGo, cueKind, e.InterruptTime100ns);
			}
			Episode episode = (from x in _episodes.Values
				where x.EnemyGo == ownerGo && x.LastSeen <= e.InterruptTime100ns && e.InterruptTime100ns - x.LastSeen <= 3000000
				orderby x.LastSeen descending
				select x).FirstOrDefault();
			if (episode != null)
			{
				AttachBestCue(episode, e.InterruptTime100ns);
			}
		}
	}

	private bool IsCandidateForPlayer(ulong enemy, ulong enemyGo, ulong player, out ulong targetHandle)
	{
		targetHandle = 0uL;
		if (!TryReadPointer(enemy + 8, out var v) || v != enemyGo || !TryReadPointer(enemy + 25872, out var v2) || !TryReadPointer(v2 + 152, out targetHandle) || targetHandle == 0L)
		{
			return false;
		}
		if (!TryReadObjectEntry(targetHandle, out var entry) || !TryReadPointer(entry + 24, out var v3) || v3 != player)
		{
			return false;
		}
		if (TryReadUInt32(_handleTypeGlobal, out var v4))
		{
			return targetHandle >> 59 == v4;
		}
		return false;
	}

	private bool TryResolveOwnerGo(ulong ownerHandle, out ulong go)
	{
		go = 0uL;
		if (!TryReadObjectEntry(ownerHandle, out var entry) || !TryReadPointer(entry + 32, out go) || go == 0L)
		{
			return false;
		}
		if (!TryReadUInt32(go + 492, out var v))
		{
			return false;
		}
		if ((v & 0x40000) == 0)
		{
			return true;
		}
		if (!TryReadPointer(go + 408, out var v2) || !TryReadInt32(v2 + 20, out var v3) || v3 != 2 || !TryReadPointer(v2 + 8, out var v4) || v4 == 0L)
		{
			return false;
		}
		go = v4;
		return true;
	}

	private bool TryReadMoveIdentity(ulong enemy, out uint sequence, out ulong hash)
	{
		sequence = 0u;
		hash = 0uL;
		if (TryReadPointer(enemy + 25872, out var v) && TryReadPointer(v, out var v2) && TryReadPointer(v2 + 4360, out var v3) && TryReadUInt32(v3 + 2224, out sequence) && TryReadPointer(v3 + 352, out var v4) && TryReadUInt64(v4 + 104, out hash))
		{
			return hash != 0;
		}
		return false;
	}

	private bool TryReadObjectEntry(ulong handle, out ulong entry)
	{
		entry = 0uL;
		ulong num = (handle >> 32) & 0x7FFFFFF;
		if (TryAdd(_objectTable, num * 40, out entry) && TryReadUInt64(entry, out var v))
		{
			return v == handle;
		}
		return false;
	}

	private void AttachBestCue(Episode episode, ulong now)
	{
		Cue cue = (from x in _cues.Values
			where x.OwnerGo == episode.EnemyGo && x.Time <= now && now - x.Time <= 3000000
			orderby CueRank(x.Kind) descending, x.Time descending
			select x).FirstOrDefault();
		if ((object)cue != null && (episode.CueEffect == 0L || CueRank(episode.CueKind) <= CueRank(cue.Kind)))
		{
			episode.CueEffect = cue.Effect;
			episode.CueOwner = cue.Owner;
			episode.OwnerHandle = cue.Owner;
			episode.CueKind = cue.Kind;
			episode.TriggerTime = cue.Time;
		}
	}

	private void RemoveEnemy(ulong enemy)
	{
		EpisodeKey[] array = _episodes.Keys.Where((EpisodeKey x) => x.Enemy == enemy).ToArray();
		foreach (EpisodeKey key in array)
		{
			_episodes.Remove(key);
		}
	}

	private static void ClearCue(Episode episode)
	{
		episode.CueEffect = 0uL;
		episode.CueOwner = 0uL;
		episode.CueKind = CueKind.None;
		episode.OwnerHandle = episode.TargetHandle;
	}

	private bool TryReadPointer(ulong a, out ulong v)
	{
		return TryReadUInt64(a, out v);
	}

	private bool TryReadUInt64(ulong a, out ulong v)
	{
		Span<byte> span = stackalloc byte[8];
		if (!_memory.TryRead(a, span))
		{
			v = 0uL;
			return false;
		}
		v = BinaryPrimitives.ReadUInt64LittleEndian(span);
		return true;
	}

	private bool TryReadUInt32(ulong a, out uint v)
	{
		Span<byte> span = stackalloc byte[4];
		if (!_memory.TryRead(a, span))
		{
			v = 0u;
			return false;
		}
		v = BinaryPrimitives.ReadUInt32LittleEndian(span);
		return true;
	}

	private bool TryReadInt32(ulong a, out int v)
	{
		Span<byte> span = stackalloc byte[4];
		if (!_memory.TryRead(a, span))
		{
			v = 0;
			return false;
		}
		v = BinaryPrimitives.ReadInt32LittleEndian(span);
		return true;
	}

	private static bool TryAdd(ulong a, ulong b, out ulong r)
	{
		r = a + b;
		return r >= a;
	}

	private static bool IsRecent(ulong t, ulong now, ulong max)
	{
		if (t != 0L && t <= now)
		{
			return now - t <= max;
		}
		return false;
	}

	private static ulong To100ns(int ms)
	{
		return (ulong)Math.Max(0, ms) * 10000uL;
	}

	private static int Rank(DefenseAction a)
	{
		return a switch
		{
			DefenseAction.Block => 1, 
			DefenseAction.Dodge => 2, 
			_ => 3, 
		};
	}

	private static int CueRank(CueKind a)
	{
		return a switch
		{
			CueKind.Blue => 3, 
			CueKind.Red => 2, 
			CueKind.Yellow => 1, 
			_ => 0, 
		};
	}

	private static bool Enabled(DefenseAction a, bool b, bool d, bool s)
	{
		return a switch
		{
			DefenseAction.Block => b, 
			DefenseAction.Dodge => d, 
			_ => s, 
		};
	}

	private static string Reason(Episode e)
	{
		return $"{e.CueKind} cue：已关联同一敌人对象与预警生命周期";
	}
}
