using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeWaveAttributionStatus(ulong Queries, ulong Qualified, ulong Changed, ulong Rejected, IReadOnlyList<NativeWaveAttributionSourceStatus> Sources);
