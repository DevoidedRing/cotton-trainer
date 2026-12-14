using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeBeamContextSourceStatus(int Slot, ulong DamageOwner, ulong Epoch, IReadOnlyList<float?> ContactPoint);
