using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense;

internal interface ITrainerDiagnosticSource
{
	NativeScanPerformanceStatus? ReadScanPerformance();

	NativeForceParryCoverageStatus? ReadForceParryCoverage();

	NativeFinalMotionStatus? ReadFinalMotion();

	NativeLocomotionHeadingStatus? ReadLocomotionHeading();

	NativeEvadeIntentStatus? ReadEvadeIntentStatus();
}
