using System.Runtime.CompilerServices;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeExecutionTraceHitSelectionReceiptData(ulong HitPointer, ulong SavedPrimary, ulong CurrentPrimary, ulong RawFlags, ulong Parts, ulong Key, ulong Parameter, ulong Owner, uint Quality, uint? SelectedSlot, byte? SavedType, byte? CurrentType, byte RegisteredType1Mask, float? CurrentDamageMultiplier, string Association, byte[]? SelectedSlotFilter, bool Stable, uint Reserved)
{
	public byte[]? RejectedType1Filter { get; init; }

	public byte? RejectedType1Slot { get; init; }

	public float? RejectedType1DamageMultiplier { get; init; }

	public bool IsStable
	{
		get
		{
			if ((Quality & 0x70) == 112)
			{
				return (Quality & 0x1000) == 0;
			}
			return false;
		}
	}

	public string Claim => "same_native_result_private_D53800_selection_observation_not_damage_or_protection_proof";

	public const uint Present = 1u;

	public const uint QueryCalled = 2u;

	public const uint SavedNotType1 = 4u;

	public const uint LiveType1 = 8u;

	public const uint ArgsStable = 16u;

	public const uint SlotsStable = 32u;

	public const uint BindingStable = 64u;

	public const uint ResultNonzero = 128u;

	public const uint UniqueSlot = 256u;

	public const uint SelectedType1 = 512u;

	public const uint FilterCopied = 1024u;

	public const uint MultiplierValid = 2048u;

	public const uint Unstable = 4096u;

	public const uint RejectedType1FilterCopied = 8192u;

	[CompilerGenerated]
	private NativeExecutionTraceHitSelectionReceiptData(NativeExecutionTraceHitSelectionReceiptData original)
	{
		HitPointer = original.HitPointer;
		SavedPrimary = original.SavedPrimary;
		CurrentPrimary = original.CurrentPrimary;
		RawFlags = original.RawFlags;
		Parts = original.Parts;
		Key = original.Key;
		Parameter = original.Parameter;
		Owner = original.Owner;
		Quality = original.Quality;
		SelectedSlot = original.SelectedSlot;
		SavedType = original.SavedType;
		CurrentType = original.CurrentType;
		RegisteredType1Mask = original.RegisteredType1Mask;
		CurrentDamageMultiplier = original.CurrentDamageMultiplier;
		Association = original.Association;
		SelectedSlotFilter = original.SelectedSlotFilter;
		Stable = original.Stable;
		Reserved = original.Reserved;
		RejectedType1Filter = original.RejectedType1Filter;
		RejectedType1Slot = original.RejectedType1Slot;
		RejectedType1DamageMultiplier = original.RejectedType1DamageMultiplier;
	}
}
