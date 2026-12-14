using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeBlockEvidence(ulong Epoch, ulong Source, ulong Defender, ulong HitFlags, ulong PartFlags, bool InitialBlocked, bool FinalBlocked, uint SystemCount, uint SnapshotCount, uint RuleCount, uint Flags, IReadOnlyList<ulong> ExposedContexts, IReadOnlyList<NativeBlockRuleEvidence> Rules);
