using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeDynamicPhysicalStatus(bool Bound, ulong Calls, ulong Candidates, ulong Unavailable, ulong Retired, ulong Overflow, ulong Queries, IReadOnlyList<NativeUnframedSourceStatus>? Sources = null);
