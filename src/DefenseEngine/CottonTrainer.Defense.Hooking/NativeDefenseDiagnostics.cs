using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeDefenseDiagnostics(ulong WindowAuditChanges, ulong RejectedWindows, ulong AuditEvictions, IReadOnlyList<NativeWindowAudit> Windows, ulong HitAttackerMoveHash, uint HitAttackerSequence, uint HitCollisionFlags, ulong HitFlags, ulong HitContext);
