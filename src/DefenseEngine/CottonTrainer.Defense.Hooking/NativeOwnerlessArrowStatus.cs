using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeOwnerlessArrowStatus(ulong NextGeneration, ulong Updates, ulong Retired, ulong Unavailable, IReadOnlyList<NativeOwnerlessArrowIdentityStatus> Entries);
