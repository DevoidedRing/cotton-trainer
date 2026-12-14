namespace CottonTrainer.Defense.Hooking;

public sealed record NativeHitModifierSnapshot(bool ContainerAvailable, byte? PrimaryModifierType, uint OccupiedSlots, uint RegisteredEvadeSlots);
