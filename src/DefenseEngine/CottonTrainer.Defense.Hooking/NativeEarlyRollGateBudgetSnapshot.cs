namespace CottonTrainer.Defense.Hooking;

public sealed record NativeEarlyRollGateBudgetSnapshot(ulong Ordinal, ulong Epoch, ulong SourceGeneration, ulong ContactEpoch, ulong LifetimeEpoch, uint Continuity, bool Accepted, uint LifetimeStatus, uint LifetimeQuality, uint LifetimeReason, uint BudgetIndex)
{
	public string ContinuityStatus => Continuity switch
	{
		1u => "known", 
		2u => "unknown", 
		3u => "native_roster_retired", 
		_ => "unavailable", 
	};

	public bool? CurrentSourceKnown => Continuity switch
	{
		1u => true, 
		2u => null, 
		3u => false, 
		_ => null, 
	};

	public bool? LifetimeSourceKnown
	{
		get
		{
			switch (LifetimeStatus)
			{
			case 1u:
				if ((LifetimeQuality & 7) == 7)
				{
					return true;
				}
				break;
			case 2u:
				return null;
			case 3u:
				return false;
			}
			return null;
		}
	}
}
