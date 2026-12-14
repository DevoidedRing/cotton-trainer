namespace CottonTrainer.Defense.Hooking;

public sealed record NativeContactForecastStatus(bool Bound, ulong Calls, ulong Filtered, ulong Unavailable, ulong Epoch, ulong Owner, ulong FirstGameObject, float? Remaining, uint Steps, uint Reason);
