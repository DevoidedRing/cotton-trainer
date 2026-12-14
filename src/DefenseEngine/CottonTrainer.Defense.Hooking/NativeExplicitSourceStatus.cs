namespace CottonTrainer.Defense.Hooking;

public sealed record NativeExplicitSourceStatus(int Slot, ulong Handle, ulong GameObject, ulong Collision, ulong Component, ulong DamageOwner, ulong SourceParameter, ulong Epoch, uint ReceiptSequence, uint Flags);
