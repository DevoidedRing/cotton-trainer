using System.Runtime.CompilerServices;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeParryRuntimeLease(NativeParryRuntimeSource Source, NativeParryRuntimeSource PriorGuard, ulong? Player, ulong? Input, ulong? Values, ulong? ResourceReferenceStamp, ulong? ResourceReferenceLeaf, ulong? Epoch, ulong? InputUpdate, ulong? Branch, ulong? Token, ulong? Generation, uint? PlayerSequence, uint? Slot, uint? BudgetSlot, uint Stage, string StageName, uint Reason, string ReasonName, uint ReleaseObserved, uint WindowReset, uint Flags, float? ReferenceOn, float? ReferenceOff, float? ContactBegin, float? ContactEnd, ulong? RealMove, ulong? RealDefinition, uint? RealSequence)
{
	public bool SameActiveSource => (Flags & 0x4000) != 0;

	public bool RepressQueryClaimed => (Flags & 0x8000) != 0;

	public uint UnknownFlags => Flags & 0xFFFF2000u;

	public const uint KnownFlagMask = 57343u;

	[CompilerGenerated]
	private NativeParryRuntimeLease(NativeParryRuntimeLease original)
	{
		Source = original.Source;
		PriorGuard = original.PriorGuard;
		Player = original.Player;
		Input = original.Input;
		Values = original.Values;
		ResourceReferenceStamp = original.ResourceReferenceStamp;
		ResourceReferenceLeaf = original.ResourceReferenceLeaf;
		Epoch = original.Epoch;
		InputUpdate = original.InputUpdate;
		Branch = original.Branch;
		Token = original.Token;
		Generation = original.Generation;
		PlayerSequence = original.PlayerSequence;
		Slot = original.Slot;
		BudgetSlot = original.BudgetSlot;
		Stage = original.Stage;
		StageName = original.StageName;
		Reason = original.Reason;
		ReasonName = original.ReasonName;
		ReleaseObserved = original.ReleaseObserved;
		WindowReset = original.WindowReset;
		Flags = original.Flags;
		ReferenceOn = original.ReferenceOn;
		ReferenceOff = original.ReferenceOff;
		ContactBegin = original.ContactBegin;
		ContactEnd = original.ContactEnd;
		RealMove = original.RealMove;
		RealDefinition = original.RealDefinition;
		RealSequence = original.RealSequence;
	}
}
