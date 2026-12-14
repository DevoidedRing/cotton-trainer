namespace CottonTrainer.Defense.Hooking;

public sealed record NativeUnframedSourceStatus(int Slot, uint Kind, uint NativeKey, ulong OwnerHandle, ulong Outer, ulong GroupOrComponent, ulong Collision, ulong ObservedEpoch);
