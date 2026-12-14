namespace CottonTrainer.Defense.Hooking;

public sealed record NativeContactCallbacksStatus(bool Bound, ulong Calls, ulong Prepared, ulong Noop, ulong Filtered, ulong Unavailable, ulong Epoch, ulong SourceGameObject, ulong Weapon, ulong VetoGameObject, uint Count, uint Reason);
