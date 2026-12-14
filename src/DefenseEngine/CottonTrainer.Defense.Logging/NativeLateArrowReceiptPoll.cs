using System.Collections.Generic;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense.Logging;

internal sealed record NativeLateArrowReceiptPoll(IReadOnlyList<NativeLateArrowReceipt> Changes, IReadOnlyList<NativeLateArrowLostRange> LostRanges, IReadOnlyList<NativeLateArrowUnknownRange> UnknownRanges, IReadOnlyList<NativeLateArrowOverwrittenRange> OverwrittenRanges, bool QualityChanged, bool RingReset, bool InitialSnapshot, ulong UnknownDroppedDelta);
