using System.Linq;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense.Logging;

internal sealed record NativeEarlyRollBudgetCorrelation(NativeEarlyRollBudgetEntry? SourceBudget, string SourceBudgetStatus, bool? SourceBudgetMatchesCapturedIdentity)
{
	internal static NativeEarlyRollBudgetCorrelation Resolve(NativeEarlyRollGateStatus status, NativeEarlyRollGateReceipt receipt)
	{
		NativeEarlyRollBudgetEntry[] array = status.Sources.Where((NativeEarlyRollBudgetEntry item) => item.SourceGeneration == receipt.SourceGeneration).Take(2).ToArray();
		if (array.Length != 1)
		{
			return new NativeEarlyRollBudgetCorrelation(null, "unknown", null);
		}
		NativeEarlyRollBudgetEntry nativeEarlyRollBudgetEntry = array[0];
		if (nativeEarlyRollBudgetEntry.Source != receipt.Source || nativeEarlyRollBudgetEntry.SourceGameObject != receipt.SourceGameObject || nativeEarlyRollBudgetEntry.Collision != receipt.Collision || nativeEarlyRollBudgetEntry.MoveHash != receipt.SourceMoveHash || nativeEarlyRollBudgetEntry.SourceSequence != receipt.SourceSequence || (receipt.PlayerGameObject.HasValue && nativeEarlyRollBudgetEntry.PlayerGameObject != receipt.PlayerGameObject.Value))
		{
			return new NativeEarlyRollBudgetCorrelation(nativeEarlyRollBudgetEntry, "attempt_generation_source_changed", false);
		}
		if (!receipt.PlayerGameObject.HasValue)
		{
			return new NativeEarlyRollBudgetCorrelation(nativeEarlyRollBudgetEntry, "captured_identity_unknown", null);
		}
		return new NativeEarlyRollBudgetCorrelation(nativeEarlyRollBudgetEntry, "budget_generation_and_captured_identity_match", true);
	}
}
