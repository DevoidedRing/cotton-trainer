using System;

namespace CottonTrainer.Defense;

public interface IGameMemoryReader
{
	bool TryRead(ulong address, Span<byte> destination);
}
