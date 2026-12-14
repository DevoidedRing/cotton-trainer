namespace CottonTrainer.Defense.Logging;

internal sealed record NativeLateArrowUnknownRange(ulong FirstSequence, ulong LastSequence, ulong Count, string Reason);
