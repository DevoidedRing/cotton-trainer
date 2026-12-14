namespace CottonTrainer.Defense.Hooking;

public sealed record NativeDisplacementStatus(bool Bound, ulong Previews, ulong Suppressed, ulong Offered, ulong Started);
