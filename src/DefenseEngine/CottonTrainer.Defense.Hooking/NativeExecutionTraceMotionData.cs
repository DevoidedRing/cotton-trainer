namespace CottonTrainer.Defense.Hooking;

public sealed record NativeExecutionTraceMotionData(ulong Node, ulong Result, ulong GenerationBefore, ulong GenerationAfter, ulong SeedUpdate, ulong PublishedUpdate, uint PhaseBefore, uint PhaseAfter, float?[] BaselineMotion, float?[] BaselineHeading, float?[] PublishedBefore, float?[] PreMotion, float?[] PreHeading, float?[] PreCreature, float?[] PostMotion, float?[] PostHeading, float?[] PostCreature, float?[] PublishedAfter, ulong MotionGenerationBefore, ulong MotionGenerationAfter, ulong CommitsBefore, ulong CommitsAfter);
