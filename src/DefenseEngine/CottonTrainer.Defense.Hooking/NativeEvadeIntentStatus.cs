namespace CottonTrainer.Defense.Hooking;

public sealed record NativeEvadeIntentStatus(ulong State, ulong Epoch, ulong InputUpdate, ulong Builds, ulong Views, float? Raw, float? Damped, uint Reason, bool Valid);
