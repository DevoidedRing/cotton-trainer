using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeWaveTransitionStatus(ulong NextSerial, ulong Lost, ulong Unknown, ulong Changes, IReadOnlyList<NativeWaveTransitionEntry> Entries);
