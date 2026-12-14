namespace CottonTrainer.Defense.Hooking;

public sealed record NativeMotionStatus(ulong Generation, ulong Calls, ulong Dropped, uint Phase, ulong Source, ulong Collision, ulong SeedInputUpdate, ulong PublishedInputUpdate, ulong MotionGeneration, ulong Waits, ulong Ready, ulong Continuations, ulong Cancelled, float?[] Movement, float?[] Heading);
