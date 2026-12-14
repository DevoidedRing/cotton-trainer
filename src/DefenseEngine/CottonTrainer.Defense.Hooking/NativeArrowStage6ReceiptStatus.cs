using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeArrowStage6ReceiptStatus(ulong RevisionBefore, ulong RevisionAfter, ulong Writes, ulong Next, ulong Dropped, IReadOnlyList<NativeArrowStage6Receipt> Receipts, ulong UnstableSlots, ulong MalformedSlots)
{
	public bool NotificationChangedDuringRead => RevisionBefore != RevisionAfter;
}
