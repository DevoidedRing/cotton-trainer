namespace CottonTrainer.Defense.Hooking;

public sealed record NativeContactBinding(ulong Sweep, ulong Descriptor, ulong Velocity, ulong Properties, ulong BodyActive, ulong PartEnabled, ulong SelectCollision, ulong SelectSystem, ulong GuardRuleMatch = 0uL);
