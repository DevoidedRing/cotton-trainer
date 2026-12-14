namespace CottonTrainer.Defense.Hooking;

public sealed record NativeEarlyRollCurrentAttempt(uint Revision, bool Active, uint Reason, uint Quality, ulong AttemptId, ulong SourceGeneration, ulong Epoch, ulong Thread, ulong Token, ulong? Player, ulong? PlayerGameObject, ulong? System, ulong? Primary, ulong? Definition, ulong? PlayerMoveHash, ulong? Input, ulong? Values, ulong? Physical, ulong? Source, ulong? SourceGameObject, ulong? Collision, ulong? Target, ulong? Snapshot, ulong? SourceMoveHash, ulong? Pending, ulong? Submitted, ulong? GlobalPending, uint? SourceSequence, uint? PlayerSequence, uint? QueueCount, uint? Busy, float? ProcessedStick, float? SecondsUntilOn)
{
	public bool ProspectiveAuthoredAttemptDomain => (Quality & 0x10) != 0;

	public bool UnknownGuardProspective => (Quality & 0x20) != 0;

	public string OpportunityClaim
	{
		get
		{
			if (!ProspectiveAuthoredAttemptDomain)
			{
				return "prospective_path_not_marked_overlap_unproven";
			}
			if (!UnknownGuardProspective)
			{
				return "authored_native_on_attempt_domain_not_eligibility_hit_or_safe";
			}
			return "authored_native_on_with_guard_unconfirmed_prospective_not_hit_or_safe";
		}
	}
}
