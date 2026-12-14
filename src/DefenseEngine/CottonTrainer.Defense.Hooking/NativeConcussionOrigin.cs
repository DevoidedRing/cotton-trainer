namespace CottonTrainer.Defense.Hooking;

public sealed record NativeConcussionOrigin(ulong Instance, ulong OwnerHandle, ulong Config, uint Partition, uint Sequence, float? Elapsed, uint ObservationFlags = 0u)
{
	public bool SeenInCurrentScan => (ObservationFlags & 1) != 0;

	public bool ForecastAttempted => (ObservationFlags & 2) != 0;

	public bool TargetHistorySkipped => (ObservationFlags & 4) != 0;

	public uint ForecastStatus => (ObservationFlags >> 8) & 0xF;
}
