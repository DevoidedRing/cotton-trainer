namespace CottonTrainer.Defense;

public sealed record GameBindingObservation(bool Ready, string Status, ulong Player, ulong Creature, ulong MoveSystem)
{
	public static GameBindingObservation NotReady(string status)
	{
		return new GameBindingObservation(Ready: false, status, 0uL, 0uL, 0uL);
	}
}
