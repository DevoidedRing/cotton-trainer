using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeExecutionTraceClockData(ulong Timer, float? Delta, float? Normalized, float? Queued, uint StateFlags, ulong Pending, ulong Submitted, IReadOnlyList<ulong> TimerRaw);
