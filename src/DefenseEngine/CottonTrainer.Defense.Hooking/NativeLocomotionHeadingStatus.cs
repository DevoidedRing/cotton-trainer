using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeLocomotionHeadingStatus(ulong Epoch, ulong InputUpdate, ulong Calls, ulong Isolated, uint Phase, uint Flags, IReadOnlyList<float> Original, IReadOnlyList<float> Effective, ulong PlayerMoveHash, ulong PrimaryDefinition, ulong LeaseSource, ulong LeaseCollision, ulong LeaseInputUpdate, uint LeaseSequence, uint LeaseGeneration, float? ProcessedStickMagnitude, bool LeaseValid)
{
	public bool ModelMovementReturned => (Flags & 0x400) != 0;
}
