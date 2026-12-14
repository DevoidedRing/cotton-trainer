namespace CottonTrainer.Defense.Hooking;

public sealed record NativeWorldMotionEntryStatus(ulong Epoch, ulong Player, ulong Source, ulong Collision, ulong SourceMoveHash, ulong PlayerMoveHash, float? X, float? Y, float? Z, float? W, uint PlayerMoveSequence, uint SourceSequence, uint SourceCount, uint Flags, uint Revision, ulong Instance = 0uL, float SourceElapsed = 0f, float? ForecastRemaining = null, uint ForecastStatus = 0u, uint ForecastFlags = 0u)
{
	public bool WorldValid => (Flags & 1) != 0;

	public bool MoveValid => (Flags & 2) != 0;

	public bool Ambiguous => (Flags & 4) != 0;

	public bool Unavailable => (Flags & 8) != 0;

	public bool ForecastAttempted => (ForecastFlags & 1) != 0;

	public bool ForecastExact => (ForecastFlags & 2) != 0;

	public bool ForecastRemainingValid
	{
		get
		{
			if ((ForecastFlags & 4) != 0)
			{
				return ForecastRemaining.HasValue;
			}
			return false;
		}
	}

	public bool ForecastIdentityAmbiguous => (ForecastFlags & 8) != 0;

	public bool ForecastOverflow => (ForecastFlags & 0x10) != 0;

	public bool AutoDodgeMotion => (ForecastFlags & 0x20) != 0;
}
