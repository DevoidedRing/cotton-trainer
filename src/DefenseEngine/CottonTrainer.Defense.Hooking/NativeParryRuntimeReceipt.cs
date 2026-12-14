using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeParryRuntimeReceipt(ulong Serial, ulong? Epoch, ulong? InputUpdate, ulong? Token, ulong? Generation, ulong? Player, ulong? Input, ulong? Source, ulong? GameObject, ulong? Collision, ulong? Branch, ulong? Definition, uint SourceSequence, uint PlayerSequence, uint Stage, string StageName, uint Reason, string ReasonName, uint Flags, uint? BudgetSlot, float? ReferenceOn, float? ReferenceOff, float? ContactBegin, float? ContactEnd, string SourceFamily)
{
	public bool FirstStartup => (Flags & 0x2000) != 0;

	public bool SameActiveSource => (Flags & 0x4000) != 0;

	public bool RepressQueryClaimed => (Flags & 0x8000) != 0;

	public IReadOnlyList<string> FlagNames
	{
		get
		{
			bool firstStartup = FirstStartup;
			bool sameActiveSource = SameActiveSource;
			bool repressQueryClaimed = RepressQueryClaimed;
			if (!firstStartup)
			{
				if (sameActiveSource)
				{
					if (repressQueryClaimed)
					{
						return new _003C_003Ez__ReadOnlyArray<string>(new string[2] { "same_active_source", "repress_query_claimed" });
					}
					return new _003C_003Ez__ReadOnlySingleElementList<string>("same_active_source");
				}
				if (repressQueryClaimed)
				{
					return new _003C_003Ez__ReadOnlySingleElementList<string>("repress_query_claimed");
				}
				return Array.Empty<string>();
			}
			return new _003C_003Ez__ReadOnlySingleElementList<string>("first_startup");
		}
	}

	public bool ActualGuard => (Flags & 2) != 0;

	public bool WindowReset => (Flags & 0x20) != 0;

	public string EvidenceMeaning
	{
		get
		{
			if (!FirstStartup)
			{
				return "native_parry_lifecycle_receipt_not_protection_or_parry_verdict";
			}
			return "prospective_startup_resource_reference_only_not_current_protection_or_parry";
		}
	}

	public uint UnknownFlags => Flags & 0xFFFF0000u;

	public const uint KnownFlagMask = 65535u;

	[CompilerGenerated]
	private NativeParryRuntimeReceipt(NativeParryRuntimeReceipt original)
	{
		Serial = original.Serial;
		Epoch = original.Epoch;
		InputUpdate = original.InputUpdate;
		Token = original.Token;
		Generation = original.Generation;
		Player = original.Player;
		Input = original.Input;
		Source = original.Source;
		GameObject = original.GameObject;
		Collision = original.Collision;
		Branch = original.Branch;
		Definition = original.Definition;
		SourceSequence = original.SourceSequence;
		PlayerSequence = original.PlayerSequence;
		Stage = original.Stage;
		StageName = original.StageName;
		Reason = original.Reason;
		ReasonName = original.ReasonName;
		Flags = original.Flags;
		BudgetSlot = original.BudgetSlot;
		ReferenceOn = original.ReferenceOn;
		ReferenceOff = original.ReferenceOff;
		ContactBegin = original.ContactBegin;
		ContactEnd = original.ContactEnd;
		SourceFamily = original.SourceFamily;
	}
}
