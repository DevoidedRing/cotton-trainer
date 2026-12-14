using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;

namespace CottonTrainer.Defense;

public sealed class ResolvedGameAddresses
{
	private readonly IReadOnlyDictionary<string, ResolvedAddress> _byName;

	public ulong ModuleBase { get; }

	public uint ModuleSize { get; }

	public string BuildLabel { get; }

	public IReadOnlyDictionary<uint, ResolvedAddress> ByReferenceRva { get; }

	public IReadOnlyDictionary<string, ResolvedAddress> ByName => _byName;

	internal IReadOnlyList<ResolvedSignatureCheck> SignatureChecks { get; }

	internal ResolvedGameAddresses(ulong moduleBase, uint moduleSize, string buildLabel, IEnumerable<ResolvedAddress> addresses, IReadOnlyList<ResolvedSignatureCheck> signatureChecks)
	{
		if (moduleSize == 0)
		{
			throw new ArgumentOutOfRangeException("moduleSize");
		}
		ModuleBase = moduleBase;
		ModuleSize = moduleSize;
		BuildLabel = (string.IsNullOrWhiteSpace(buildLabel) ? "God of War Ragnarok (metadata unavailable)" : buildLabel);
		SignatureChecks = signatureChecks;
		Dictionary<string, ResolvedAddress> dictionary = new Dictionary<string, ResolvedAddress>(StringComparer.OrdinalIgnoreCase);
		Dictionary<uint, ResolvedAddress> dictionary2 = new Dictionary<uint, ResolvedAddress>();
		foreach (ResolvedAddress address in addresses)
		{
			if (address.CurrentRva >= moduleSize || address.Address != checked(moduleBase + address.CurrentRva))
			{
				throw new InvalidDataException($"解析地址超出游戏映像范围：{address.Name} RVA 0x{address.CurrentRva:X}");
			}
			if (!dictionary.TryAdd(address.Name, address))
			{
				throw new InvalidDataException("游戏地址符号重名：" + address.Name);
			}
			if (dictionary2.TryGetValue(address.ReferenceRva, out var value))
			{
				if (value.CurrentRva != address.CurrentRva)
				{
					throw new InvalidDataException($"参考 RVA 0x{address.ReferenceRva:X} 得到冲突映射：{value.Name}/{address.Name}");
				}
			}
			else
			{
				dictionary2.Add(address.ReferenceRva, address);
			}
		}
		if (dictionary.Count == 0)
		{
			throw new InvalidDataException("游戏地址映射为空");
		}
		_byName = new ReadOnlyDictionary<string, ResolvedAddress>(dictionary);
		ByReferenceRva = new ReadOnlyDictionary<uint, ResolvedAddress>(dictionary2);
	}

	public uint ResolveRva(uint referenceRva)
	{
		if (!TryGet(referenceRva, out ResolvedAddress address))
		{
			throw new KeyNotFoundException($"游戏地址映射缺少参考 RVA 0x{referenceRva:X}");
		}
		return address.CurrentRva;
	}

	public ulong ResolveAddress(uint referenceRva)
	{
		return checked(ModuleBase + ResolveRva(referenceRva));
	}

	public ulong AddressOf(string name)
	{
		if (!TryGet(name, out ResolvedAddress address))
		{
			throw new KeyNotFoundException("游戏地址映射缺少符号 " + name);
		}
		return address.Address;
	}

	public bool TryGet(uint referenceRva, out ResolvedAddress address)
	{
		return ByReferenceRva.TryGetValue(referenceRva, out address);
	}

	public bool TryGet(string name, out ResolvedAddress address)
	{
		return _byName.TryGetValue(name, out address);
	}

	public void ValidateMemory(IGameMemoryReader memory)
	{
		ArgumentNullException.ThrowIfNull(memory, "memory");
		foreach (ResolvedSignatureCheck signatureCheck in SignatureChecks)
		{
			byte[] array = new byte[signatureCheck.Pattern.Length];
			if (!memory.TryRead(checked(ModuleBase + signatureCheck.MatchRva), array) || !signatureCheck.Matches(array))
			{
				throw new InvalidDataException($"运行中的游戏指令特征不匹配：{signatureCheck.Name}，RVA 0x{signatureCheck.MatchRva:X}");
			}
		}
	}
}
