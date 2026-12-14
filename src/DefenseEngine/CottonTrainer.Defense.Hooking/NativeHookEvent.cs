namespace CottonTrainer.Defense.Hooking;

public sealed record NativeHookEvent(ulong Sequence, NativeEventKind Kind, ulong A, ulong B, ulong C, ulong D, ulong E, ulong InterruptTime100ns);
