namespace CottonTrainer.Defense.Hooking;

public sealed record NativeShieldLeafRecord(ulong Sequence, ulong Epoch, ulong ThreadId, ulong Player, ulong System, ulong Decision, ulong Leaf, ulong TransitionGeneration, ulong RequestSerial, ulong Result, NativeShieldLeafThreat Source, NativeShieldLeafMove BeforePrimary, NativeShieldLeafMove AfterPrimary, uint CallsiteRva, uint ReplacementCount, uint ReplacementIndex, uint BeforeCount, uint AfterCount, uint AddedCount, uint RemovedCount, uint DifferenceClass, NativeShieldLeafMove DifferenceMove, uint DifferenceKind, NativeShieldLeafQuality Quality)
{
	public ulong DifferenceCount => (ulong)AddedCount + (ulong)RemovedCount;

	public string DifferenceClassName
	{
		get
		{
			switch (DifferenceClass)
			{
			case 1u:
				return "no_move_set_change";
			case 2u:
				if (DifferenceKind == 2)
				{
					return "unique_move_added";
				}
				break;
			case 3u:
				return "multiple_move_set_changes";
			}
			return "unknown";
		}
	}

	public string DifferenceKindName => DifferenceKind switch
	{
		1u => "none", 
		2u => "added", 
		3u => "removed", 
		4u => "multi", 
		_ => "unknown", 
	};

	public bool UniqueAddedMove
	{
		get
		{
			if (LeafIsUnique && DifferenceClass == 2 && AddedCount == 1 && DifferenceKind == 2)
			{
				return Quality.HasFlag(NativeShieldLeafQuality.DiffComplete);
			}
			return false;
		}
	}

	public bool LeafIsUnique => (Quality & NativeShieldLeafQuality.UniqueLeaf) != 0;

	public bool SourceIdentityKnown => (Quality & NativeShieldLeafQuality.SourceIdentity) != 0;

	public string LeafIdentity
	{
		get
		{
			if (!LeafIsUnique)
			{
				return "unknown";
			}
			return $"0x{Leaf:X}";
		}
	}

	public string SourceIdentity
	{
		get
		{
			if (!SourceIdentityKnown)
			{
				return "unknown";
			}
			return $"owner=0x{Source.Owner:X};collision=0x{Source.Collision:X};seq={Source.Sequence}";
		}
	}
}
