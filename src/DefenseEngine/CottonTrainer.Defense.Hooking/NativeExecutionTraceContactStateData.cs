using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeExecutionTraceContactStateData(uint Quality, ulong? PrimaryModifier, ulong? Definition, ulong? MoveHash, ulong? MovePointer, ulong? ArrowInstance, ulong? ArrowHandle, ulong? ArrowPayload, ulong? ArrowThread, ulong? ArrowScopeToken, ulong? HitPointer, IReadOnlyList<ulong>? Pending, IReadOnlyList<ulong?>? MoveClockRaw, IReadOnlyList<ulong?>? RegisteredSlotPointers, IReadOnlyList<byte?>? RegisteredSlotTypes, float?[] PlayerWorld, uint? MoveSequence, uint? MoveFlags, uint RegisteredSlotMask, uint MoveClockQuality, uint ArrowQuality, bool ArrowLinkKnown)
{
	public string MoveClockClaim => "raw_move_clock_fields_not_normalized_time";

	public string ArrowAssociation
	{
		get
		{
			if (!ArrowLinkKnown)
			{
				return "unknown_no_strict_native_arrow_scope_match";
			}
			return "exact_same_thread_contact_predict_consume_hit_payload_scope";
		}
	}

	public const uint PrimaryPresent = 1u;

	public const uint DefinitionPresent = 2u;

	public const uint MoveHashPresent = 4u;

	public const uint MovePointerPresent = 8u;

	public const uint SequencePresent = 16u;

	public const uint MoveFlagsPresent = 32u;

	public const uint PendingPresent = 64u;

	public const uint MoveClockPresent = 128u;

	public const uint SlotsPresent = 256u;

	public const uint PlayerWorldPresent = 512u;

	public const uint ArrowInstancePresent = 1024u;

	public const uint ArrowHandlePresent = 2048u;

	public const uint ArrowPayloadPresent = 4096u;

	public const uint ArrowThreadPresent = 8192u;

	public const uint ArrowScopePresent = 16384u;

	public const uint ArrowLinkPresent = 32768u;

	[CompilerGenerated]
	private NativeExecutionTraceContactStateData(NativeExecutionTraceContactStateData original)
	{
		Quality = original.Quality;
		PrimaryModifier = original.PrimaryModifier;
		Definition = original.Definition;
		MoveHash = original.MoveHash;
		MovePointer = original.MovePointer;
		ArrowInstance = original.ArrowInstance;
		ArrowHandle = original.ArrowHandle;
		ArrowPayload = original.ArrowPayload;
		ArrowThread = original.ArrowThread;
		ArrowScopeToken = original.ArrowScopeToken;
		HitPointer = original.HitPointer;
		Pending = original.Pending;
		MoveClockRaw = original.MoveClockRaw;
		RegisteredSlotPointers = original.RegisteredSlotPointers;
		RegisteredSlotTypes = original.RegisteredSlotTypes;
		PlayerWorld = original.PlayerWorld;
		MoveSequence = original.MoveSequence;
		MoveFlags = original.MoveFlags;
		RegisteredSlotMask = original.RegisteredSlotMask;
		MoveClockQuality = original.MoveClockQuality;
		ArrowQuality = original.ArrowQuality;
		ArrowLinkKnown = original.ArrowLinkKnown;
	}
}
