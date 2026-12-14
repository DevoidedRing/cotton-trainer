namespace CottonTrainer.Defense.Hooking;

public sealed record NativeLateResponseBinding(ulong BuildContext, ulong QueryEvent, ulong FindState, ulong CommitMove, ulong InputEnabled);
