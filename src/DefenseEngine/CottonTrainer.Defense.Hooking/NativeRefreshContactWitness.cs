namespace CottonTrainer.Defense.Hooking;

public sealed record NativeRefreshContactWitness(ulong Epoch, ulong SourceBody, ulong TargetBody, float? First, float? Horizon, float? Minimum, float? Delta, uint Status, uint Eligibility, uint SourcePart, uint TargetPart);
