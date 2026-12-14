using System;
using System.Buffers.Binary;
using System.Collections.Generic;

namespace CottonTrainer.Defense;

public static class NativeQteScopePatches
{
	private sealed class Code(ulong address)
	{
		private readonly List<byte> _bytes = new List<byte>();

		public void Hex(string value)
		{
			_bytes.AddRange(Convert.FromHexString(value));
		}

		public void Q(ulong value)
		{
			_bytes.AddRange(BitConverter.GetBytes(value));
		}

		public void MovRcx(ulong value)
		{
			Hex("48B9");
			Q(value);
		}

		public void CallAbsolute(ulong target)
		{
			Hex("48B8");
			Q(target);
			Hex("FFD0");
		}

		public void CallRelative(ulong target)
		{
			Hex("E8");
			Relative(target);
		}

		public void Jump(ulong target)
		{
			Hex("E9");
			Relative(target);
		}

		private void Relative(ulong target)
		{
			_bytes.AddRange(BitConverter.GetBytes(checked((int)((long)target - (long)address - _bytes.Count - 4))));
		}

		private int Branch(byte condition)
		{
			_bytes.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[2] { 15, condition }));
			int count = _bytes.Count;
			_bytes.AddRange(new byte[4]);
			return count;
		}

		public int Je()
		{
			return Branch(132);
		}

		public int Jne()
		{
			return Branch(133);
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

		public void SaveXmm()
		{
			Xmm(load: false);
		}

		public void RestoreXmm()
		{
			Xmm(load: true);
		}

		private void Xmm(bool load)
		{
			for (int i = 0; i < 6; i++)
			{
				List<byte> bytes = _bytes;
				byte[] obj = new byte[5] { 243, 15, 0, 0, 36 };
				obj[2] = (byte)(load ? 111 : 127);
				obj[3] = (byte)(132 + 8 * i);
				bytes.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(obj));
				_bytes.AddRange(BitConverter.GetBytes(64 + 16 * i));
			}
		}

		public byte[] Bytes()
		{
			return _bytes.ToArray();
		}
	}

	public const uint ObserveRva = 11696848u;

	public const uint MatchCallRva = 11753233u;

	public const uint ResetRva = 11693456u;

	public const uint ExecuteTargetFilterReferenceRva = 14082080u;

	public const ulong ExecuteTargetStunOffset = 38212uL;

	public const int StateSize = 336;

	public static byte[] ObserveOriginal => Convert.FromHexString("48895C2410");

	public static byte[] MatchCallOriginal => Convert.FromHexString("E86AF0FFFF");

	public static byte[] ResetOriginal => Convert.FromHexString("48895C2408");

	public static NativeQteScopeStatus DecodeStatus(ReadOnlySpan<byte> data)
	{
		int num = 0;
		if (Read(data, 216) == Read(data, 224))
		{
			for (int i = 0; i < 4; i++)
			{
				if (BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(100 + 32 * i)) != 0)
				{
					num++;
				}
			}
		}
		return new NativeQteScopeStatus(Read(data, 0), Read(data, 8), Read(data, 16), Read(data, 24), Read(data, 32), Read(data, 40), Read(data, 48), Read(data, 56), Read(data, 64), Read(data, 72), num, ReadOptional(data, 272), ReadOptional(data, 280));
	}

	private static ulong Read(ReadOnlySpan<byte> data, int offset)
	{
		return BinaryPrimitives.ReadUInt64LittleEndian(data.Slice(offset));
	}

	private static ulong ReadOptional(ReadOnlySpan<byte> data, int offset)
	{
		if (data.Length < offset + 8)
		{
			return 0uL;
		}
		return Read(data, offset);
	}

	public static byte[] InitialState(ulong moduleBase)
	{
		byte[] data = new byte[336];
		BitConverter.GetBytes(1f).CopyTo(data, 0);
		Put(288, 1uL);
		Put(8, moduleBase);
		Put(16, moduleBase + 96019504);
		Put(24, moduleBase + 11561904);
		Put(32, moduleBase + 11744608);
		Put(40, moduleBase + 100473376);
		Put(256, moduleBase + 11743904);
		return data;
		void Put(int offset, ulong value)
		{
			BinaryPrimitives.WriteUInt64LittleEndian(data.AsSpan(offset), value);
		}
	}

	public static byte[] InitialState(ResolvedGameAddresses addresses)
	{
		ArgumentNullException.ThrowIfNull(addresses, "addresses");
		byte[] data = new byte[336];
		BitConverter.GetBytes(1f).CopyTo(data, 0);
		Put(288, 1uL);
		Put(8, addresses.ModuleBase);
		Put(16, addresses.ResolveAddress(96019504u));
		Put(24, addresses.ResolveAddress(11561904u));
		Put(32, addresses.ResolveAddress(11744608u));
		Put(40, addresses.ResolveAddress(100473376u));
		Put(256, addresses.ResolveAddress(11743904u));
		return data;
		void Put(int offset, ulong value)
		{
			BinaryPrimitives.WriteUInt64LittleEndian(data.AsSpan(offset), value);
		}
	}

	public static byte[] BuildObserve(ulong code, ulong state, ulong resume, ulong observer)
	{
		Code code2 = new Code(code);
		code2.Hex("9C50515241504151415241534881ECA8000000");
		code2.SaveXmm();
		code2.Hex("488B8424B80000004889442420");
		code2.MovRcx(state);
		code2.Hex("488B9424D00000004C8B8424C8000000448B8C24C0000000");
		code2.CallAbsolute(observer);
		code2.RestoreXmm();
		code2.Hex("488DA424A8000000415B415A415941585A59589D");
		code2.Hex(Convert.ToHexString(ObserveOriginal));
		code2.Jump(resume);
		return code2.Bytes();
	}

	public static byte[] BuildMatch(ulong code, ulong state, ulong original, ulong matcher)
	{
		Code code2 = new Code(code);
		code2.Hex("4883EC28");
		code2.CallRelative(original);
		code2.Hex("9C50515241504151415241534881ECA0000000");
		code2.SaveXmm();
		code2.Hex("80BC24D000000000");
		int num = code2.Jne();
		code2.MovRcx(state);
		code2.Hex("4889F24989E84189D9");
		code2.CallAbsolute(matcher);
		code2.Hex("84C0");
		int num2 = code2.Je();
		code2.Hex("C68424D000000001");
		code2.Mark(num, num2);
		code2.RestoreXmm();
		code2.Hex("488DA424A0000000415B415A415941585A59589D488D642428C3");
		return code2.Bytes();
	}

	public static byte[] BuildReset(ulong code, ulong state, ulong resume)
	{
		Code code2 = new Code(code);
		code2.Hex("9C415249BA");
		code2.Q(state);
		code2.Hex("F049FF8208010000F049FF4240415A9D");
		code2.Hex(Convert.ToHexString(ResetOriginal));
		code2.Jump(resume);
		return code2.Bytes();
	}
}
