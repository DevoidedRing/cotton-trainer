using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeEarlyRollLifetimeStatus(ulong Revision, ulong Writes, ulong Incomplete, ulong Retired, IReadOnlyList<NativeEarlyRollLifetimeWitness> Witnesses, ulong ReaderUnstable = 0uL);
