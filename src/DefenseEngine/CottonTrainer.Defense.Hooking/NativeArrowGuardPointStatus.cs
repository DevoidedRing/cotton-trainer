namespace CottonTrainer.Defense.Hooking;

public sealed record NativeArrowGuardPointStatus(bool Readable, bool Unknown, string? UnknownReason, ulong Reads, ulong ValidReads, ulong Rejected, ulong LastEpoch, ulong Arrow, ulong Handle, ulong Source, ulong Collision, ulong TargetPlayerKey, uint ResponseSlot, uint Reason, uint PointKind, uint SourceSequence, uint NextGeneration, bool ScanComplete, ulong ScanManager)
{
	public bool Empty
	{
		get
		{
			if (Reads == 0L && ValidReads == 0L)
			{
				return Rejected == 0;
			}
			return false;
		}
	}

	public string PointKindName => PointKind switch
	{
		1u => "native_forecast_world_contact", 
		2u => "native_creature_world", 
		_ => "unknown", 
	};

	public static NativeArrowGuardPointStatus Unavailable(string reason)
	{
		return new NativeArrowGuardPointStatus(Readable: false, Unknown: true, reason, 0uL, 0uL, 0uL, 0uL, 0uL, 0uL, 0uL, 0uL, 0uL, 0u, 0u, 0u, 0u, 0u, ScanComplete: false, 0uL);
	}
}
