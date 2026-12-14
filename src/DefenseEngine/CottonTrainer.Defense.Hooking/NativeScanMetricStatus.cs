namespace CottonTrainer.Defense.Hooking;

public sealed record NativeScanMetricStatus(ulong Count, ulong TotalCycles, ulong MaxCycles, ulong LastCycles, ulong LastEpoch);
