using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;

namespace CottonTrainer.Defense;

public static class NativeQtePatches
{
	private sealed class Stub(ulong address)
	{
		private readonly List<byte> _bytes = new List<byte>();

		public void Hex(string value)
		{
			_bytes.AddRange(Convert.FromHexString(value));
		}

		public void MovR10(ulong value)
		{
			Hex("49BA");
			_bytes.AddRange(BitConverter.GetBytes(value));
		}

		public void MovR11(ulong value)
		{
			Hex("49BB");
			_bytes.AddRange(BitConverter.GetBytes(value));
		}

		public void RipDisplacement(ulong target, int trailingBytes = 0)
		{
			_bytes.AddRange(BitConverter.GetBytes(checked((int)((long)target - (long)address - _bytes.Count - 4 - trailingBytes))));
		}

		public void Call(ulong target)
		{
			Hex("E8");
			RipDisplacement(target);
		}

		public void Jump(ulong target)
		{
			Hex("E9");
			RipDisplacement(target);
		}

		public int Jcc(byte condition)
		{
			_bytes.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[2] { 15, condition }));
			int count = _bytes.Count;
			_bytes.AddRange(new byte[4]);
			return count;
		}

		public int[] CurrentPlayer(ulong global)
		{
			MovR10(global);
			Hex("4D8B124D85D2");
			int num = Jcc(132);
			Hex("4D8B52084D85D2");
			return new int[2]
			{
				num,
				Jcc(132)
			};
		}

		public void Mark(params int[] branches)
		{
			foreach (int num in branches)
			{
				byte[] bytes = BitConverter.GetBytes(_bytes.Count - num - 4);
				for (int j = 0; j < 4; j++)
				{
					_bytes[num + j] = bytes[j];
				}
			}
		}

		public byte[] Bytes()
		{
			return _bytes.ToArray();
		}
	}

	public const uint MashCallRva = 14951453u;

	public const uint RepeatCallRva = 14952319u;

	public const uint RepeatModeRva = 14952457u;

	public const uint BranchMashCallRva = 11755507u;

	public const uint InputFunctionRva = 15216368u;

	public const uint AutoGlobalRva = 60555536u;

	public static byte[] MashCallOriginal => Convert.FromHexString("E8CE0A0400");

	public static byte[] RepeatCallOriginal => Convert.FromHexString("E86C070400");

	public static byte[] RepeatModeOriginal => Convert.FromHexString("803D00D9B70200");

	public static byte[] BranchMashOriginal => Convert.FromHexString("E8B8310000");

	public static byte[] BranchMashCallOriginal => BranchMashOriginal;

	internal static ulong ResolveCallTarget(ulong moduleBase, ulong callSite, ReadOnlySpan<byte> instruction)
	{
		if (instruction.Length != 5 || instruction[0] != 232)
		{
			throw new InvalidDataException("QTE 原生入口不是预期的 rel32 CALL");
		}
		if (callSite < moduleBase || callSite - moduleBase > uint.MaxValue)
		{
			throw new InvalidDataException("QTE 原生 CALL 不在游戏模块范围内");
		}
		checked
		{
			long num = ModulePatternScanner.DecodeRelative32((uint)(callSite - moduleBase), instruction.ToArray(), 0, 1, 5);
			if (num < 0 || num > uint.MaxValue)
			{
				throw new InvalidDataException("QTE 原生入口目标 RVA 无效");
			}
			return moduleBase + (ulong)num;
		}
	}

	public static byte[] BuildInput(ulong code, ulong data, ulong playerGlobal, ulong original)
	{
		Stub stub = new Stub(code);
		stub.Hex("4883EC3848894C24204889542428");
		stub.Call(original);
		stub.Hex("9C41524153");
		stub.MovR11(data);
		stub.Hex("F049FF430849896B184C8B5424384D895320440FB65424404D895328440FB6D04D895330");
		stub.Hex("807C24403F");
		int item = stub.Jcc(131);
		stub.Hex("4C8B54243841803A00");
		int item2 = stub.Jcc(133);
		int[] collection = stub.CurrentPlayer(playerGlobal);
		stub.Hex("4C39D5");
		int item3 = stub.Jcc(133);
		stub.Hex("84C0");
		int item4 = stub.Jcc(133);
		stub.Hex("B001F049FF4310");
		List<int> list = new List<int>();
		list.Add(item);
		list.Add(item2);
		list.Add(item3);
		list.Add(item4);
		list.AddRange(collection);
		stub.Mark(list.ToArray());
		stub.Hex("415B415A9D488D642438C3");
		return stub.Bytes();
	}

	public static byte[] BuildRepeatMode(ulong code, ulong data, ulong resume, ulong playerGlobal, ulong nativeAutoGlobal)
	{
		Stub stub = new Stub(code);
		stub.Hex("41524153");
		stub.MovR11(data);
		stub.Hex("F049FF430849896B184D8D56284D895320440FB657384D895328");
		stub.MovR10(nativeAutoGlobal);
		stub.Hex("450FB6124D895330");
		stub.Hex("807F383F");
		int item = stub.Jcc(131);
		stub.Hex("41807E2800");
		int item2 = stub.Jcc(133);
		int[] collection = stub.CurrentPlayer(playerGlobal);
		stub.Hex("4C39D5");
		int item3 = stub.Jcc(133);
		stub.Hex("F049FF431041B2014180FA00415B415A");
		stub.Jump(resume);
		List<int> list = new List<int>();
		list.Add(item);
		list.Add(item2);
		list.Add(item3);
		list.AddRange(collection);
		stub.Mark(list.ToArray());
		stub.Hex("415B415A803D");
		stub.RipDisplacement(nativeAutoGlobal, 1);
		stub.Hex("00");
		stub.Jump(resume);
		return stub.Bytes();
	}

	public static byte[] BuildBranchMash(ulong code, ulong data, ulong playerGlobal, ulong original)
	{
		Stub stub = new Stub(code);
		stub.Hex("4883EC38");
		stub.Hex("4C8B5424604C8B5C24684C895424204C895C2428");
		stub.Call(original);
		stub.Hex("9C41524153");
		stub.MovR11(data);
		stub.Hex("F049FF4308");
		stub.Hex("4989732049897B28");
		stub.Hex("440FB6D0");
		stub.Hex("4D895330");
		stub.Hex("4885F6");
		int item = stub.Jcc(132);
		stub.Hex("4C8B164D8953184D85D2");
		int item2 = stub.Jcc(132);
		int[] collection = stub.CurrentPlayer(playerGlobal);
		stub.Hex("4C3B16");
		int item3 = stub.Jcc(133);
		stub.Hex("4C8B5424404D85D2");
		int item4 = stub.Jcc(132);
		stub.Hex("4C3B5648");
		int item5 = stub.Jcc(133);
		stub.Hex("84C0");
		int item6 = stub.Jcc(133);
		stub.MovR11(data);
		stub.Hex("F049FF4310B001");
		List<int> list = new List<int>();
		list.Add(item6);
		list.Add(item);
		list.Add(item2);
		list.AddRange(collection);
		list.Add(item3);
		list.Add(item4);
		list.Add(item5);
		stub.Mark(list.ToArray());
		stub.Hex("415B415A9D488D642438C3");
		return stub.Bytes();
	}

	public static NativeQteInputStatus DecodeStatus(ReadOnlySpan<byte> data)
	{
		return new NativeQteInputStatus(BinaryPrimitives.ReadUInt64LittleEndian(data), BinaryPrimitives.ReadUInt64LittleEndian(data.Slice(8)), BinaryPrimitives.ReadUInt64LittleEndian(data.Slice(16)), BinaryPrimitives.ReadUInt64LittleEndian(data.Slice(24)), BinaryPrimitives.ReadUInt64LittleEndian(data.Slice(32)), BinaryPrimitives.ReadUInt64LittleEndian(data.Slice(40)));
	}
}
