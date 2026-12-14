using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeWaveAppendStatus(bool Bound, ulong NextSequence, ulong EntriesWritten, ulong EntryCalls, ulong ReturnCalls, ulong Appended, ulong Unmatched, ulong EpochMarker, ulong RingOverwrites, ulong UnpairedOverwrites, ulong BirthUnmatched, ulong WriterContention, ulong InFlight, ulong OverlapGeneration, ulong OverlapCalls, ulong AmbiguousReceipts, ulong CellGenerationConflicts, ulong FallbackCalls, ulong StateTrampolineMissing, IReadOnlyList<NativeWaveAppendEntry> Entries);
