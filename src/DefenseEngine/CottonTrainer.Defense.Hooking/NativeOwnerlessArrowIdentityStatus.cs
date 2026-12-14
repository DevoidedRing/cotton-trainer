namespace CottonTrainer.Defense.Hooking;

public sealed record NativeOwnerlessArrowIdentityStatus(ulong Arrow, ulong Handle, ulong CreatorCreature, ulong SourceReference, ulong SourceGameObject, ulong ArrowGameObject, ulong TargetReference, ulong TargetCreature, ulong TargetGameObject, ulong Config, ulong Collision, uint Generation, uint Flags)
{
	public bool Valid => (Flags & 1) != 0;

	public bool SeenInCurrentCompleteScan => (Flags & 2) != 0;
}
