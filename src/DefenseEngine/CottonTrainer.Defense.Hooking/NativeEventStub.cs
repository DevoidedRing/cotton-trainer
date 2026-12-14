using System;
using System.Buffers.Binary;
using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

internal static class NativeEventStub
{
	private sealed class Writer
	{
		private readonly List<byte> _bytes = new List<byte>();

		private readonly Dictionary<string, int> _labels = new Dictionary<string, int>();

		private readonly List<(int Position, string Name)> _fixups = new List<(int, string)>();

		public void Emit(params byte[] bytes)
		{
			_bytes.AddRange(bytes);
		}

		public void MovR10(ulong value)
		{
			Emit(73, 186);
			_bytes.AddRange(BitConverter.GetBytes(value));
		}

		public void StoreRax(byte offset)
		{
			byte[] obj = new byte[4] { 73, 137, 67, 0 };
			obj[3] = offset;
			Emit(obj);
		}

		public void StoreImmediate(byte offset, uint value)
		{
			byte[] obj = new byte[4] { 73, 199, 67, 0 };
			obj[3] = offset;
			Emit(obj);
			_bytes.AddRange(BitConverter.GetBytes(value));
		}

		public void Label(string name)
		{
			_labels.Add(name, _bytes.Count);
		}

		public void Branch(byte condition, string name)
		{
			Emit(15, condition);
			_fixups.Add((_bytes.Count, name));
			Emit(default(byte), default(byte), default(byte), default(byte));
		}

		public void TailJump(ulong target)
		{
			MovR10(target);
			Emit(65, 255, 226);
		}

		public byte[] Finish()
		{
			byte[] array = _bytes.ToArray();
			foreach (var (num, key) in _fixups)
			{
				BinaryPrimitives.WriteInt32LittleEndian(array.AsSpan(num, 4), checked(_labels[key] - num - 4));
			}
			return array;
		}
	}

	public const int RingHeaderSize = 64;

	public const int SlotSize = 64;

	public const int SlotCount = 256;

	public const int RingSize = 16448;

	public static byte[] Build(ulong ring, ulong originalTarget, NativeEventKind kind)
	{
		Writer writer = new Writer();
		writer.MovR10(ring);
		writer.Emit(65, 131, 58, 0);
		writer.Branch(132, "tail");
		writer.Emit(49, 192, 65, 187, 1, 0, 0, 0);
		writer.Emit(240, 69, 15, 177, 90, 4);
		writer.Branch(133, "drop");
		writer.Emit(77, 139, 90, 8);
		writer.Emit(65, 129, 227, 255, 0, 0, 0);
		writer.Emit(73, 193, 227, 6, 77, 1, 211);
		writer.Emit(73, 131, 195, 64);
		writer.StoreImmediate(0, 0u);
		writer.StoreImmediate(8, (uint)kind);
		switch (kind)
		{
		case NativeEventKind.AttackCandidate:
			writer.Emit(72, 139, 1);
			writer.StoreRax(16);
			writer.Emit(73, 137, 83, 24);
			writer.Emit(65, 15, 182, 192);
			writer.StoreRax(32);
			writer.Emit(139, 65, 12);
			writer.StoreRax(40);
			writer.Emit(72, 139, 1, 72, 139, 64, 8);
			writer.StoreRax(48);
			break;
		case NativeEventKind.CueBegin:
			writer.Emit(73, 137, 115, 16);
			writer.Emit(72, 139, 70, 8);
			writer.StoreRax(24);
			writer.Emit(73, 137, 83, 32);
			writer.StoreImmediate(40, 0u);
			writer.StoreImmediate(48, 0u);
			break;
		case NativeEventKind.CueEnd:
			writer.Emit(73, 137, 75, 16);
			writer.Emit(72, 139, 65, 8);
			writer.StoreRax(24);
			writer.StoreImmediate(32, 0u);
			writer.StoreImmediate(40, 0u);
			writer.StoreImmediate(48, 0u);
			break;
		default:
			throw new ArgumentOutOfRangeException("kind");
		}
		writer.MovR10(2147352584uL);
		writer.Emit(65, 139, 66, 4, 65, 137, 67, 60);
		writer.Emit(65, 139, 2, 65, 137, 67, 56);
		writer.Emit(65, 139, 66, 8, 65, 59, 67, 60);
		writer.Branch(132, "timestamp_done");
		writer.StoreImmediate(56, 0u);
		writer.Label("timestamp_done");
		writer.MovR10(ring);
		writer.Emit(73, 139, 66, 8, 72, 255, 192);
		writer.StoreRax(0);
		writer.Emit(73, 137, 66, 8);
		writer.Emit(65, 199, 66, 4, 0, 0, 0, 0);
		writer.TailJump(originalTarget);
		writer.Label("drop");
		writer.Emit(240, 73, 255, 66, 16);
		writer.Label("tail");
		writer.TailJump(originalTarget);
		return writer.Finish();
	}
}
