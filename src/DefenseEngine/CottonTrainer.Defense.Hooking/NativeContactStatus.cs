using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeContactStatus(ulong Calls, ulong Queries, ulong Unavailable, IReadOnlyList<NativeContactEntry> Entries);
