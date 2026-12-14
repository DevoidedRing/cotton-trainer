using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeNeutralMotionStatus(uint Revision, uint Next, ulong Dropped, IReadOnlyList<NativeNeutralMotionSample> Samples);
