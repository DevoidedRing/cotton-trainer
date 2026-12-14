using System.Collections.Generic;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense.Logging;

internal sealed record NativeInputArbitrationPoll(IReadOnlyList<NativeInputArbitrationReceipt> Changes, bool QualityChanged, ulong WritesSincePreviousPoll, bool CoalescedUpdatesPossible, ulong ReaderLostBeforePoll);
