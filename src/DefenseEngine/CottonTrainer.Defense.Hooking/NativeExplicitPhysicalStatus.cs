using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeExplicitPhysicalStatus(bool Bound, ulong Calls, ulong Observed, ulong Rejected, ulong Unavailable, ulong Retired, ulong Epoch, ulong FreshMask, uint Generation, uint Reason, IReadOnlyList<NativeExplicitSourceStatus> Sources);
