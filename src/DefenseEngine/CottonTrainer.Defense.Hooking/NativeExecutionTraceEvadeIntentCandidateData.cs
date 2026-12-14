using System.Runtime.CompilerServices;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeExecutionTraceEvadeIntentCandidateData(ulong Context, ulong Branch, ulong When, ulong InputUpdate, ulong NativeResult, float? RawBefore, float? DampedBefore, float? RawWritten, float? DampedWritten, float? RawAfter, float? DampedAfter, uint Tags, uint Mode, uint ProjectionFlags, uint RestoreFlags, ulong? ActionScopeToken = null, string HeaderTokenNamespace = "action_query", ulong? EffectiveResult = null, ulong? Output = null, ulong? Resolved = null, uint? Selection = null, uint? OutputFlags = null)
{
	public bool IsProjected => (ProjectionFlags & 1) != 0;

	public bool RawWriteRestored => (RestoreFlags & 1) != 0;

	public bool DampedWriteRestored => (RestoreFlags & 2) != 0;

	public string Claim => "scoped_query_context_not_action_protection_or_hit_join";

	public const uint Projected = 1u;

	public const uint RawRestored = 1u;

	public const uint DampedRestored = 2u;

	public const uint ProductExecutionHeaderToken = 256u;

	[CompilerGenerated]
	private NativeExecutionTraceEvadeIntentCandidateData(NativeExecutionTraceEvadeIntentCandidateData original)
	{
		Context = original.Context;
		Branch = original.Branch;
		When = original.When;
		InputUpdate = original.InputUpdate;
		NativeResult = original.NativeResult;
		RawBefore = original.RawBefore;
		DampedBefore = original.DampedBefore;
		RawWritten = original.RawWritten;
		DampedWritten = original.DampedWritten;
		RawAfter = original.RawAfter;
		DampedAfter = original.DampedAfter;
		Tags = original.Tags;
		Mode = original.Mode;
		ProjectionFlags = original.ProjectionFlags;
		RestoreFlags = original.RestoreFlags;
		ActionScopeToken = original.ActionScopeToken;
		HeaderTokenNamespace = original.HeaderTokenNamespace;
		EffectiveResult = original.EffectiveResult;
		Output = original.Output;
		Resolved = original.Resolved;
		Selection = original.Selection;
		OutputFlags = original.OutputFlags;
	}
}
