namespace CottonTrainer.Defense.Hooking;

public sealed record NativeDefensePriorityStatus(bool HoldingEvade, ulong HoldStarts, ulong HoldUpdates, ulong DeferredAttacks, ulong LastDeferredEpoch, bool OwnsAttackInput);
