using System.Runtime.CompilerServices;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeExecutionTraceHitSourceSnapshotData(ulong HitOwner, ulong HitCollision, ulong HitSourceGameObject, ulong HitFlags, ulong Arrow, ulong ArrowHandle, ulong ArrowSource, ulong ArrowSourceGameObject, ulong ArrowCollision, ulong RangedEpoch, ulong ForecastWindowEpoch, ulong ContactEpoch, ulong SharedEpoch, ulong InputEpoch, ulong ConsumerEpoch, ulong MoveEvaluationEpoch, ulong LateEpoch, ulong LateSource, ulong LateCollision, ulong LateSelection, ulong TargetBody, uint RangedMatchCount, uint? RangedIndex, uint ForecastStatus, uint Phase, uint ContactStatus, uint SharedMatchCount, uint? SharedSlot, uint ResponseSequence, uint? SharedArrowSequence, uint Qualification, uint QualificationReason, uint InputReason, uint Action, uint EvadeStage, uint ConsumerFlags, uint MoveEvaluationStatus, uint LateQueries, uint LateCommits, uint LateRejected, uint Quality, uint FeatureMask, string Association)
{
	public bool HeaderRepresentsPreOriginalCapture => (Quality & 1) != 0;

	public bool CacheSnapshotStable
	{
		get
		{
			if ((Quality & 0x100) != 0)
			{
				return (Quality & 0x80) == 0;
			}
			return false;
		}
	}

	public string Claim => "NativeResult pre-original same-owner-and-collision cache snapshot; concurrent cache mutation is marked unknown; ForecastWindowEpoch is the cached player window epoch, and an Arrow candidate is not proven as the actual hit source";

	public string LifetimeCountersClaim => "late query/commit/rejected values are lifetime counters captured at this instant; source/collision fields are current cached identity, not per-hit attribution";

	public const uint Present = 1u;

	public const uint RangedUnique = 2u;

	public const uint SharedUnique = 4u;

	public const uint RangedAmbiguous = 8u;

	public const uint SharedAmbiguous = 16u;

	public const uint ForecastCurrent = 32u;

	public const uint LateSourceMatch = 64u;

	public const uint CacheSnapshotUnstable = 128u;

	public const uint CacheSnapshotStableBit = 256u;

	public const uint SharedArrow = 512u;

	[CompilerGenerated]
	private NativeExecutionTraceHitSourceSnapshotData(NativeExecutionTraceHitSourceSnapshotData original)
	{
		HitOwner = original.HitOwner;
		HitCollision = original.HitCollision;
		HitSourceGameObject = original.HitSourceGameObject;
		HitFlags = original.HitFlags;
		Arrow = original.Arrow;
		ArrowHandle = original.ArrowHandle;
		ArrowSource = original.ArrowSource;
		ArrowSourceGameObject = original.ArrowSourceGameObject;
		ArrowCollision = original.ArrowCollision;
		RangedEpoch = original.RangedEpoch;
		ForecastWindowEpoch = original.ForecastWindowEpoch;
		ContactEpoch = original.ContactEpoch;
		SharedEpoch = original.SharedEpoch;
		InputEpoch = original.InputEpoch;
		ConsumerEpoch = original.ConsumerEpoch;
		MoveEvaluationEpoch = original.MoveEvaluationEpoch;
		LateEpoch = original.LateEpoch;
		LateSource = original.LateSource;
		LateCollision = original.LateCollision;
		LateSelection = original.LateSelection;
		TargetBody = original.TargetBody;
		RangedMatchCount = original.RangedMatchCount;
		RangedIndex = original.RangedIndex;
		ForecastStatus = original.ForecastStatus;
		Phase = original.Phase;
		ContactStatus = original.ContactStatus;
		SharedMatchCount = original.SharedMatchCount;
		SharedSlot = original.SharedSlot;
		ResponseSequence = original.ResponseSequence;
		SharedArrowSequence = original.SharedArrowSequence;
		Qualification = original.Qualification;
		QualificationReason = original.QualificationReason;
		InputReason = original.InputReason;
		Action = original.Action;
		EvadeStage = original.EvadeStage;
		ConsumerFlags = original.ConsumerFlags;
		MoveEvaluationStatus = original.MoveEvaluationStatus;
		LateQueries = original.LateQueries;
		LateCommits = original.LateCommits;
		LateRejected = original.LateRejected;
		Quality = original.Quality;
		FeatureMask = original.FeatureMask;
		Association = original.Association;
	}
}
