namespace CottonTrainer.Defense;

public sealed record GameObservation(bool Ready, string Status, ulong Player, ulong Creature, ulong MoveSystem, ulong ActiveState, ulong MoveHash, uint Sequence, int RuleCount, ulong CombatFlags, int PendingRequests)
{
	public static GameObservation NotReady(string status)
	{
		return new GameObservation(Ready: false, status, 0uL, 0uL, 0uL, 0uL, 0uL, 0u, 0, 0uL, 0);
	}
}
