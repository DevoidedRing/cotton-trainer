using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeWaveAppendEntry(ulong Sequence, ulong Thread, ulong Manager, ulong ProducerRequest, ulong QueueCell, ulong ObservedEpoch, ulong PublishedEpoch, ulong Handle, ulong Config, uint BeforeCount, uint AfterCount, uint Flags, bool Collecting, uint Revision, ulong BirthInstance, ulong BirthEpoch, ulong BirthRequest, IReadOnlyList<float?> Transform, IReadOnlyList<float?> SourceWorld, IReadOnlyList<byte> CopiedFields, ulong CallerReturnAddress = 0uL)
{
	public bool AppendCandidate => (Flags & 1) != 0;

	public bool Pending => (Flags & 0x80000000u) != 0;

	public bool AttributionAmbiguous => (Flags & 0x70) != 0;

	public bool ConcurrentCall => (Flags & 0x10) != 0;

	public bool ReusedCellGeneration => (Flags & 0x20) != 0;

	public bool UsedOriginalFallback => (Flags & 0x40) != 0;

	public bool BirthPending
	{
		get
		{
			if (Pending)
			{
				return (Flags & 8) != 0;
			}
			return false;
		}
	}

	public bool AppendConfirmed
	{
		get
		{
			if (AppendCandidate && !Pending)
			{
				return !AttributionAmbiguous;
			}
			return false;
		}
	}

	public bool PreCountValid => (Flags & 2) == 0;

	public bool ExactQueueCopyConfirmed
	{
		get
		{
			if ((Flags & 4) == 0)
			{
				return AppendConfirmed;
			}
			return false;
		}
	}

	public bool BirthMatched
	{
		get
		{
			if ((Flags & 8) != 0 && !Pending && !AttributionAmbiguous && BirthInstance != 0L)
			{
				return BirthRequest == QueueCell;
			}
			return false;
		}
	}

	public byte? DirectionByte
	{
		get
		{
			if (!AppendConfirmed || CopiedFields.Count <= 176)
			{
				return null;
			}
			return CopiedFields[176];
		}
	}

	public string CallerReturnAddressStatus
	{
		get
		{
			if (CallerReturnAddress != 0L)
			{
				return "captured_original_entry_return_address_not_source_identity";
			}
			return "unknown_or_legacy_receipt";
		}
	}

	[JsonIgnore]
	public ulong CallerImageBase { get; init; }

	public ulong? CallerReturnRva
	{
		get
		{
			if (CallerImageBase == 0L || CallerReturnAddress < CallerImageBase || CallerReturnAddress - CallerImageBase >= 110977024)
			{
				return null;
			}
			return CallerReturnAddress - CallerImageBase;
		}
	}
}
