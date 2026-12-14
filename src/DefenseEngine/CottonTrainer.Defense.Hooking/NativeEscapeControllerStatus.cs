using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeEscapeControllerStatus(bool Bound, ulong Calls, ulong Captured, ulong Dropped, ulong Promoted, uint PendingCount, bool SnapshotValid, ulong Epoch, uint Reason, uint Mode, float? Radius, float? Skin, float? Delta, IReadOnlyList<float?> MotionRoot, IReadOnlyList<float?> GameBefore, IReadOnlyList<float?> NativeFinal, IReadOnlyList<float?> GameAfter, bool ReadUnstable = false);
