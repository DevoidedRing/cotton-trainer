using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeProtectionSnapshot(ulong Calls, ulong InputSkips, ulong Changes, IReadOnlyList<NativeProtectionDecision> Decisions);
