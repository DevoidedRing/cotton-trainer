using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeTimedWaveStatus(bool Bound, ulong Scans, ulong Observed, ulong Qualified, ulong Rejected, ulong Retired, ulong Overflow, ulong Emitted, ulong Epoch, ulong FreshMask, IReadOnlyList<NativeTimedWaveSourceStatus> Sources);
