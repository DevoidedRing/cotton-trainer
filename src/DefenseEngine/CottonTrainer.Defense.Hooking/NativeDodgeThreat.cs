namespace CottonTrainer.Defense.Hooking;

public sealed record NativeDodgeThreat(ulong Source, ulong Collision, uint BlockPhase, uint Qualification, ulong ExposedSide, uint Sequence = 0u, uint Consumed = 0u, ulong Epoch = 0uL, ulong MoveHash = 0uL, NativeDecisionAudit? Decision = null, NativeMeleeTiming? Timing = null, ulong? ConcussionInstance = null, NativeEvadeAttemptStatus? EvadeAttempt = null, NativePreparedWaveEntry? PreparedWave = null, ulong HitFlags = 0uL, uint CollisionFlags = 0u, ulong SourceGameObject = 0uL, ulong TargetHandle = 0uL, ulong? BeamInstance = null, bool DetachedWave = false, ulong? ArrowInstance = null, ulong? ArrowHandle = null, NativeExplicitSourceStatus? ExplicitSource = null, int Slot = -1)
{
	public string SourceKind
	{
		get
		{
			if ((object)ExplicitSource == null)
			{
				if (!ArrowInstance.HasValue)
				{
					if (!BeamInstance.HasValue)
					{
						if (!DetachedWave)
						{
							if (!ConcussionInstance.HasValue)
							{
								NativePreparedWaveEntry? preparedWave = PreparedWave;
								if ((object)preparedWave == null || preparedWave.Config == 0)
								{
									return "collision_window";
								}
								return "prepared_wave";
							}
							return "emitted_wave";
						}
						return "detached_wave";
					}
					if (!DetachedWave)
					{
						return "beam";
					}
					return "detached_beam";
				}
				return "arrow";
			}
			return "explicit_physical";
		}
	}

	public string BlockPhaseName => BlockPhase switch
	{
		0u => "unrequested", 
		1u => "requested", 
		2u => "guard_rules_observed", 
		3u => "guard_not_established", 
		_ => "unknown", 
	};
}
