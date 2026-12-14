using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeEvadeExecutionStatus(ulong Captured, IReadOnlyList<NativeEvadeExecutionEvent> Events);
