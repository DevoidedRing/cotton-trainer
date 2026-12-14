using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeEvadeExecutionEvent(ulong Sequence, ulong Epoch, ulong RequestEpoch, ulong Player, ulong Source, ulong Collision, ulong AttackMoveHash, ulong PlayerState, ulong PlayerMoveHash, ulong Pending, ulong Submitted, ulong GlobalPending, uint AttackSequence, uint PlayerSequence, uint StateFlags, uint Point, float? QueuedTime, IReadOnlyList<ulong> TimerRaw)
{
	public string PointName => Point switch
	{
		1u => "after_action_evaluation", 
		2u => "next_input_update", 
		3u => "before_contact", 
		4u => "source_retired", 
		_ => "unknown", 
	};
}
