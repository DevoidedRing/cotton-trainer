using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeExecutionTraceStatus(ulong Captured, ulong ReadThrough, ulong Dropped, ulong Lost, ulong ReadErrors, IReadOnlyList<NativeExecutionTraceEvent> Events);
