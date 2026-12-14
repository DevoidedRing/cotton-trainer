namespace CottonTrainer.Defense.Hooking;

public sealed record NativeBranchBinding(ulong Event, ulong Mode, ulong HoldThreshold = 0uL);
