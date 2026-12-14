namespace CottonTrainer.Defense.Hooking;

public sealed record NativeForecastContactFilterStatus(ulong Calls, ulong Rejected, ulong LastRejectedHandle, ulong LastRejectedBody, ulong LastRejectedPart, float? LastRejectedFraction);
