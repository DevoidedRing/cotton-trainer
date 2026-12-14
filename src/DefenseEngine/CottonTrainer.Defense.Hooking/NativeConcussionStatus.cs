using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeConcussionStatus(ulong Scans, ulong Observed, ulong Queries, ulong Candidates, ulong Unsupported, ulong Dropped, ulong NextSequence, IReadOnlyList<NativeConcussionOrigin> Origins);
