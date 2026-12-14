using System.Collections.Generic;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense.Logging;

internal sealed record NativeArrowStage6ReceiptPoll(IReadOnlyList<NativeArrowStage6Receipt> Changes, IReadOnlyList<NativeArrowStage6LostRange> LostRanges, bool QualityChanged, bool RingReset, ulong PendingAttemptsInvalidatedByReset, ulong ManagedPendingEvictions);
