using System;
using System.Collections.Generic;
using System.Linq;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense.Logging;

internal sealed class NativeRefreshBoundaryJournal
{
	private readonly Action<string, object> _emit;

	private ulong _cursor;

	private ulong _writes;

	private readonly Dictionary<uint, string> _states = new Dictionary<uint, string>(32);

	private (ulong Overwrites, ulong Dropped, bool ReadUnstable, uint Malformed)? _quality;

	internal NativeRefreshBoundaryJournal(Action<string, object> emit)
	{
		_emit = emit;
	}

	internal void Observe(NativeRefreshBoundaryStatus? status)
	{
		if ((object)status == null)
		{
			return;
		}
		if (status.Writes < _writes)
		{
			_cursor = 0uL;
			_quality = null;
			_states.Clear();
		}
		_writes = status.Writes;
		foreach (NativeRefreshBoundaryReceipt item in status.Records.OrderBy((NativeRefreshBoundaryReceipt row) => row.Ordinal))
		{
			if (item.Ordinal <= _cursor || item.Ordinal > status.Writes)
			{
				continue;
			}
			if (item.Ordinal > _cursor + 1)
			{
				_emit("native_refresh_boundary_quality", new
				{
					firstMissingOrdinal = _cursor + 1,
					lastMissingOrdinal = item.Ordinal - 1,
					claim = "unread_receipts_not_no_defense"
				});
			}
			_003C_003Ey__InlineArray37<object> buffer = default(_003C_003Ey__InlineArray37<object>);
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 0) = item.Player;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 1) = item.Input;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 2) = item.Source;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 3) = item.SourceGameObject;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 4) = item.Collision;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 5) = item.Snapshot;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 6) = item.MoveHash;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 7) = item.Target;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 8) = item.Sequence;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 9) = item.SourceKind;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 10) = string.Join(",", item.DynamicFacts);
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 11) = item.Stage;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 12) = item.Reason;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 13) = item.Before.Status;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 14) = item.Before.Eligibility;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 15) = item.Fresh.Status;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 16) = item.Fresh.Eligibility;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 17) = item.Before.SourceBody;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 18) = item.Before.TargetBody;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 19) = item.Before.SourcePart;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 20) = item.Before.TargetPart;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 21) = item.Fresh.SourceBody;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 22) = item.Fresh.TargetBody;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 23) = item.Fresh.SourcePart;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 24) = item.Fresh.TargetPart;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 25) = item.Heading.Phase;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 26) = item.Heading.ProofFlags;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 27) = item.GateBits;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 28) = item.WindowReason;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 29) = item.Flags;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 30) = item.PrimaryState;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 31) = item.PrimaryHash;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 32) = item.PrimarySequence;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 33) = item.QueueCount;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 34) = item.InputMask;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 35) = item.Pair.PoseFlags;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<_003C_003Ey__InlineArray37<object>, object>(ref buffer, 36) = item.Pair.VelocityModes;
			string text = string.Join("|", global::_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<_003C_003Ey__InlineArray37<object>, object>(in buffer, 37));
			if (!_states.TryGetValue(item.Slot, out string value) || value != text)
			{
				if (_states.Count == 32 && !_states.ContainsKey(item.Slot))
				{
					_states.Clear();
				}
				_states[item.Slot] = text;
				_emit("native_refresh_boundary", item.ToLogPayload());
			}
			_cursor = item.Ordinal;
		}
		(ulong, ulong, bool, uint) tuple = (status.Overwrites, status.Dropped, status.ReadUnstable, status.Malformed);
		(ulong, ulong, bool, uint)? quality = _quality;
		(ulong, ulong, bool, uint) tuple2 = tuple;
		bool hasValue = quality.HasValue;
		if (!hasValue)
		{
			goto IL_0575;
		}
		if (hasValue)
		{
			(ulong, ulong, bool, uint) valueOrDefault = quality.GetValueOrDefault();
			if (valueOrDefault.Item1 != tuple2.Item1 || valueOrDefault.Item2 != tuple2.Item2 || valueOrDefault.Item3 != tuple2.Item3 || valueOrDefault.Item4 != tuple2.Item4)
			{
				goto IL_0575;
			}
		}
		goto IL_05cf;
		IL_05cf:
		_quality = tuple;
		return;
		IL_0575:
		if (tuple.Item1 != 0L || tuple.Item2 != 0L || tuple.Item3 || tuple.Item4 != 0)
		{
			_emit("native_refresh_boundary_quality", new
			{
				Writes = status.Writes,
				Overwrites = status.Overwrites,
				Dropped = status.Dropped,
				ReadUnstable = status.ReadUnstable,
				Malformed = status.Malformed,
				policy = "32_private_receipts_by_stable_revision_and_ordinal_not_trace_ring",
				protectionSuccessProven = false,
				safeProven = false
			});
		}
		goto IL_05cf;
	}
}
