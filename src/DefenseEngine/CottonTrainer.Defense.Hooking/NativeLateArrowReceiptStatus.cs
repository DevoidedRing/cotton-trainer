using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeLateArrowReceiptStatus(ulong RevisionBefore, ulong RevisionAfter, ulong Writes, ulong Next, ulong Dropped, IReadOnlyList<NativeLateArrowReceipt> Receipts, ulong UnstableSlots, ulong MalformedSlots)
{
	public bool NotificationChangedDuringRead => RevisionBefore != RevisionAfter;

	public bool HasUnknownReadState
	{
		get
		{
			if (!NotificationChangedDuringRead && UnstableSlots == 0L)
			{
				return MalformedSlots != 0;
			}
			return true;
		}
	}
}
