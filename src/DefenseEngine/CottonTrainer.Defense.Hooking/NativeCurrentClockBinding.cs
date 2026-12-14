namespace CottonTrainer.Defense.Hooking;

public sealed record NativeCurrentClockBinding(ulong ResolveNode, ulong ConvertStep, ulong DefaultStep, ulong SignedStep, ulong AddTime, ulong SetTime, ulong FreezeGlobal, ulong ResolveOwner);
