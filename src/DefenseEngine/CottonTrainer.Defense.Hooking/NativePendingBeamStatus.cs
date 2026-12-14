using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativePendingBeamStatus(ulong Queries, ulong Rejected, IReadOnlyList<NativePendingBeamSample> Entries);
