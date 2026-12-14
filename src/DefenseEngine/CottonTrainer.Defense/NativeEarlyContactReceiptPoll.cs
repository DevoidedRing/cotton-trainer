using System.Collections.Generic;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense;

internal sealed record NativeEarlyContactReceiptPoll(IReadOnlyList<NativeEarlyContactReceipt> Changes, bool QualityChanged, ulong WritesSincePreviousPoll, bool CoalescedUpdatesPossible);
