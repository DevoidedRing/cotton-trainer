using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;

namespace CottonTrainer.Defense;

public sealed class PlayerMeterReader(IGameMemoryReader memory, GameStateReader bindingReader)
{
	public const ulong BifrostGreyDmgHash = 1311812983335518144uL;

	private const int MaxNodes = 256;

	public PlayerMeterSnapshot ReadAllSafe(GameBindingObservation binding)
	{
		try
		{
			return ReadAll(binding);
		}
		catch (Exception ex) when (((ex is IOException || ex is Win32Exception || ex is InvalidOperationException || ex is ArgumentException || ex is OverflowException) ? 1 : 0) != 0)
		{
			return new PlayerMeterSnapshot(binding.Player, binding.Creature, "read_error", 0, Array.Empty<PlayerMeterValue>());
		}
	}

	public PlayerMeterObservation ReadSafe(GameBindingObservation binding, ulong hash)
	{
		try
		{
			return Read(binding, hash);
		}
		catch (Exception ex) when (((ex is IOException || ex is Win32Exception || ex is InvalidOperationException || ex is ArgumentException || ex is OverflowException) ? 1 : 0) != 0)
		{
			return new PlayerMeterObservation(binding.Player, binding.Creature, hash, null, "read_error", 0);
		}
	}

	public PlayerMeterObservation Read(GameBindingObservation binding, ulong hash)
	{
		PlayerMeterSnapshot playerMeterSnapshot = ReadAll(binding);
		if (!playerMeterSnapshot.Known)
		{
			return new PlayerMeterObservation(playerMeterSnapshot.Player, playerMeterSnapshot.Creature, hash, null, playerMeterSnapshot.Quality, playerMeterSnapshot.Visited);
		}
		PlayerMeterValue playerMeterValue = playerMeterSnapshot.Meters.FirstOrDefault((PlayerMeterValue item) => item.Hash == hash);
		if ((object)playerMeterValue != null)
		{
			return new PlayerMeterObservation(playerMeterSnapshot.Player, playerMeterSnapshot.Creature, hash, playerMeterValue.Value, playerMeterSnapshot.Quality, playerMeterSnapshot.Visited);
		}
		return new PlayerMeterObservation(playerMeterSnapshot.Player, playerMeterSnapshot.Creature, hash, null, "hash_missing", playerMeterSnapshot.Visited);
	}

	public PlayerMeterSnapshot ReadAll(GameBindingObservation binding)
	{
		if (!binding.Ready || binding.Player == 0L || binding.Creature == 0L)
		{
			return Unknown("binding_unavailable");
		}
		if (binding.Creature > 18446744073709536855uL)
		{
			return Unknown("invalid_pointer");
		}
		ulong num = binding.Creature + 14760;
		if (!TryU64(num, out var value) || value == 0L)
		{
			return Unknown("head_unreadable");
		}
		HashSet<ulong> hashSet = new HashSet<ulong>();
		HashSet<ulong> hashSet2 = new HashSet<ulong>();
		List<PlayerMeterValue> list = new List<PlayerMeterValue>();
		ulong num2 = value;
		int i = 0;
		Span<byte> destination = stackalloc byte[48];
		Span<byte> span = stackalloc byte[48];
		for (; i < 256; i++)
		{
			if (num2 == num)
			{
				break;
			}
			if (num2 == 0L || !hashSet.Add(num2))
			{
				return Unknown("cycle_or_null", i);
			}
			if (num2 > 18446744073709551567uL)
			{
				return Unknown("invalid_pointer", i);
			}
			if (!memory.TryRead(num2, destination) || !memory.TryRead(num2, span))
			{
				return Unknown("node_unreadable", i);
			}
			if (!((ReadOnlySpan<byte>)destination.Slice(0, 44)).SequenceEqual((ReadOnlySpan<byte>)span.Slice(0, 44)))
			{
				return Unknown("node_unstable", i);
			}
			ulong num3 = BinaryPrimitives.ReadUInt64LittleEndian(span.Slice(32));
			if (!hashSet2.Add(num3))
			{
				return Unknown("duplicate_hash", i + 1);
			}
			float num4 = BitConverter.ToSingle(span.Slice(40, 4));
			if (!float.IsFinite(num4))
			{
				return Unknown("nonfinite_value", i + 1);
			}
			list.Add(new PlayerMeterValue(num3, num4));
			num2 = BinaryPrimitives.ReadUInt64LittleEndian(span);
		}
		if (num2 != num)
		{
			return Unknown("unclosed_or_capacity", i);
		}
		if (!TryU64(num, out var value2) || value2 != value)
		{
			return Unknown("head_changed", i);
		}
		GameBindingObservation gameBindingObservation = bindingReader.ReadBinding();
		if (!gameBindingObservation.Ready || gameBindingObservation.Player != binding.Player || gameBindingObservation.Creature != binding.Creature)
		{
			return Unknown("player_changed", i);
		}
		return new PlayerMeterSnapshot(binding.Player, binding.Creature, "closed_stable_unique", i, list);
		PlayerMeterSnapshot Unknown(string quality, int visited = 0)
		{
			return new PlayerMeterSnapshot(binding.Player, binding.Creature, quality, visited, Array.Empty<PlayerMeterValue>());
		}
	}

	private bool TryU64(ulong address, out ulong value)
	{
		Span<byte> span = stackalloc byte[8];
		if (!memory.TryRead(address, span))
		{
			value = 0uL;
			return false;
		}
		value = BinaryPrimitives.ReadUInt64LittleEndian(span);
		return true;
	}
}
