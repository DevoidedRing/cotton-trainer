using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeParryRuntimeSource(ulong? Owner, ulong? GameObject, ulong? Target, ulong? Collision, ulong? Snapshot, uint? Sequence, uint? Consumed, ulong? Epoch, ulong? MoveHash, IReadOnlyList<ulong?> Facts, string SourceFamily);
