using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeWorldMotionStatus(ulong Calls, ulong Overwrites, ulong Unavailable, ulong LastEpoch, ulong Revision, ulong Next, IReadOnlyList<NativeWorldMotionEntryStatus> Entries, ulong UnstableEntries = 0uL);
