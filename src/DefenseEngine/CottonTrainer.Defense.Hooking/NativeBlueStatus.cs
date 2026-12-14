namespace CottonTrainer.Defense.Hooking;

public sealed record NativeBlueStatus(ulong Cues, ulong Ends, ulong Attempts, ulong DoubleTaps, ulong Qualified, ulong Commits, ulong Started, ulong Yielded, ulong Misses, ulong Dropped, uint Phase, bool OwnsInput, ulong SourceEffect, ulong Source, ulong SourceGameObject, ulong SourceEpoch, NativeBlueTargetStatus? Target = null);
