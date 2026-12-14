using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeEarlyRollGateBudgetStatus(ulong Revision, ulong Writes, ulong Next, ulong Dropped, IReadOnlyList<NativeEarlyRollGateBudgetSnapshot> Captures, ulong ReaderUnstable = 0uL);
