namespace CottonTrainer.Defense.Hooking;

public sealed record NativeProtectionDecision(ulong Source, ulong SourceGameObject, ulong Target, ulong TargetGameObject, ulong Epoch, bool Protected);
