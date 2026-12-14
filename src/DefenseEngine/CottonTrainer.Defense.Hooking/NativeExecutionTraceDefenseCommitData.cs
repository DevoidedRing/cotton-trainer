namespace CottonTrainer.Defense.Hooking;

public sealed record NativeExecutionTraceDefenseCommitData(ulong Branch, ulong Resolved, ulong PendingBefore, ulong PendingAfter, float? QueuedOriginal, float? QueuedEffective, float? Contact, float? ProtectionOff, uint Action, uint Priority, uint Start, uint Promoted);
