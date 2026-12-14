using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeArrowSamplerStatus(bool Bound, ulong PublishedSeq, ulong Dropped, int Capacity, ulong ReadSeq, IReadOnlyList<NativeArrowSamplerRecord> Records, ulong Overwritten, bool ReadUnstable = false, ulong Malformed = 0uL, uint ActiveCalls = 0u, bool GuardSameScopeUnavailable = true, ulong ScopeDrops = 0uL);
