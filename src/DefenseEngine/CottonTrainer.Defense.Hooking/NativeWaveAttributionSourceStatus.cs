namespace CottonTrainer.Defense.Hooking;

public sealed record NativeWaveAttributionSourceStatus(int Slot, ulong Producer, ulong ProducerGameObject, ulong SourceGameObject, ulong DamageHandle, ulong DamageOwner, ulong DamageGameObject);
