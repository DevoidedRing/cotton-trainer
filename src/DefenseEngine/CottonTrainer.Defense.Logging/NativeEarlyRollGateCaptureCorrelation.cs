using System.Linq;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense.Logging;

internal sealed record NativeEarlyRollGateCaptureCorrelation(NativeEarlyRollGateBudgetSnapshot? CapturedBudget, string Status, bool? CapturedKeyMatches, bool Uncorrelated, bool SnapshotSkew)
{
	internal static NativeEarlyRollGateCaptureCorrelation Resolve(NativeEarlyRollGateBudgetStatus? status, NativeEarlyRollGateReceipt receipt)
	{
		if ((object)status == null)
		{
			return new NativeEarlyRollGateCaptureCorrelation(null, "capture_unavailable", null, Uncorrelated: true, SnapshotSkew: false);
		}
		NativeEarlyRollGateBudgetSnapshot[] array = status.Captures.Where((NativeEarlyRollGateBudgetSnapshot item) => item.Ordinal == receipt.Ordinal && item.SourceGeneration == receipt.SourceGeneration).Take(2).ToArray();
		if (array.Length != 1)
		{
			return new NativeEarlyRollGateCaptureCorrelation(null, "capture_missing_or_ambiguous", null, Uncorrelated: true, SnapshotSkew: false);
		}
		NativeEarlyRollGateBudgetSnapshot nativeEarlyRollGateBudgetSnapshot = array[0];
		if (nativeEarlyRollGateBudgetSnapshot.Epoch != receipt.Epoch)
		{
			return new NativeEarlyRollGateCaptureCorrelation(nativeEarlyRollGateBudgetSnapshot, "capture_epoch_mismatch", false, Uncorrelated: true, SnapshotSkew: true);
		}
		return new NativeEarlyRollGateCaptureCorrelation(nativeEarlyRollGateBudgetSnapshot, nativeEarlyRollGateBudgetSnapshot.Continuity switch
		{
			1u => (nativeEarlyRollGateBudgetSnapshot.LifetimeStatus == 1 && nativeEarlyRollGateBudgetSnapshot.LifetimeQuality == 7 && nativeEarlyRollGateBudgetSnapshot.BudgetIndex != uint.MaxValue) ? "captured_budget_and_lifetime_complete" : ((nativeEarlyRollGateBudgetSnapshot.BudgetIndex != uint.MaxValue) ? "captured_lifetime_or_budget_incomplete" : "captured_budget_unavailable"), 
			2u => "captured_continuity_unknown", 
			3u => "captured_roster_retired", 
			_ => "captured_budget_unavailable", 
		}, true, Uncorrelated: false, SnapshotSkew: false);
	}
}
