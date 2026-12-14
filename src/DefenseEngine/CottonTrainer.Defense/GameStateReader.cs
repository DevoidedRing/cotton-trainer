using System;
using System.Buffers.Binary;

namespace CottonTrainer.Defense;

public sealed class GameStateReader
{
	private const ulong PlayerGlobalRva = 96019504uL;

	private const int SnapshotCapacity = 8;

	private const int SnapshotSize = 424;

	private const int RequestCapacity = 4;

	private const int MaxRuleCount = 16;

	private readonly IGameMemoryReader _memory;

	private readonly ulong _playerGlobal;

	public GameStateReader(IGameMemoryReader memory, ulong moduleBase)
	{
		_memory = memory ?? throw new ArgumentNullException("memory");
		_playerGlobal = checked(moduleBase + 96019504);
	}

	public GameStateReader(IGameMemoryReader memory, ResolvedGameAddresses addresses)
	{
		_memory = memory ?? throw new ArgumentNullException("memory");
		if (addresses == null)
		{
			throw new ArgumentNullException("addresses");
		}
		_playerGlobal = addresses.ResolveAddress(96019504u);
	}

	public GameObservation Read()
	{
		if (!TryReadPointer(_playerGlobal, out var value) || !IsReadablePointer(value))
		{
			return GameObservation.NotReady("玩家对象未就绪");
		}
		if (!TryReadPointer(value + 8, out var value2) || !IsReadablePointer(value2))
		{
			return GameObservation.NotReady("角色对象未就绪");
		}
		if (!TryReadPointer(value2 + 25872, out var value3) || !IsReadablePointer(value3))
		{
			return GameObservation.NotReady("战斗系统未就绪");
		}
		if (!TryReadPointer(value3, out var value4) || !IsReadablePointer(value4))
		{
			return GameObservation.NotReady("动作系统未就绪");
		}
		if (!TryReadPointer(value4 + 4360, out var value5) || !IsReadablePointer(value5))
		{
			return GameObservation.NotReady("当前动作未就绪");
		}
		if (!TryReadUInt32(value5 + 2224, out var value6) || !TryReadPointer(value5 + 352, out var value7) || !IsReadablePointer(value7) || !TryReadPointer(value7 + 104, out var value8))
		{
			return GameObservation.NotReady("动作状态读取失败");
		}
		if (!TryReadUInt32(value5 + 1416, out var value9) || value9 > 16 || !TryReadUInt64(value5 + 2136, out var value10))
		{
			return GameObservation.NotReady("动作规则边界无效");
		}
		ulong address = value4 + 8;
		if (!TryReadInt32(value4 + 72, out var value11) || !TryReadInt32(value4 + 4272, out var value12) || value11 < 0 || value11 > 8 || value12 < 0 || value12 > 4)
		{
			return GameObservation.NotReady("动作快照边界无效");
		}
		if (value11 == 0 || !IsReadableRange(address, value11 * 8))
		{
			return GameObservation.NotReady("动作快照未发布");
		}
		ulong address2 = value4 + 80;
		bool flag = false;
		int ruleCount = 0;
		ulong combatFlags = 0uL;
		ulong moveHash = 0uL;
		uint num = 0u;
		for (int i = 0; i < value11; i++)
		{
			if (!TryAdd(address, (ulong)(i * 8), out var result) || !TryReadPointer(result, out var value13) || !IsReadablePointer(value13))
			{
				return GameObservation.NotReady("动作快照指针无效");
			}
			if (!TryAdd(address2, (ulong)(i * 424), out var result2) || !IsReadableRange(result2, 424))
			{
				return GameObservation.NotReady("动作快照存储无效");
			}
			if (value13 != result2)
			{
				return GameObservation.NotReady("动作快照指针与存储不一致");
			}
			if (!TryReadByte(result2 + 422, out var value14) || !TryReadInt32(result2 + 128, out var value15) || !TryReadUInt64(result2 + 408, out var value16) || !TryReadUInt64(result2 + 320, out var value17) || !TryReadUInt32(result2 + 376, out var value18) || !TryReadUInt64(result2, out var _) || value15 < 0 || value15 > 16)
			{
				return GameObservation.NotReady("动作快照读取失败");
			}
			if ((value14 & 4) != 0)
			{
				if (flag || value15 != (int)value9 || value16 != value10 || value17 != value8 || value18 != value6)
				{
					return GameObservation.NotReady("动作快照与当前动作不一致");
				}
				flag = true;
				ruleCount = value15;
				combatFlags = value16;
				moveHash = value17;
				num = value18;
			}
		}
		if (!flag)
		{
			return GameObservation.NotReady("没有活动动作快照");
		}
		if (!TryReadPointer(_playerGlobal, out var value20) || !TryReadPointer(value + 8, out var value21) || !TryReadPointer(value2 + 25872, out var value22) || !TryReadPointer(value3, out var value23) || !TryReadPointer(value4 + 4360, out var value24) || !TryReadUInt32(value5 + 2224, out var value25) || !TryReadPointer(value5 + 352, out var value26) || !TryReadPointer(value7 + 104, out var value27) || value20 != value || value21 != value2 || value22 != value3 || value23 != value4 || value24 != value5 || value26 != value7 || value27 != value8 || value25 != value6 || num != value6)
		{
			return GameObservation.NotReady("读取期间对象发生切换");
		}
		return new GameObservation(Ready: true, "可采样", value, value2, value4, value5, moveHash, value6, ruleCount, combatFlags, value12);
	}

	private bool TryReadPointer(ulong address, out ulong value)
	{
		return TryReadUInt64(address, out value);
	}

	private bool TryReadByte(ulong address, out byte value)
	{
		Span<byte> destination = stackalloc byte[1];
		if (!_memory.TryRead(address, destination))
		{
			value = 0;
			return false;
		}
		value = destination[0];
		return true;
	}

	private bool TryReadInt32(ulong address, out int value)
	{
		Span<byte> span = stackalloc byte[4];
		if (!_memory.TryRead(address, span))
		{
			value = 0;
			return false;
		}
		value = BinaryPrimitives.ReadInt32LittleEndian(span);
		return true;
	}

	private bool TryReadUInt32(ulong address, out uint value)
	{
		Span<byte> span = stackalloc byte[4];
		if (!_memory.TryRead(address, span))
		{
			value = 0u;
			return false;
		}
		value = BinaryPrimitives.ReadUInt32LittleEndian(span);
		return true;
	}

	private bool TryReadUInt64(ulong address, out ulong value)
	{
		Span<byte> span = stackalloc byte[8];
		if (!_memory.TryRead(address, span))
		{
			value = 0uL;
			return false;
		}
		value = BinaryPrimitives.ReadUInt64LittleEndian(span);
		return true;
	}

	private static bool TryAdd(ulong address, ulong offset, out ulong result)
	{
		result = address + offset;
		return result >= address;
	}

	private static bool IsReadablePointer(ulong address)
	{
		if (address >= 65536)
		{
			return address <= 140737488355327L;
		}
		return false;
	}

	private static bool IsReadableRange(ulong address, int size)
	{
		if (size >= 0 && IsReadablePointer(address) && TryAdd(address, (ulong)size - 1uL, out var result))
		{
			return IsReadablePointer(result);
		}
		return false;
	}

	public GameBindingObservation ReadBinding()
	{
		if (!TryReadPointer(_playerGlobal, out var value) || !IsReadablePointer(value))
		{
			return GameBindingObservation.NotReady("玩家对象未就绪");
		}
		if (!TryReadPointer(value + 8, out var value2) || !IsReadablePointer(value2))
		{
			return GameBindingObservation.NotReady("角色对象未就绪");
		}
		if (!TryReadPointer(value2 + 25872, out var value3) || !IsReadablePointer(value3))
		{
			return GameBindingObservation.NotReady("战斗系统未就绪");
		}
		if (!TryReadPointer(value3, out var value4) || !IsReadablePointer(value4))
		{
			return GameBindingObservation.NotReady("动作系统未就绪");
		}
		if (!TryReadPointer(_playerGlobal, out var value5) || !TryReadPointer(value + 8, out var value6) || !TryReadPointer(value2 + 25872, out var value7) || !TryReadPointer(value3, out var value8) || value5 != value || value6 != value2 || value7 != value3 || value8 != value4)
		{
			return GameBindingObservation.NotReady("玩家绑定读取期间对象发生切换");
		}
		return new GameBindingObservation(Ready: true, "可采样", value, value2, value4);
	}
}
