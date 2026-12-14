using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeFinalMotionStatus(ulong Epoch, ulong InputUpdate, ulong NeutralCalls, ulong Suppressed, uint Phase, IReadOnlyList<float> Original, IReadOnlyList<float> Effective, ulong PlayerMoveHash);
