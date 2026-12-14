using System.Collections.Generic;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense.Logging;

internal sealed record NativeEarlyRollLifetimePoll(IReadOnlyList<NativeEarlyRollLifetimeWitness> Changes, bool QualityChanged, ulong WritesSincePreviousPoll);
