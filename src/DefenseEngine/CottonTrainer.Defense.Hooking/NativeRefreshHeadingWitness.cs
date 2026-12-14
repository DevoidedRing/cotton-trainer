namespace CottonTrainer.Defense.Hooking;

public sealed record NativeRefreshHeadingWitness(ulong Node, ulong Generation, ulong SeedUpdate, ulong PublishedUpdate, ulong InputUpdate, ulong ManualEpoch, ulong ManualUpdate, ulong ManualPrepared, ulong ManualApplied, uint Phase, uint ProofFlags);
