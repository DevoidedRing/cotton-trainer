namespace CottonTrainer.Defense.Logging;

internal sealed record NativeLateArrowLostRange(ulong FirstSequence, ulong LastSequence, ulong Count, string Reason = "assigned_sequence_not_read");
