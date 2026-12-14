namespace CottonTrainer.Defense;

public sealed record NativeQteScopeStatus(ulong Events, ulong Shows, ulong Clears, ulong Checks, ulong Automatic, ulong Rejected, ulong LastEvent, ulong LastResolvedEvent, ulong Owner, ulong Input, int ActivePrompts, ulong ExecuteAutomatic = 0uL, ulong ExecuteRejected = 0uL);
