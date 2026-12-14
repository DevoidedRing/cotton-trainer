using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeBeamContextStatus(bool Bound, IReadOnlyList<NativeBeamContextSourceStatus> Sources);
