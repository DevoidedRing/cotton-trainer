namespace CottonTrainer.Defense.Hooking;

public sealed record NativeCurrentActionProtectionStatus(bool Readable, bool Unknown, ulong Checks, ulong Deferred, ulong UnknownReads, ulong Yields, ulong Bypass, ulong Epoch, uint Site, uint SourceSlot, int Result, ulong Player, ulong PlayerGameObject, ulong AggregateFlags, ulong PrimaryState, ulong PrimaryDefinitionHash, ulong PrimarySequence, ulong ComponentTarget, uint SystemCount, uint SnapshotCount, uint Quality, uint Reason, bool PrimaryIdentityKnown, bool ComponentKnown, uint ComponentByte, bool ComponentProtected)
{
	public bool Empty
	{
		get
		{
			if (Checks == 0L && Deferred == 0L && UnknownReads == 0L && Yields == 0L)
			{
				return Bypass == 0;
			}
			return false;
		}
	}

	public bool ProtectedNow
	{
		get
		{
			if (!Unknown)
			{
				return Result == 1;
			}
			return false;
		}
	}

	public static NativeCurrentActionProtectionStatus Unavailable => new NativeCurrentActionProtectionStatus(Readable: false, Unknown: true, 0uL, 0uL, 0uL, 0uL, 0uL, 0uL, 0u, 64u, -1, 0uL, 0uL, 0uL, 0uL, 0uL, 0uL, 0uL, 0u, 0u, 0u, 0u, PrimaryIdentityKnown: false, ComponentKnown: false, 0u, ComponentProtected: false);
}
