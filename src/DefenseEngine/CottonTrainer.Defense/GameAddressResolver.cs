using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.Json;

namespace CottonTrainer.Defense;

internal static class GameAddressResolver
{
	private sealed record SignatureBook(int SchemaVersion, List<SignatureSymbol>? Symbols);

	private sealed record SignatureSymbol(string Name, string ReferenceRva, string Section, string Kind, string Pattern, string Mask, int MatchOffset, SignatureDecoder? Decoder, SignatureVerify? Verify, bool Optional = false);

	private sealed record SignatureDecoder(string Kind, int InstructionOffset, int DisplacementOffset, int InstructionLength);

	private sealed record SignatureVerify(string Pattern, string Mask, int Offset = 0);

	private sealed record SectionBytes(string Name, uint Rva, bool Executable, byte[] RawBytes);

	private sealed record MatchResult(SectionBytes Section, uint MatchRva, byte[] Bytes);

	private sealed record ParsedPattern(byte[] Bytes, string Mask);

	private sealed class SignatureUnavailableException : Exception
	{
		public SignatureUnavailableException(string message)
			: base(message)
		{
		}
	}

	private const string ResourceSuffix = "Resources.game-address-signatures.json";

	private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
	{
		PropertyNameCaseInsensitive = true
	};

	public static ResolvedGameAddresses ResolveFile(string path, ulong moduleBase = 0uL)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(path, "path");
		FileStream stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);
		try
		{
			using PEReader pEReader = new PEReader(stream);
			PEHeaders pEHeaders = pEReader.PEHeaders;
			PEHeader pEHeader = pEHeaders.PEHeader;
			if (pEHeaders.CoffHeader.Machine != Machine.Amd64 || pEHeader == null || pEHeader.Magic != PEMagic.PE32Plus || pEHeader.SizeOfImage <= 0)
			{
				throw new InvalidDataException("游戏映像不是可解析的 x64 PE32+ 文件");
			}
			SignatureBook signatureBook = ReadBook();
			if (signatureBook.SchemaVersion != 1 || signatureBook.Symbols == null || signatureBook.Symbols.Count == 0)
			{
				throw new InvalidDataException("游戏地址签名资源为空或版本不支持");
			}
			SectionBytes[] sections = pEReader.PEHeaders.SectionHeaders.Select((SectionHeader section) => ReadFileSection(stream, section)).ToArray();
			string buildLabel = ReadDiagnosticFileLabel(path);
			return ResolveImage(signatureBook, sections, checked((uint)pEHeader.SizeOfImage), moduleBase, buildLabel);
		}
		finally
		{
			if (stream != null)
			{
				((IDisposable)stream).Dispose();
			}
		}
	}

	public static ResolvedGameAddresses ResolveMemory(IGameMemoryReader memory, ulong moduleBase, uint moduleSizeHint, string buildLabel)
	{
		ArgumentNullException.ThrowIfNull(memory, "memory");
		if (moduleBase < 65536 || moduleSizeHint < 4096 || moduleBase > (ulong)(140737488289791L - (long)moduleSizeHint))
		{
			throw new InvalidDataException("运行中游戏模块范围无效");
		}
		byte[] array = Read(memory, moduleBase, 64, "DOS header");
		if (array[0] != 77 || array[1] != 90)
		{
			throw new InvalidDataException("运行中游戏 DOS header 不匹配");
		}
		uint num = BinaryPrimitives.ReadUInt32LittleEndian(array.AsSpan(60, 4));
		if (num < 64 || num > moduleSizeHint - 24)
		{
			throw new InvalidDataException("运行中游戏 PE header 偏移无效");
		}
		ushort num3;
		uint num5;
		ulong address2;
		checked
		{
			byte[] array2 = Read(memory, moduleBase + num, 24, "PE/COFF header");
			if (!((ReadOnlySpan<byte>)array2.AsSpan(0, 4)).SequenceEqual((ReadOnlySpan<byte>)new byte[4] { 80, 69, 0, 0 }))
			{
				throw new InvalidDataException("运行中游戏 PE 签名无效");
			}
			ushort num2 = BinaryPrimitives.ReadUInt16LittleEndian(array2.AsSpan(4, 2));
			num3 = BinaryPrimitives.ReadUInt16LittleEndian(array2.AsSpan(6, 2));
			ushort num4 = BinaryPrimitives.ReadUInt16LittleEndian(array2.AsSpan(20, 2));
			bool flag = num2 != 34404;
			if (!flag)
			{
				bool flag2 = ((num3 > 96 || num3 == 0) ? true : false);
				flag = flag2;
			}
			if (flag || num4 < 112)
			{
				throw new InvalidDataException("运行中游戏不是支持的 x64 PE32+ 模块");
			}
			ulong address = moduleBase + num + 24;
			byte[] array3 = Read(memory, address, num4, "optional header");
			if (BinaryPrimitives.ReadUInt16LittleEndian(array3) != 523)
			{
				throw new InvalidDataException("运行中游戏 PE32+ optional header 无效");
			}
			num5 = BinaryPrimitives.ReadUInt32LittleEndian(array3.AsSpan(56, 4));
			if (num5 < 4096 || moduleBase > unchecked((ulong)(140737488289791L - (long)num5)))
			{
				throw new InvalidDataException("运行中游戏 SizeOfImage 超出当前模块范围");
			}
			address2 = moduleBase + num + 24 + num4;
		}
		byte[] array4 = Read(memory, address2, num3 * 40, "section table");
		List<SectionBytes> list = new List<SectionBytes>(num3);
		for (int i = 0; i < num3; i++)
		{
			Span<byte> span = array4.AsSpan(i * 40, 40);
			int num6 = ((ReadOnlySpan<byte>)span.Slice(0, 8)).IndexOf((byte)0);
			string text = Encoding.ASCII.GetString(span.Slice(0, (num6 < 0) ? 8 : num6));
			uint val = BinaryPrimitives.ReadUInt32LittleEndian(span.Slice(8, 4));
			uint num7 = BinaryPrimitives.ReadUInt32LittleEndian(span.Slice(12, 4));
			uint val2 = BinaryPrimitives.ReadUInt32LittleEndian(span.Slice(16, 4));
			uint num8 = BinaryPrimitives.ReadUInt32LittleEndian(span.Slice(36, 4));
			if (num7 < num5)
			{
				uint num9 = Math.Min(Math.Max(val, val2), num5 - num7);
				if (num9 != 0 && num9 <= int.MaxValue)
				{
					byte[] rawBytes = checked(Read(memory, moduleBase + num7, (int)num9, "section " + text));
					list.Add(new SectionBytes(text, num7, (num8 & 0x20000000) != 0, rawBytes));
				}
			}
		}
		return ResolveImage(ReadBook(), list.ToArray(), num5, moduleBase, buildLabel);
	}

	public static readonly System.Collections.Concurrent.ConcurrentBag<string> Skipped = new System.Collections.Concurrent.ConcurrentBag<string>();
	private static bool Skippable(string name) => name.StartsWith("ConvenienceFeatures.", StringComparison.Ordinal);

	private static ResolvedGameAddresses ResolveImage(SignatureBook book, IReadOnlyList<SectionBytes> sections, uint imageSize, ulong moduleBase, string buildLabel)
	{
		if (book.SchemaVersion != 1 || book.Symbols == null || book.Symbols.Count == 0)
		{
			throw new InvalidDataException("游戏地址签名资源为空或版本不支持");
		}
		List<ResolvedAddress> list = new List<ResolvedAddress>(book.Symbols.Count);
		List<ResolvedSignatureCheck> list2 = new List<ResolvedSignatureCheck>(book.Symbols.Count);
		foreach (SignatureSymbol symbol in book.Symbols)
		{
			(byte[], string) tuple = ParsePattern(symbol.Pattern, symbol.Mask, symbol.Name);
			ValidateSymbolMetadata(symbol, tuple.Item1.Length);
			SectionBytes[] sections2 = sections.Where(delegate(SectionBytes section)
			{
				string section2 = symbol.Section;
				if (section2 == "executable")
				{
					return section.Executable;
				}
				if (!(section2 == "any"))
				{
					throw new InvalidDataException(symbol.Name + " 使用未知 section selector " + symbol.Section);
				}
				return true;
			}).ToArray();
			MatchResult matchResult;
			uint symbolRva;
			try
			{
				matchResult = FindUnique(symbol, tuple.Item1, symbol.Mask, sections2);
				symbolRva = ResolveSymbolRva(symbol, matchResult.MatchRva, matchResult.Bytes);
			}
			catch (SignatureUnavailableException ex0) when (symbol.Optional || Skippable(symbol.Name))
			{
				if (!symbol.Optional) Skipped.Add(symbol.Name + ": " + ex0.Message);
				continue;
			}
			catch (SignatureUnavailableException ex2)
			{
				throw new InvalidDataException(ex2.Message, ex2);
			}
			if (symbolRva >= imageSize)
			{
				if (!symbol.Optional)
				{
					throw new InvalidDataException($"{symbol.Name} 解析结果超出 PE 映像：RVA 0x{symbolRva:X}");
				}
				continue;
			}
			SectionBytes sectionBytes = sections.SingleOrDefault((SectionBytes section) => symbolRva >= section.Rva && symbolRva - section.Rva < section.RawBytes.Length);
			if ((object)sectionBytes == null)
			{
				if (!symbol.Optional)
				{
					throw new InvalidDataException($"{symbol.Name} 的目标不位于当前 PE 节内：RVA 0x{symbolRva:X}");
				}
				continue;
			}
			string kind = symbol.Kind;
			bool flag = ((kind == "code" || kind == "site") ? true : false);
			if (flag && !sectionBytes.Executable)
			{
				if (!symbol.Optional)
				{
					throw new InvalidDataException(symbol.Name + " 的代码目标不在可执行节内");
				}
				continue;
			}
			if ((object)symbol.Verify != null)
			{
				(byte[], string) tuple2 = ParsePattern(symbol.Verify.Pattern, symbol.Verify.Mask, symbol.Name + ".verify");
				uint matchRva;
				try
				{
					matchRva = VerifyAt(symbol, symbolRva, sections, new ParsedPattern(tuple2.Item1, tuple2.Item2));
				}
				catch (SignatureUnavailableException) when (symbol.Optional)
				{
					continue;
				}
				catch (SignatureUnavailableException ex4)
				{
					throw new InvalidDataException(ex4.Message, ex4);
				}
				list2.Add(new ResolvedSignatureCheck(symbol.Name + ".verify", matchRva, tuple2.Item1, tuple2.Item2));
			}
			list.Add(new ResolvedAddress(symbol.Name, ParseRva(symbol.ReferenceRva, symbol.Name), symbolRva, checked(moduleBase + symbolRva), sectionBytes.Name, symbol.Kind));
			list2.Add(new ResolvedSignatureCheck(symbol.Name, matchResult.MatchRva, tuple.Item1, symbol.Mask));
		}
		return new ResolvedGameAddresses(moduleBase, imageSize, buildLabel, list, list2);
	}

	internal static ResolvedGameAddresses ResolveFixture(string signatureBookJson, IReadOnlyList<(string Name, uint Rva, bool Executable, byte[] Bytes)> sections, uint imageSize = 16384u, ulong moduleBase = 5368709120uL)
	{
		SignatureBook? book = JsonSerializer.Deserialize<SignatureBook>(signatureBookJson, JsonOptions) ?? throw new InvalidDataException("Fixture signature book is invalid");
		SectionBytes[] sections2 = sections.Select<(string, uint, bool, byte[]), SectionBytes>(((string Name, uint Rva, bool Executable, byte[] Bytes) section) => new SectionBytes(section.Name, section.Rva, section.Executable, section.Bytes)).ToArray();
		return ResolveImage(book, sections2, imageSize, moduleBase, "resolver fixture");
	}

	private static string ReadDiagnosticFileLabel(string path)
	{
		try
		{
			FileVersionInfo versionInfo = FileVersionInfo.GetVersionInfo(path);
			string text = string.Join(" · ", new string[2] { versionInfo.ProductVersion, versionInfo.ProductName }.Where((string value) => !string.IsNullOrWhiteSpace(value)));
			return string.IsNullOrWhiteSpace(text) ? Path.GetFileName(path) : text;
		}
		catch
		{
			return Path.GetFileName(path);
		}
	}

	private static byte[] Read(IGameMemoryReader memory, ulong address, int length, string label)
	{
		if (length <= 0)
		{
			throw new InvalidDataException(label + " 长度无效");
		}
		byte[] array = new byte[length];
		if (!memory.TryRead(address, array))
		{
			throw new InvalidDataException("无法读取运行中游戏 " + label);
		}
		return array;
	}

	private static SectionBytes ReadFileSection(Stream stream, SectionHeader section)
	{
		if (section.SizeOfRawData < 0 || (long)section.PointerToRawData + (long)section.SizeOfRawData > stream.Length)
		{
			throw new InvalidDataException("PE section " + section.Name + " 原始范围超出文件");
		}
		byte[] array = new byte[Math.Max(section.VirtualSize, section.SizeOfRawData)];
		byte[] array2 = new byte[section.SizeOfRawData];
		stream.Position = section.PointerToRawData;
		stream.ReadExactly(array2);
		array2.CopyTo(array, 0);
		return new SectionBytes(section.Name, checked((uint)section.VirtualAddress), section.Name.StartsWith(".text", StringComparison.OrdinalIgnoreCase) || section.Name.StartsWith(".code", StringComparison.OrdinalIgnoreCase), array);
	}

	private static SignatureBook ReadBook()
	{
		Assembly assembly = typeof(GameAddressResolver).Assembly;
		string name = assembly.GetManifestResourceNames().SingleOrDefault((string resource) => resource.EndsWith("Resources.game-address-signatures.json", StringComparison.OrdinalIgnoreCase)) ?? throw new InvalidDataException("缺少内嵌地址签名资源 Resources.game-address-signatures.json");
		using Stream utf8Json = assembly.GetManifestResourceStream(name) ?? throw new InvalidDataException("无法读取内嵌游戏地址签名资源");
		return JsonSerializer.Deserialize<SignatureBook>(utf8Json, JsonOptions) ?? throw new InvalidDataException("游戏地址签名 JSON 无法解析");
	}

	private static MatchResult FindUnique(SignatureSymbol symbol, byte[] pattern, string mask, IReadOnlyList<SectionBytes> sections)
	{
		if (sections.Count == 0)
		{
			throw new SignatureUnavailableException(symbol.Name + " 没有可扫描 PE 节");
		}
		(int Offset, byte[] Bytes) tuple = FindAnchor(pattern, mask, symbol.Name);
		int item = tuple.Offset;
		byte[] item2 = tuple.Bytes;
		List<MatchResult> list = new List<MatchResult>(2);
		foreach (SectionBytes section in sections)
		{
			foreach (int item3 in ModulePatternScanner.FindOffsets(section.RawBytes, pattern, mask, item, item2))
			{
				uint matchRva = checked(section.Rva + (uint)item3);
				list.Add(new MatchResult(section, matchRva, section.RawBytes.AsMemory(item3, pattern.Length).ToArray()));
				if (list.Count > 1)
				{
					throw new SignatureUnavailableException($"{symbol.Name} 签名出现多处匹配，拒绝选择（提示 RVA 0x{ParseRva(symbol.ReferenceRva, symbol.Name):X}）");
				}
			}
		}
		if (list.Count != 1)
		{
			throw new SignatureUnavailableException($"{symbol.Name} 签名无匹配（提示 RVA 0x{ParseRva(symbol.ReferenceRva, symbol.Name):X}）");
		}
		return list[0];
	}

	private static uint ResolveSymbolRva(SignatureSymbol symbol, uint matchRva, byte[] matchedBytes)
	{
		SignatureDecoder signatureDecoder = symbol.Decoder ?? throw new InvalidDataException(symbol.Name + " 缺少目标解码规则");
		long num;
		switch (signatureDecoder.Kind)
		{
		case "match":
			num = checked(matchRva + symbol.MatchOffset);
			break;
		case "rel32":
		case "ripRelative32":
			num = DecodeRelative32(symbol, matchRva, matchedBytes, signatureDecoder);
			break;
		default:
			throw new InvalidDataException(symbol.Name + " 使用未知解码器 " + signatureDecoder.Kind);
		}
		long num2 = num;
		if (num2 < 0 || num2 > uint.MaxValue)
		{
			throw new SignatureUnavailableException(symbol.Name + " 目标 RVA 越界");
		}
		return (uint)num2;
	}

	private static void ValidateSymbolMetadata(SignatureSymbol symbol, int patternLength)
	{
		ParseRva(symbol.ReferenceRva, symbol.Name);
		if ((object)symbol.Decoder == null)
		{
			throw new InvalidDataException(symbol.Name + " 缺少目标解码规则");
		}
		bool flag;
		switch (symbol.Decoder.Kind)
		{
		case "match":
		case "rel32":
		case "ripRelative32":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag)
		{
			throw new InvalidDataException(symbol.Name + " 使用未知解码器 " + symbol.Decoder.Kind);
		}
		if (symbol.Decoder.Kind == "match" && (symbol.MatchOffset < 0 || symbol.MatchOffset >= patternLength))
		{
			throw new InvalidDataException(symbol.Name + " matchOffset 超出签名");
		}
		string kind = symbol.Decoder.Kind;
		if ((kind == "rel32" || kind == "ripRelative32") ? true : false)
		{
			int instructionOffset = symbol.Decoder.InstructionOffset;
			long num = (long)instructionOffset + (long)symbol.Decoder.DisplacementOffset;
			long num2 = (long)instructionOffset + (long)symbol.Decoder.InstructionLength;
			if (instructionOffset < 0 || symbol.Decoder.DisplacementOffset < 0 || symbol.Decoder.InstructionLength < 4 || num < instructionOffset || num + 4 > patternLength || num2 > patternLength)
			{
				throw new InvalidDataException(symbol.Name + " 的相对目标解码范围无效");
			}
		}
		if ((object)symbol.Verify != null)
		{
			ParsePattern(symbol.Verify.Pattern, symbol.Verify.Mask, symbol.Name + ".verify");
		}
	}

	private static long DecodeRelative32(SignatureSymbol symbol, uint matchRva, byte[] bytes, SignatureDecoder decoder)
	{
		int instructionOffset = decoder.InstructionOffset;
		int num = checked(instructionOffset + decoder.DisplacementOffset);
		int instructionLength = decoder.InstructionLength;
		if (instructionOffset < 0 || num < instructionOffset || instructionLength < 4 || num + 4 > bytes.Length || instructionOffset + instructionLength > bytes.Length)
		{
			throw new InvalidDataException(symbol.Name + " 的相对目标解码范围无效");
		}
		return ModulePatternScanner.DecodeRelative32(matchRva, bytes, instructionOffset, decoder.DisplacementOffset, instructionLength);
	}

	private static uint VerifyAt(SignatureSymbol symbol, uint symbolRva, IReadOnlyList<SectionBytes> sections, ParsedPattern verify)
	{
		int offset = symbol.Verify.Offset;
		long verifyRva = checked(symbolRva + offset);
		if (verifyRva < 0 || verifyRva > uint.MaxValue)
		{
			throw new InvalidDataException(symbol.Name + " verify RVA 越界");
		}
		SectionBytes sectionBytes = sections.SingleOrDefault((SectionBytes candidate) => verifyRva >= candidate.Rva && verifyRva - candidate.Rva <= candidate.RawBytes.Length - verify.Bytes.Length);
		checked
		{
			if ((object)sectionBytes == null || !Matches(sectionBytes.RawBytes.AsSpan((int)(verifyRva - sectionBytes.Rva), verify.Bytes.Length), verify.Bytes, verify.Mask))
			{
				throw new SignatureUnavailableException(symbol.Name + " 的函数/布局验证字节不匹配");
			}
			return (uint)verifyRva;
		}
	}

	private static (int Offset, byte[] Bytes) FindAnchor(byte[] pattern, string mask, string name)
	{
		int num = -1;
		int num2 = 0;
		int i = 0;
		while (i < mask.Length)
		{
			for (; i < mask.Length && mask[i] != 'x'; i++)
			{
			}
			int j;
			for (j = i; j < mask.Length && mask[j] == 'x'; j++)
			{
			}
			if (j - i > num2)
			{
				num = i;
				num2 = j - i;
			}
			i = j + 1;
		}
		if (num2 < 3)
		{
			throw new InvalidDataException(name + " 签名缺少至少3字节连续精确锚点");
		}
		return (Offset: num, Bytes: pattern.AsSpan(num, 3).ToArray());
	}

	private static (byte[] Bytes, string Mask) ParsePattern(string patternText, string mask, string name)
	{
		if (string.IsNullOrWhiteSpace(patternText) || patternText.Length % 2 != 0 || mask.Length != patternText.Length / 2)
		{
			throw new InvalidDataException(name + " 签名 pattern/mask 长度不一致");
		}
		byte[] item;
		try
		{
			item = Convert.FromHexString(patternText);
		}
		catch (FormatException innerException)
		{
			throw new InvalidDataException(name + " pattern 不是合法十六进制", innerException);
		}
		if (mask.Any(delegate(char character)
		{
			bool flag = ((character == '?' || character == 'x') ? true : false);
			return !flag;
		}))
		{
			throw new InvalidDataException(name + " mask 只接受 x 和 ?");
		}
		return (Bytes: item, Mask: mask);
	}

	internal static bool Matches(ReadOnlySpan<byte> data, ReadOnlySpan<byte> pattern, string mask)
	{
		if (data.Length != pattern.Length)
		{
			return false;
		}
		for (int i = 0; i < data.Length; i++)
		{
			if (mask[i] == 'x' && data[i] != pattern[i])
			{
				return false;
			}
		}
		return true;
	}

	private static uint ParseRva(string value, string name)
	{
		if (!uint.TryParse(value.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? value.Substring(2) : value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var result))
		{
			throw new InvalidDataException(name + " referenceRva 非法：" + value);
		}
		return result;
	}
}
