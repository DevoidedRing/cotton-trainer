namespace CottonTrainer.Defense.Hooking;

public sealed record NativeMeleeTiming(ulong Epoch, float? SecondsUntilOn, float? On, float? Off, float? End);
