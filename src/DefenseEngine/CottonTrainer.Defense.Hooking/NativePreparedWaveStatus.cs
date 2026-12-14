using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativePreparedWaveStatus(ulong HandleFromGo, ulong BuildMatrix, ulong Queries, ulong Candidates, ulong Misses, ulong Unavailable, ulong Promoted, ulong Retired, ulong Overflows, IReadOnlyList<NativePreparedWaveEntry> Entries);
