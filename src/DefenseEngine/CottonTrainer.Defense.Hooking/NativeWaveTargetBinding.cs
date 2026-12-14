namespace CottonTrainer.Defense.Hooking;

public sealed record NativeWaveTargetBinding(ulong CurrentTarget, ulong TargetKey, ulong Hostile, ulong Faction, ulong TargetDamage);
