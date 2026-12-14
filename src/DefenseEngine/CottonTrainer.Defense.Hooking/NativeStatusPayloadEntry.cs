namespace CottonTrainer.Defense.Hooking;

public sealed record NativeStatusPayloadEntry(ulong Hash, float? Amount, byte SourceKind, byte Mode, byte Type, byte Quality)
{
	public bool ConditionPresent
	{
		get
		{
			if (SourceKind == 2)
			{
				return (Quality & 2) != 0;
			}
			return false;
		}
	}

	public string Stage
	{
		get
		{
			if (SourceKind != 2)
			{
				return "base_input_payload";
			}
			return "conditional_unevaluated";
		}
	}
}
