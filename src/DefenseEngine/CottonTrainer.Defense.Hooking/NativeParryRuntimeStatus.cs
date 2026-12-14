using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeParryRuntimeStatus(bool Readable, bool Unknown, string? UnknownReason, uint? Revision, uint? Stage, string StageName, uint? Reason, string ReasonName, uint? Flags, ulong? Calls, ulong? Generation, ulong? InputUpdate, ulong? Writes, ulong? Overwrites, ulong? Cancelled, ulong? Attempts, ulong? ReleaseCount, ulong? RepressCount, ulong? ResetCount, ulong? LastOwnerSource, ulong? LastOwnerCollision, ulong? LastOwnerEpoch, ulong? LastOwnerToken, NativeParryRuntimeBudget? GuardOwner, NativeParryRuntimeLease? Lease, ulong? NextReceipt, IReadOnlyList<NativeParryRuntimeBudget> Budgets, IReadOnlyList<NativeParryRuntimeReceipt> Receipts, ulong InvalidSlots = 0uL)
{
	public bool Published
	{
		get
		{
			uint? revision = Revision;
			if (revision.HasValue)
			{
				return revision.GetValueOrDefault() != 0;
			}
			return false;
		}
	}

	public IReadOnlyList<string> FlagNames
	{
		get
		{
			List<string> list = new List<string>();
			if ((Flags.GetValueOrDefault() & 1) != 0)
			{
				list.Add("resource_reference");
			}
			if ((Flags.GetValueOrDefault() & 2) != 0)
			{
				list.Add("actual_guard_state");
			}
			if ((Flags.GetValueOrDefault() & 4) != 0)
			{
				list.Add("budget_spent");
			}
			if ((Flags.GetValueOrDefault() & 8) != 0)
			{
				list.Add("real_up_observed");
			}
			if ((Flags.GetValueOrDefault() & 0x10) != 0)
			{
				list.Add("edge_requested");
			}
			if ((Flags.GetValueOrDefault() & 0x20) != 0)
			{
				list.Add("window_reset");
			}
			if ((Flags.GetValueOrDefault() & 0x40) != 0)
			{
				list.Add("experiment");
			}
			if ((Flags.GetValueOrDefault() & 0x80) != 0)
			{
				list.Add("unknown");
			}
			if ((Flags.GetValueOrDefault() & 0x100) != 0)
			{
				list.Add("raw_input_known");
			}
			if ((Flags.GetValueOrDefault() & 0x200) != 0)
			{
				list.Add("raw_input_manual");
			}
			if ((Flags.GetValueOrDefault() & 0x400) != 0)
			{
				list.Add("final_receipt");
			}
			if ((Flags.GetValueOrDefault() & 0x800) != 0)
			{
				list.Add("receipt_replaced");
			}
			return list;
		}
	}

	public bool Empty
	{
		get
		{
			bool flag = Readable && !Unknown && Stage == 0 && Reason == 0 && (Flags & 0xFFFFFFBFu) == 0 && Calls == 0;
			if (flag)
			{
				ulong? generation = Generation;
				bool flag2 = ((!generation.HasValue || generation.GetValueOrDefault() == 0L) ? true : false);
				flag = flag2;
			}
			bool flag3 = flag;
			if (flag3)
			{
				ulong? generation = InputUpdate;
				bool flag2 = ((!generation.HasValue || generation.GetValueOrDefault() == 0L) ? true : false);
				flag3 = flag2;
			}
			if (flag3 && Writes == 0 && Overwrites == 0 && Cancelled == 0 && Attempts == 0 && ReleaseCount == 0 && RepressCount == 0 && ResetCount == 0 && (object)GuardOwner == null && (object)Lease == null && NextReceipt == 0 && Budgets.Count == 0)
			{
				return Receipts.Count == 0;
			}
			return false;
		}
	}

	public const uint HeaderKnownFlagMask = 4095u;

	public static NativeParryRuntimeStatus Unavailable(string reason)
	{
		return new NativeParryRuntimeStatus(Readable: false, Unknown: true, reason, null, null, "unknown", null, "unknown", null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, Array.Empty<NativeParryRuntimeBudget>(), Array.Empty<NativeParryRuntimeReceipt>(), 0uL);
	}

	internal static NativeParryRuntimeStatus UnknownTail(string reason, bool readable = true, uint? revision = null)
	{
		return Unavailable(reason)with
		{
			Readable = readable,
			Revision = revision
		};
	}

	[CompilerGenerated]
	private NativeParryRuntimeStatus(NativeParryRuntimeStatus original)
	{
		Readable = original.Readable;
		Unknown = original.Unknown;
		UnknownReason = original.UnknownReason;
		Revision = original.Revision;
		Stage = original.Stage;
		StageName = original.StageName;
		Reason = original.Reason;
		ReasonName = original.ReasonName;
		Flags = original.Flags;
		Calls = original.Calls;
		Generation = original.Generation;
		InputUpdate = original.InputUpdate;
		Writes = original.Writes;
		Overwrites = original.Overwrites;
		Cancelled = original.Cancelled;
		Attempts = original.Attempts;
		ReleaseCount = original.ReleaseCount;
		RepressCount = original.RepressCount;
		ResetCount = original.ResetCount;
		LastOwnerSource = original.LastOwnerSource;
		LastOwnerCollision = original.LastOwnerCollision;
		LastOwnerEpoch = original.LastOwnerEpoch;
		LastOwnerToken = original.LastOwnerToken;
		GuardOwner = original.GuardOwner;
		Lease = original.Lease;
		NextReceipt = original.NextReceipt;
		Budgets = original.Budgets;
		Receipts = original.Receipts;
		InvalidSlots = original.InvalidSlots;
	}
}
