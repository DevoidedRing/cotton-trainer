namespace CottonTrainer.Defense.Hooking;

public sealed record NativeWaveTransitionEntry(int Slot, ulong Serial, ulong Request, ulong Handle, ulong Config, ulong Collision, ulong Owner, ulong Go, ulong Target, ulong Instance, ulong Player, ulong PlayerState, ulong Branch, ulong Move, ulong InputToken, ulong RequestEpoch, ulong BirthEpoch, ulong ActionEpoch, ulong StartEpoch, ulong ProtectionEpoch, ulong LastPending, uint PlayerSequence, uint ActionSequence, uint ActionStage, uint Flags, uint Revision, uint ActionKind);
