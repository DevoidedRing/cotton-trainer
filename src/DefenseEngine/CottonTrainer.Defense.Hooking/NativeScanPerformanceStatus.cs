namespace CottonTrainer.Defense.Hooking;

public sealed record NativeScanPerformanceStatus(uint Version, uint ByteSize, ulong StateAddress, ulong FeatureMask, ulong Epoch, NativeScanMetricStatus ContactScan, NativeScanMetricStatus LateResponse, NativeScanMetricStatus Clearance)
{
	public string Unit => "cpu_cycles";

	public string Claim => "timing_only_not_fps_or_frame_time";

	public bool LateResponseIncludesContactScan => true;

	public bool NestedMetricsCannotBeSummed => true;
}
