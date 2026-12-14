namespace CottonTrainer.Defense.Hooking;

public sealed record NativeParryRuntimeBudget(NativeParryRuntimeSource Source, ulong? Generation, ulong? PlayerGameObject, ulong? LastEpoch, uint Flags, string Lifetime)
{
	public bool RetiredGuardHandoffWitness
	{
		get
		{
			if ((Flags & 0x80) != 0)
			{
				return Lifetime == "proved_ended";
			}
			return false;
		}
	}
}
