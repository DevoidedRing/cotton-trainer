using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeCandidateAuditStatus(ulong Calls, ulong Captured, ulong Dropped, IReadOnlyList<NativeCandidateAuditEvent> Events);
