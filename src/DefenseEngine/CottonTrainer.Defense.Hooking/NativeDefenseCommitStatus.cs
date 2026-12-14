namespace CottonTrainer.Defense.Hooking;

public sealed record NativeDefenseCommitStatus(bool Bound, ulong Calls, ulong Promoted, ulong EvadeInputWrites, bool CollectionBound = false, ulong CollectionCalls = 0uL, ulong PrioritizedCandidates = 0uL, ulong ArrowContacts = 0uL, ulong ArrowUnavailable = 0uL, ulong ArrowRetired = 0uL, NativeDefenseWindowStatus? Window = null);
