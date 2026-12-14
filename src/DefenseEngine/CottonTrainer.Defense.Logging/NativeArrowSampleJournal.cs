using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using System.Threading.Tasks;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense.Logging;

internal sealed class NativeArrowSampleJournal : IDisposable
{
	private readonly record struct QualitySnapshot(ulong NativeSequenceGaps, ulong NativeOverwrites, ulong NativeDropped, ulong NativeScopeDrops, ulong NativeMalformed, bool ReadUnstableObserved, ulong IncompleteIdentityRecords, ulong UnknownIdentityRecords, ulong JournalQueueDrops);

	private const int QueueCapacity = 128;

	private const int MaxFileBytes = 1048576;

	private const int MaxFiles = 4;

	private const int MaxLineBytes = 32768;

	private const int MaxRawBytes = 224;

	private readonly string _directory;

	private readonly string _stem;

	private readonly int _processId;

	private readonly ProductLogQuota? _productQuota;

	private readonly Channel<string> _writes = Channel.CreateBounded<string>(new BoundedChannelOptions(128)
	{
		SingleReader = true,
		SingleWriter = true,
		FullMode = BoundedChannelFullMode.Wait
	});

	private readonly Task _writer;

	private ulong _cursor;

	private ulong _nativeGapEvents;

	private ulong _nativeOverwrites;

	private ulong _nativeDroppedTotal;

	private ulong _nativeScopeDrops;

	private ulong _nativeMalformed;

	private ulong _incompleteIdentityRecords;

	private ulong _unknownIdentityRecords;

	private ulong _journalQueueDrops;

	private bool _readUnstableObserved;

	private long _lastQualityEmitAt;

	private int _part = 1;

	private long _partBytes;

	private bool _disposed;

	private bool _disabled;

	private QualitySnapshot _lastQuality;

	internal string? LastError { get; private set; }

	internal ulong JournalQueueDrops => _journalQueueDrops;

	internal NativeArrowSampleJournal(string? researchDirectory, int gameProcessId, ProductLogQuota? productQuota = null)
	{
		_directory = Path.Combine(researchDirectory ?? TrainerLogPaths.ResearchLogDirectory, "arrow-sampler");
		_processId = gameProcessId;
		_productQuota = productQuota;
		_stem = $"native-arrow-sampler-{DateTime.Now:yyyyMMdd-HHmmss}-{gameProcessId}-{Guid.NewGuid():N}";
		_writer = Task.Run((Func<Task?>)WriteAsync);
		Enqueue(new
		{
			schema = "native-arrow-sampler-v1",
			kind = "sampler_started",
			capturedAt = DateTimeOffset.Now,
			gameProcessId = _processId,
			limits = new
			{
				queueCapacity = 128,
				maxFileBytes = 1048576,
				maxRetainedFiles = 4,
				maxLineBytes = 32768,
				maxRawBytes = 224,
				contactBytes = 118,
				predictBytes = 224,
				forecastFilterBytes = 192,
				birthFlightBytes = 224,
				birthKind0InputBytes = 160,
				forecastRecentRecords = 32,
				forecastMaxRecordsPerEpoch = 32,
				forecastRepeatSampleEpochs = 16
			},
			policy = new
			{
				samplerSubmitsNoInput = true,
				noCrossEventJoin = true,
				sameHitProven = false,
				guardSameHitEvidence = "unavailable",
				diagnosticRecordsAreChangeAndPeriodicSamples = true,
				notEveryCallbackPersisted = true,
				birthAndForecastSharePerEpochBudget = true
			}
		});
	}

	internal void Observe(NativeArrowSamplerStatus? status, long nowMilliseconds)
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		bool flag = _disposed || _disabled || !(status?.Bound ?? false);
		if (!flag)
		{
			int capacity = status.Capacity;
			bool flag2 = ((capacity < 1 || capacity > 4096) ? true : false);
			flag = flag2;
		}
		if (flag)
		{
			return;
		}
		ulong publishedSeq = status.PublishedSeq;
		ulong dropped = status.Dropped;
		_nativeOverwrites = Math.Max(_nativeOverwrites, status.Overwritten);
		_nativeScopeDrops = Math.Max(_nativeScopeDrops, status.ScopeDrops);
		_nativeMalformed = Math.Max(_nativeMalformed, status.Malformed);
		_nativeDroppedTotal = Math.Max(_nativeDroppedTotal, dropped);
		if (status.ReadUnstable)
		{
			_readUnstableObserved = true;
		}
		ulong num = _cursor + 1;
		foreach (NativeArrowSamplerRecord item in status.Records.OrderBy((NativeArrowSamplerRecord item) => item.Sequence))
		{
			if (item.Sequence == 0L || item.Sequence <= _cursor || item.Sequence > status.ReadSeq)
			{
				continue;
			}
			if (item.Sequence > num)
			{
				_nativeGapEvents += item.Sequence - num;
			}
			num = item.Sequence + 1;
			if (!item.IdentityComplete)
			{
				_incompleteIdentityRecords++;
			}
			switch (item.IdentityStatus)
			{
			case "unknown":
			case "candidate":
			case "ambiguous":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				_unknownIdentityRecords++;
			}
			if (!IsArrowContext(item.Kind))
			{
				continue;
			}
			if (item.DataLength > 224)
			{
				_incompleteIdentityRecords++;
				continue;
			}
			int dataLength = (int)item.DataLength;
			int num2 = item.Kind switch
			{
				NativeArrowSamplerKind.Contact => 118, 
				NativeArrowSamplerKind.Predict => 224, 
				NativeArrowSamplerKind.ForecastContactFilter => 192, 
				NativeArrowSamplerKind.BirthFlight => 224, 
				NativeArrowSamplerKind.BirthKind0Input => 160, 
				NativeArrowSamplerKind.ScanReceipt => 224, 
				_ => 0, 
			};
			if (item.Kind switch
			{
				NativeArrowSamplerKind.Contact => dataLength switch
				{
					118 => (item.Quality & 1) != 0, 
					0 => (item.Quality & 1) == 0, 
					_ => false, 
				}, 
				NativeArrowSamplerKind.Predict => dataLength switch
				{
					224 => (item.Quality & 0x800) != 0, 
					0 => (item.Quality & 0x800) == 0, 
					_ => false, 
				}, 
				NativeArrowSamplerKind.Consume => dataLength == 0, 
				NativeArrowSamplerKind.ForecastContactFilter => dataLength == 192 && item.CallsiteRva == 0 && (item.Quality & 0x2000000) != 0 && item.ReturnValue <= uint.MaxValue, 
				NativeArrowSamplerKind.BirthFlight => dataLength == 224 && item.CallsiteRva == 0 && (item.Quality & 0x4000000) != 0 && item.ReturnValue <= 1, 
				NativeArrowSamplerKind.BirthKind0Input => dataLength == 160 && item.CallsiteRva == 0 && (item.Quality & 0x8000000) != 0 && item.ReturnValue <= 1, 
				NativeArrowSamplerKind.ScanReceipt => dataLength == 224 && item.CallsiteRva == 0 && BitConverter.ToUInt32(item.Raw, 0) == 827540289 && BitConverter.ToUInt32(item.Raw, 4) == 1, 
				_ => false, 
			} && dataLength <= num2 && dataLength <= 224)
			{
				byte[] raw = item.Raw;
				if (dataLength == ((raw != null) ? raw.Length : 0) && (num2 != 0 || dataLength == 0))
				{
					if (item.Kind == NativeArrowSamplerKind.ForecastContactFilter)
					{
						WriteForecastFilter(item, nowMilliseconds);
						continue;
					}
					if (item.Kind == NativeArrowSamplerKind.BirthFlight)
					{
						WriteBirthFlight(item, nowMilliseconds);
						continue;
					}
					if (item.Kind == NativeArrowSamplerKind.BirthKind0Input)
					{
						WriteBirthKind0Input(item, nowMilliseconds);
						continue;
					}
					if (item.Kind == NativeArrowSamplerKind.ScanReceipt)
					{
						WriteManagerRosterReceipt(item, nowMilliseconds);
						continue;
					}
					var payload = new
					{
						schema = "native-arrow-sampler-v1",
						kind = "arrow_sample",
						capturedAt = DateTimeOffset.Now,
						gameProcessId = _processId,
						pollMilliseconds = nowMilliseconds,
						Sequence = item.Sequence,
						ThreadId = item.ThreadId,
						ScopeToken = item.ScopeToken,
						Kind = item.Kind,
						CallsiteRva = item.CallsiteRva,
						identity = new
						{
							Identity = item.Identity,
							Arrow = item.Arrow,
							Handle = item.Handle,
							Source = item.Source,
							SourceGameObject = item.SourceGameObject,
							Target = item.Target,
							Collision = item.Collision,
							exactKey = item.IdentityComplete,
							scopeAvailable = item.ScopeAvailable,
							IdentityStatus = item.IdentityStatus,
							joinPolicy = "record_only_no_cross_event_join",
							sameHitProven = false
						},
						Arg0 = item.Arg0,
						Arg1 = item.Arg1,
						ReturnValue = item.ReturnValue,
						predictReturn = ((item.Kind == NativeArrowSamplerKind.Predict && (item.Quality & 0x1000) != 0) ? FiniteFloat(item.PredictBits) : ((float?)null)),
						resultBefore = ((item.Kind == NativeArrowSamplerKind.Consume && (item.Quality & 0x2000) != 0) ? new uint?(item.ResultBefore) : ((uint?)null)),
						resultAfter = ((item.Kind == NativeArrowSamplerKind.Consume && (item.Quality & 0x4000) != 0) ? new uint?(item.ResultAfter) : ((uint?)null)),
						Quality = item.Quality,
						guardEvidence = new
						{
							sameScopeRecordAvailable = !status.GuardSameScopeUnavailable,
							linkedToThisEvent = false,
							sameHitProven = false
						},
						rawLength = dataLength,
						rawHex = ((dataLength == 0) ? null : Convert.ToHexString(item.Raw))
					};
					Enqueue(payload);
					continue;
				}
			}
			_incompleteIdentityRecords++;
		}
		if (status.ReadSeq >= num)
		{
			_nativeGapEvents += status.ReadSeq - num + 1;
		}
		_cursor = Math.Max(_cursor, status.ReadSeq);
		QualitySnapshot qualitySnapshot = new QualitySnapshot(_nativeGapEvents, _nativeOverwrites, _nativeDroppedTotal, _nativeScopeDrops, _nativeMalformed, _readUnstableObserved, _incompleteIdentityRecords, _unknownIdentityRecords, _journalQueueDrops);
		if (qualitySnapshot != _lastQuality && (nowMilliseconds - _lastQualityEmitAt >= 1000 || _lastQualityEmitAt == 0L))
		{
			_lastQuality = qualitySnapshot;
			_lastQualityEmitAt = nowMilliseconds;
			Enqueue(new
			{
				schema = "native-arrow-sampler-v1",
				kind = "sampler_quality",
				capturedAt = DateTimeOffset.Now,
				gameProcessId = _processId,
				cursor = _cursor,
				publishedSequence = publishedSeq,
				Capacity = status.Capacity,
				nativeDropped = dropped,
				scopeDrops = status.ScopeDrops,
				readSequence = status.ReadSeq,
				readUnstable = status.ReadUnstable,
				malformed = status.Malformed,
				quality = qualitySnapshot
			});
		}
	}

	private static bool IsArrowContext(NativeArrowSamplerKind kind)
	{
		if (kind - 1 <= NativeArrowSamplerKind.BirthKind0Input)
		{
			return true;
		}
		return false;
	}

	private void WriteManagerRosterReceipt(NativeArrowSamplerRecord sample, long nowMilliseconds)
	{
		byte[] raw = sample.Raw;
		uint num = U(8);
		bool num2 = U(12) != 0;
		DateTimeOffset now = DateTimeOffset.Now;
		int processId = _processId;
		ulong sequence = sample.Sequence;
		ulong manager = U64(16);
		ulong scan = U64(24);
		ulong epoch = U64(32);
		ulong arrow = sample.Arrow;
		ulong handle = sample.Handle;
		ulong config = U64(40);
		ulong collision = U64(48);
		ulong arrowGameObject = U64(56);
		ulong preReadSourceRef = U64(64);
		ulong preReadTargetRef = U64(72);
		ulong sourceCreature = U64(80);
		ulong sourceGameObject = U64(88);
		ulong targetCreature = U64(96);
		ulong targetGameObject = U64(104);
		ulong preReadHandle = U64(128);
		ulong preReadConfig = U64(136);
		ulong resolverSourceRef = U64(144);
		ulong resolverTargetRef = U64(152);
		bool pendingKill = num2;
		uint fieldsRead = U(112);
		bool completeManagerRoster = U(116) == 1;
		bool finalRowState = U(120) == 1;
		Enqueue(new
		{
			schema = "native-arrow-manager-roster-v1",
			kind = "arrow_manager_roster_receipt",
			capturedAt = now,
			gameProcessId = processId,
			pollMilliseconds = nowMilliseconds,
			Sequence = sequence,
			manager = manager,
			scan = scan,
			epoch = epoch,
			arrow = arrow,
			fullHandle = handle,
			config = config,
			collision = collision,
			arrowGameObject = arrowGameObject,
			preReadSourceRef = preReadSourceRef,
			preReadTargetRef = preReadTargetRef,
			sourceCreature = sourceCreature,
			sourceGameObject = sourceGameObject,
			targetCreature = targetCreature,
			targetGameObject = targetGameObject,
			preReadHandle = preReadHandle,
			preReadConfig = preReadConfig,
			resolverSourceRef = resolverSourceRef,
			resolverTargetRef = resolverTargetRef,
			pendingKill = pendingKill,
			fieldsRead = fieldsRead,
			completeManagerRoster = completeManagerRoster,
			finalRowState = finalRowState,
			skipReason = num switch
			{
				1u => "pending_kill", 
				2u => "config_missing", 
				3u => "handle_missing", 
				4u => "arrow_game_object_missing", 
				5u => (U64(64) == 0L) ? "source_ref_empty" : "source_unresolved", 
				6u => "source_game_object_missing", 
				7u => "source_is_player", 
				8u => "source_target_gate_rejected", 
				9u => "target_not_player", 
				10u => "world_read_rejected", 
				11u => "passed_scan_filters", 
				4294967294u => "absent_from_complete_manager_roster", 
				_ => "unknown", 
			},
			resolverPresenceKnown = ((U(112) & 0x60) != 0),
			admittedToDefense = false,
			submitsInput = false,
			Quality = sample.Quality,
			rawLength = 224,
			rawHex = Convert.ToHexString(raw)
		});
		uint U(int offset)
		{
			return BitConverter.ToUInt32(raw, offset);
		}
		ulong U64(int offset)
		{
			return BitConverter.ToUInt64(raw, offset);
		}
	}

	private void WriteBirthKind0Input(NativeArrowSamplerRecord sample, long nowMilliseconds)
	{
		byte[] raw = sample.Raw;
		uint quality = U(120);
		DateTimeOffset now = DateTimeOffset.Now;
		int processId = _processId;
		ulong sequence = sample.Sequence;
		ulong threadId = sample.ThreadId;
		NativeArrowSamplerKind kind = sample.Kind;
		uint callsiteRva = sample.CallsiteRva;
		var identity = new
		{
			Identity = sample.Identity,
			Arrow = sample.Arrow,
			Handle = sample.Handle,
			Source = sample.Source,
			SourceGameObject = sample.SourceGameObject,
			sourceGameObjectRole = "shooter",
			Target = sample.Target,
			targetRole = "creature",
			Collision = sample.Collision,
			exactKey = sample.IdentityComplete,
			IdentityStatus = sample.IdentityStatus,
			queryScopeToken = sample.ScopeToken,
			queryScopeRole = "ranged_scan_batch",
			identityFencePassed = (sample.ReturnValue == 1),
			actualContactScopeAvailable = false,
			sameHitProven = false
		};
		uint quality2 = sample.Quality;
		uint inputQuality = quality;
		uint readinessReason = U(124);
		string readinessName = BirthReadinessName(U(124));
		ulong arg = sample.Arg0;
		ulong arg2 = sample.Arg1;
		ulong hitFlags = ((ulong)sample.ResultAfter << 32) | sample.ResultBefore;
		string nodeRawHex = (Has(1u) ? Convert.ToHexString(raw.AsSpan(0, 72)) : null);
		string aimRawHex = (Has(2u) ? Convert.ToHexString(raw.AsSpan(72, 21)) : null);
		bool aimNotConsumedByCurrentBranch = Has(256u);
		var jointGate = new
		{
			knownBits = raw[95],
			emissionPresent = ((raw[95] == 0) ? ((bool?)null) : new bool?((raw[95] & 1) != 0)),
			emissionFlags54 = (((raw[95] & 0x10) != 0) ? new byte?(raw[93]) : ((byte?)null)),
			arrowCacheFlag1A4 = ((raw[95] == 0) ? ((byte?)null) : new byte?(raw[94])),
			nameNonEmpty = (((raw[95] & 0x20) != 0) ? new bool?((raw[95] & 2) != 0) : ((bool?)null)),
			componentNonZero = (((raw[95] & 0x40) != 0) ? new bool?((raw[95] & 4) != 0) : ((bool?)null)),
			cacheMatrixFinite = (((raw[95] & 0x80) != 0) ? new bool?((raw[95] & 8) != 0) : ((bool?)null)),
			historicalPaddingZeroMeansUnknown = true,
			uncachedJointIndexIncluded = false
		};
		ulong aimPointer = U64(128);
		ulong sourceReference = U64(136);
		ulong activeNode = U64(144);
		float?[] creatorVelocity = (Has(4u) ? Vector(96) : null);
		float? age = (Has(8u) ? F(112) : ((float?)null));
		float? nativeDelta = (Has(8u) ? F(116) : ((float?)null));
		byte? directionSelector = (Has(1u) ? new byte?(raw[0]) : ((byte?)null));
		uint projectionReason = U(156);
		Enqueue(new
		{
			schema = "native-arrow-birth-kind0-input-v1",
			kind = "arrow_birth_kind0_input",
			capturedAt = now,
			gameProcessId = processId,
			pollMilliseconds = nowMilliseconds,
			Sequence = sequence,
			ThreadId = threadId,
			Kind = kind,
			CallsiteRva = callsiteRva,
			identity = identity,
			Quality = quality2,
			inputQuality = inputQuality,
			readinessReason = readinessReason,
			readinessName = readinessName,
			epoch = arg,
			scan = arg2,
			hitFlags = hitFlags,
			input = new
			{
				nodeRawHex = nodeRawHex,
				aimRawHex = aimRawHex,
				aimNotConsumedByCurrentBranch = aimNotConsumedByCurrentBranch,
				jointGate = jointGate,
				aimPointer = aimPointer,
				sourceReference = sourceReference,
				activeNode = activeNode,
				creatorVelocity = creatorVelocity,
				creatorVelocityRole = "before_native_creator_target_refresh",
				age = age,
				nativeDelta = nativeDelta,
				directionSelector = directionSelector,
				projectionReason = projectionReason,
				projectionName = U(156) switch
				{
					0u => "not_evaluated", 
					1u => "native_projection_ok", 
					2u => "invalid_input", 
					3u => "random_aim", 
					4u => "joint_unknown", 
					5u => "entry_sound_proximity_unverified", 
					6u => "nonpositive_initial_magnitude", 
					7u => "external_velocity_unknown", 
					8u => "emission_refresh_unknown", 
					9u => "joint_source_unknown", 
					10u => "emission_read_unknown", 
					_ => "unknown", 
				},
				pureHelperEligible = (Has(32u) && sample.PredictBits == 1),
				pureHelperCalled = Has(64u),
				privateResultFinite = Has(128u),
				behaviorAcceptanceProven = false,
				damageAvoidanceProven = false
			},
			rawLength = 160,
			rawHex = Convert.ToHexString(raw)
		});
		float? F(int offset)
		{
			return FiniteFloat(U(offset));
		}
		bool Has(uint bits)
		{
			return (quality & bits) == bits;
		}
		uint U(int offset)
		{
			return BitConverter.ToUInt32(raw, offset);
		}
		ulong U64(int offset)
		{
			return BitConverter.ToUInt64(raw, offset);
		}
		float?[] Vector(int offset)
		{
			return new float?[4]
			{
				F(offset),
				F(offset + 4),
				F(offset + 8),
				F(offset + 12)
			};
		}
	}

	private void WriteBirthFlight(NativeArrowSamplerRecord sample, long nowMilliseconds)
	{
		byte[] raw = sample.Raw;
		uint quality = U(60);
		uint num = U(212);
		bool flag = Has(128u);
		Enqueue(new
		{
			schema = "native-arrow-birth-flight-v1",
			kind = "arrow_birth_flight",
			capturedAt = DateTimeOffset.Now,
			gameProcessId = _processId,
			pollMilliseconds = nowMilliseconds,
			Sequence = sample.Sequence,
			ThreadId = sample.ThreadId,
			Kind = sample.Kind,
			CallsiteRva = sample.CallsiteRva,
			identity = new
			{
				Identity = sample.Identity,
				Arrow = sample.Arrow,
				Handle = sample.Handle,
				Source = sample.Source,
				SourceGameObject = sample.SourceGameObject,
				sourceGameObjectRole = "shooter",
				Target = sample.Target,
				targetRole = "creature",
				Collision = sample.Collision,
				exactKey = sample.IdentityComplete,
				IdentityStatus = sample.IdentityStatus,
				queryScopeToken = sample.ScopeToken,
				queryScopeRole = "ranged_scan_batch",
				actualContactScopeAvailable = false,
				sameHitProven = false,
				identityFencePassed = (sample.ReturnValue == 1),
				scanReferencesMatch = Has(512u)
			},
			Quality = sample.Quality,
			readQuality = quality,
			readinessReason = num,
			readinessName = BirthReadinessName(num),
			epoch = sample.Arg0,
			scan = sample.Arg1,
			hitFlags = (((ulong)sample.ResultAfter << 32) | sample.ResultBefore),
			born = new
			{
				config = (Has(1u) ? new ulong?(U64(0)) : ((ulong?)null)),
				flightArray = (Has(2u) ? new ulong?(U64(8)) : ((ulong?)null)),
				activeFlightNode = (Has(4u) ? new ulong?(U64(16)) : ((ulong?)null)),
				sourceReference = (Has(1u) ? new ulong?(U64(24)) : ((ulong?)null)),
				targetReference = (Has(1u) ? new ulong?(U64(32)) : ((ulong?)null)),
				optionalAim = (Has(1u) ? new ulong?(U64(40)) : ((ulong?)null)),
				optionalAimParametersNotConsumed = Has(8192u),
				flightIndex = (Has(1u) ? new uint?(U(48)) : ((uint?)null)),
				entryFlag = (Has(1u) ? new uint?(U(52)) : ((uint?)null)),
				flightKind = (Has(8u) ? new uint?(U(56)) : ((uint?)null)),
				directionSelector = (Has(8u) ? new uint?(sample.PredictBits) : ((uint?)null)),
				speed = (Has(8u) ? F(64) : ((float?)null)),
				age = (Has(1u) ? F(68) : ((float?)null)),
				target = (Has(1u) ? Vector(72) : null),
				targetOffset = (Has(1u) ? Vector(88) : null),
				origin = (Has(1u) ? Vector(104) : null),
				current = (Has(1u) ? Vector(120) : null),
				previous = (Has(1u) ? Vector(136) : null),
				actualVelocity = (Has(1u) ? Vector(152) : null),
				initialDirection = (Has(1u) ? Vector(168) : null),
				nativeDelta = F(184),
				configFlags = (Has(2u) ? new uint?(U(188)) : ((uint?)null)),
				nativeDirectionCalled = Has(64u),
				derivedPrivateVelocityValid = flag,
				derivedPrivateVelocity = (flag ? Vector(192) : null),
				derivedPrivateVelocityRole = ((Has(8u) && U(56) == 0) ? "first_tick_velocity" : "linear_flight_velocity"),
				completeFirstTickEndpointIncluded = false,
				phaseStage = U(208),
				bodyPartMetadataKnown = false,
				behaviorAcceptanceProven = false,
				damageAvoidanceProven = false
			},
			rawLength = 224,
			rawHex = Convert.ToHexString(raw)
		});
		float? F(int offset)
		{
			return FiniteFloat(U(offset));
		}
		bool Has(uint bits)
		{
			return (quality & bits) == bits;
		}
		uint U(int offset)
		{
			return BitConverter.ToUInt32(raw, offset);
		}
		ulong U64(int offset)
		{
			return BitConverter.ToUInt64(raw, offset);
		}
		float?[] Vector(int offset)
		{
			return new float?[4]
			{
				F(offset),
				F(offset + 4),
				F(offset + 8),
				F(offset + 12)
			};
		}
	}

	private static string BirthReadinessName(uint reason)
	{
		return reason switch
		{
			0u => "not_applicable", 
			1u => "unavailable_read_api", 
			2u => "read_failed", 
			3u => "identity_changed", 
			4u => "invalid_node_range_or_index", 
			5u => "not_linear_flight", 
			6u => "not_pure_selector", 
			7u => "optional_aim_present", 
			8u => "speed_or_vector_invalid", 
			9u => "source_target_mismatch", 
			10u => "derived_ready", 
			11u => "helper_unavailable", 
			12u => "missing_kind0_input", 
			13u => "unsupported_aim_or_flight", 
			14u => "kind0_helper_unknown", 
			_ => "unknown", 
		};
	}

	private void WriteForecastFilter(NativeArrowSamplerRecord sample, long nowMilliseconds)
	{
		byte[] raw = sample.Raw;
		Enqueue(new
		{
			schema = "native-arrow-sampler-v1",
			kind = "forecast_contact_filter",
			capturedAt = DateTimeOffset.Now,
			gameProcessId = _processId,
			pollMilliseconds = nowMilliseconds,
			Sequence = sample.Sequence,
			ThreadId = sample.ThreadId,
			Kind = sample.Kind,
			CallsiteRva = sample.CallsiteRva,
			identity = new
			{
				Identity = sample.Identity,
				Arrow = sample.Arrow,
				Handle = sample.Handle,
				Source = sample.Source,
				SourceGameObject = sample.SourceGameObject,
				sourceGameObjectRole = "shooter",
				Target = sample.Target,
				targetRole = "creature",
				targetGameObject = U(112),
				Collision = sample.Collision,
				exactKey = sample.IdentityComplete,
				IdentityStatus = sample.IdentityStatus,
				queryScopeToken = sample.ScopeToken,
				queryScopeRole = "ranged_scan_batch",
				actualContactScopeAvailable = false,
				joinPolicy = "record_only_no_cross_event_join",
				sameHitProven = false
			},
			originalFilterReturn = (uint)sample.ReturnValue,
			originalRejected = (sample.ReturnValue != 0),
			branchOutputs = new
			{
				nativeHitA = (sample.PredictBits & 0xFF),
				nativeHitB = ((sample.PredictBits >> 8) & 0xFF),
				nativeMatched = ((sample.PredictBits >> 16) & 0xFF),
				nativeEvadeOutput = (uint?)null
			},
			query = new
			{
				body = sample.Arg0,
				part = sample.Arg1,
				fraction = F(84),
				epoch = U(96),
				scan = U(104),
				start = Vector(120),
				end = Vector(136),
				timeStart = F(152),
				timeEnd = F(156),
				radius = F(160),
				action = U32(164),
				phaseStage = U32(168),
				windowStatus = U32(172),
				rangeSlot = U32(176),
				candidateOrdinal = U32(180),
				managerCompleteAtCall = U32(184),
				collisionFlags = U32(188),
				hitFlags = (((ulong)sample.ResultAfter << 32) | sample.ResultBefore),
				bodyPartMetadataKnown = false
			},
			Quality = sample.Quality,
			rawLength = 192,
			rawHex = Convert.ToHexString(raw)
		});
		float? F(int offset)
		{
			return FiniteFloat(U32(offset));
		}
		ulong U(int offset)
		{
			return BitConverter.ToUInt64(raw, offset);
		}
		uint U32(int offset)
		{
			return BitConverter.ToUInt32(raw, offset);
		}
		float?[] Vector(int offset)
		{
			return new float?[4]
			{
				F(offset),
				F(offset + 4),
				F(offset + 8),
				F(offset + 12)
			};
		}
	}

	private static float? FiniteFloat(uint bits)
	{
		float num = BitConverter.UInt32BitsToSingle(bits);
		if (!float.IsFinite(num))
		{
			return null;
		}
		return num;
	}

	internal void Disable(Exception error)
	{
		_disabled = true;
		if (LastError == null)
		{
			string text = (LastError = error.Message);
		}
		_writes.Writer.TryComplete();
	}

	private void Enqueue(object payload)
	{
		string text = JsonSerializer.Serialize(payload);
		if (Encoding.UTF8.GetByteCount(text) > 32768)
		{
			_journalQueueDrops++;
		}
		else if (!_writes.Writer.TryWrite(text))
		{
			_journalQueueDrops++;
		}
	}

	private async Task WriteAsync()
	{
		FileStream stream = null;
		StreamWriter writer = null;
		string currentPath = null;
		try
		{
			await foreach (string item in _writes.Reader.ReadAllAsync().ConfigureAwait(continueOnCapturedContext: false))
			{
				try
				{
					string s = item + "\n";
					int bytes = Encoding.UTF8.GetByteCount(s);
					if (writer == null || _partBytes + bytes > 1048576)
					{
						writer?.Dispose();
						stream?.Dispose();
						_partBytes = 0L;
						Directory.CreateDirectory(_directory);
						string text = PartPath(_part++);
						stream = new FileStream(text, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
						currentPath = text;
						writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), 4096, leaveOpen: true);
						Prune();
					}
					if (currentPath != null && _productQuota != null && !_productQuota.TryReserve(currentPath, bytes))
					{
						throw new IOException("Product research log quota is full");
					}
					await writer.WriteLineAsync(item).ConfigureAwait(continueOnCapturedContext: false);
					await writer.FlushAsync().ConfigureAwait(continueOnCapturedContext: false);
					_partBytes += bytes;
				}
				catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ObjectDisposedException) ? 1 : 0) != 0)
				{
					LastError = ex.Message;
					writer?.Dispose();
					writer = null;
					stream?.Dispose();
					stream = null;
				}
			}
		}
		catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException || ex2 is ObjectDisposedException) ? 1 : 0) != 0)
		{
			LastError = ex2.Message;
		}
		finally
		{
			try
			{
				writer?.Dispose();
				stream?.Dispose();
			}
			catch (Exception ex3) when (((ex3 is IOException || ex3 is UnauthorizedAccessException || ex3 is ObjectDisposedException) ? 1 : 0) != 0)
			{
				if (LastError == null)
				{
					LastError = ex3.Message;
				}
			}
		}
	}

	private string PartPath(int part)
	{
		return Path.Combine(_directory, $"{_stem}-part{part:00}.jsonl");
	}

	private void Prune()
	{
		try
		{
			foreach (string item in Directory.EnumerateFiles(_directory, "native-arrow-sampler-*-part*.jsonl").OrderByDescending(File.GetLastWriteTimeUtc).ToArray()
				.Skip(4))
			{
				try
				{
					File.Delete(item);
					_productQuota?.Forget(item);
				}
				catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
				{
				}
			}
		}
		catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			LastError = ex2.Message;
		}
	}

	public void Dispose()
	{
		if (_disposed)
		{
			return;
		}
		QualitySnapshot qualitySnapshot = new QualitySnapshot(_nativeGapEvents, _nativeOverwrites, _nativeDroppedTotal, _nativeScopeDrops, _nativeMalformed, _readUnstableObserved, _incompleteIdentityRecords, _unknownIdentityRecords, _journalQueueDrops);
		if (qualitySnapshot != _lastQuality)
		{
			_lastQuality = qualitySnapshot;
			Enqueue(new
			{
				schema = "native-arrow-sampler-v1",
				kind = "sampler_quality_final",
				capturedAt = DateTimeOffset.Now,
				gameProcessId = _processId,
				cursor = _cursor,
				quality = qualitySnapshot
			});
		}
		_disposed = true;
		_writes.Writer.TryComplete();
		try
		{
			_writer.GetAwaiter().GetResult();
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is AggregateException) ? 1 : 0) != 0)
		{
			if (LastError == null)
			{
				string text = (LastError = ex.Message);
			}
		}
	}
}
