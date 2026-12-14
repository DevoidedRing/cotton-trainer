namespace CottonTrainer.Defense.Logging;

internal static class ProductLogPolicy
{
	internal const int MaximumFileBytes = 1048576;

	internal const int MaximumPartsPerSession = 4;

	internal const long MaximumResearchRootBytes = 6291456L;

	internal const int MaximumResearchRootFiles = 64;

	internal const long MaximumUserRootBytes = 2097152L;

	internal const int MaximumUserRootFiles = 16;

	internal const long MaximumSidecarFileBytes = 5242880L;

	internal static readonly string[] SidecarDirectories = new string[5] { "injury-evidence", "automatic-dodge-receipts", "arrow-stage6-receipts", "late-arrow-receipts", "arrow-sampler" };
}
