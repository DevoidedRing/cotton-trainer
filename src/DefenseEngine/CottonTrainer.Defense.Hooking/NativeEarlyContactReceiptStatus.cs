using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeEarlyContactReceiptStatus(uint Revision, uint NextSlot, ulong Writes, ulong Overwrites, ulong Dropped, ulong Unknown, ulong NextGeneration, IReadOnlyList<NativeEarlyContactReceipt> Entries, ulong ReaderUnstable = 0uL, uint UnstableEntries = 0u)
{
	public bool PossibleObservationLoss => Dropped != 0;
}
