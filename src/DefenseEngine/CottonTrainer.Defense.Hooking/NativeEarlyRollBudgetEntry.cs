namespace CottonTrainer.Defense.Hooking;

public sealed record NativeEarlyRollBudgetEntry(int Slot, ulong SourceGeneration, ulong PlayerGameObject, ulong Source, ulong SourceGameObject, ulong Collision, ulong MoveHash, ulong FirstEpoch, ulong LastEpoch, uint SourceSequence, bool Accepted, uint Continuity)
{
	public string ContinuityStatus => Continuity switch
	{
		1u => "known", 
		2u => "unknown", 
		3u => "native_roster_retired", 
		_ => "unavailable", 
	};
}
