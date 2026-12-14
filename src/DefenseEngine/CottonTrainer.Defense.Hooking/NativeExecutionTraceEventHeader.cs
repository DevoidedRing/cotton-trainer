namespace CottonTrainer.Defense.Hooking;

public sealed record NativeExecutionTraceEventHeader(ulong Sequence, ulong Epoch, ulong Token, ulong Player, ulong Input, ulong State, ulong StateHash, ulong Source, ulong Collision, uint Kind, uint Flags, uint AttackSequence);
