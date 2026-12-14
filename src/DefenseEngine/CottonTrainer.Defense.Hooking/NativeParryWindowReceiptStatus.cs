using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeParryWindowReceiptStatus(bool Bound, ulong PublishedWrites, uint NextSlot, ulong NativeOverwritten, ulong ReadSequence, IReadOnlyList<NativeParryWindowReceipt> Records, ulong ReaderOverwritten, bool ReadUnstable = false, ulong Malformed = 0uL);
