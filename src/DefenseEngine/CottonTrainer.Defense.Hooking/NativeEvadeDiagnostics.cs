using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeEvadeDiagnostics(ulong Calls, ulong Dropped, IReadOnlyList<NativeEvadeEvent> Events);
