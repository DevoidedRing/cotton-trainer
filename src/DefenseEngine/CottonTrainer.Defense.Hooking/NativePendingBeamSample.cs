namespace CottonTrainer.Defense.Hooking;

public sealed record NativePendingBeamSample(int Slot, ulong Owner, ulong GameObject, ulong Move, ulong Snapshot, ulong Definition, ulong Component, ulong Script, ulong Request, ulong Action, ulong Config, ulong Epoch, ulong Generation, uint Sequence, uint Family, float? Countdown, float? NativeDelta, float? PhysicsStep, float? Earliest, uint NativeIndex, uint Quality);
