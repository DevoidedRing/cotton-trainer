namespace CottonTrainer.Defense.Hooking;

public sealed record NativeMotionProducerStatus(bool Bound, ulong Calls, ulong Retained, ulong Prepared);
