namespace CottonTrainer.Defense.Hooking;

public sealed record NativeMeleeStatus(ulong Calls, ulong Upcoming, ulong Unavailable, NativeForecastWindowStatus Window);
