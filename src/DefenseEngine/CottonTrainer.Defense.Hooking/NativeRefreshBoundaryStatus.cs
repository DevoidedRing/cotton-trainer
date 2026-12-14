using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeRefreshBoundaryStatus(ulong Revision, ulong Writes, ulong Overwrites, ulong Dropped, ulong Epoch, ulong Thread, uint Next, uint Count, uint Version, IReadOnlyList<NativeRefreshBoundaryReceipt> Records, bool ReadUnstable = false, uint Malformed = 0u);
