namespace CottonTrainer.Defense.Logging;

internal sealed record NativeLateArrowOverwrittenRange(ulong FirstSequence, ulong LastSequence, ulong Count, string Reason = "previously_observed_slot_replaced_by_newer_sequence");
