namespace CottonTrainer.Defense.Hooking;

public sealed record NativeBlueBinding(ulong ResolveReference, ulong ColorsGlobal, ulong SetTarget = 0uL);
