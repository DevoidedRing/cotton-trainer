using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeEarlyGeometry(ulong Epoch, ulong Source, ulong Collision, ulong Target, ulong Player, ulong SourceBody, ulong TargetBody, uint Sequence, uint Quality, uint SourcePart, uint TargetPart, IReadOnlyList<float?> SourceWorld, IReadOnlyList<float?> TargetWorld, IReadOnlyList<float?> SourceVelocity, IReadOnlyList<float?> TargetVelocity, float? CurrentSeparation, ushort CallbackCount, ushort ActiveCallbackUserdata)
{
	public bool SourcePartCurrentlyActive => (Quality & 2) == 0;

	public bool FutureContactConfirmed => false;
}
