namespace CottonTrainer.Defense.Hooking;

public sealed record NativeEarlyRollLifetimeWitness(int Slot, ulong SourceGeneration, ulong? LifetimeEpoch, ulong? Snapshot, ulong? Definition, ulong? Outer, ulong? System, uint Quality, uint Status, uint Reason)
{
	public bool IsComplete
	{
		get
		{
			if (Status == 1)
			{
				return (Quality & 7) == 7;
			}
			return false;
		}
	}

	public bool IsCurrentUnknown => Status == 2;

	public bool IsRetired => Status == 3;

	public bool? CurrentLifetimeKnown
	{
		get
		{
			switch (Status)
			{
			case 1u:
				if ((Quality & 7) == 7)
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

	public string StatusName => Status switch
	{
		1u => "known", 
		2u => "unknown", 
		3u => "retired", 
		_ => "unavailable", 
	};
}
