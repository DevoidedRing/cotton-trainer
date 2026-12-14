using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeInputArbitrationStatus(ulong Revision, ulong Writes, ulong Next, ulong Dropped, IReadOnlyList<NativeInputArbitrationReceipt> Receipts, ulong ReaderUnstable = 0uL);
