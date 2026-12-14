using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading;

namespace CottonTrainer.Defense.Hooking;

public sealed class NativeDefenseHook : IDisposable
{
	public const uint Abi = 1196905025u;

	public const int OwnerlessArrowOffset = 751312;

	public const int OwnerlessArrowStateBytes = 6176;

	public const int StateSize = 765776;

	private const int BeamChaseInitOffset = 757488;

	private const int PendingBeamOffset = 757496;

	private const int PendingBeamStateBytes = 8256;

	internal const int ConcussionEffectDisabledOffset = 765752;

	internal const int ConcussionClockPausedOffset = 765760;

	internal const int BeamContactResolveOffset = 765768;

	internal const uint ConcussionEffectDisabledRva = 88392920u;

	internal const uint ConcussionEffectDisabledSecondByteRva = 88392921u;

	internal const uint ConcussionClockPausedRva = 60869970u;

	private const int ResolvedGameAddressOffset = 751128;

	private const int ResolvedGameAddressCount = 23;

	private static readonly uint[] ResolvedGameAddressReferences = new uint[23]
	{
		12970672u, 12963744u, 12984672u, 6173632u, 6173776u, 10248736u, 10319408u, 12973424u, 6644464u, 13001008u,
		10578848u, 60555385u, 60555312u, 31263704u, 15147936u, 15148176u, 15148320u, 6573360u, 6768528u, 3921584u,
		62104608u, 30948832u, 11778528u
	};

	internal const int ForcedParryOffset = 750040;

	public const int LevelSourceOffset = 706824;

	public const int LevelSourceBytes = 43216;

	internal const int ParryRuntimeOffset = 663360;

	internal const int ParryRuntimeSize = 18400;

	internal const int ArrowGuardPointOffset = 681760;

	internal const int ArrowGuardPointStateBytes = 8296;

	internal const int ArrowGuardPointHeaderBytes = 104;

	internal const int CurrentActionProtectionOffset = 690056;

	internal const int CurrentActionProtectionStateBytes = 320;

	internal const int RefreshBoundaryOffset = 690376;

	internal const int RefreshBoundaryStateBytes = 16448;

	internal const int CurrentActionProtectionDiagnosticBytes = 208;

	private const int ParryRuntimeHeaderBytes = 128;

	private const int ParryRuntimeBudgetOffset = 728;

	private const int ParryRuntimeBudgetStride = 208;

	private const int ParryRuntimeLeaseOffset = 336;

	private const int ParryRuntimeReceiptOffset = 14048;

	private const int ParryRuntimeReceiptStride = 136;

	private const int WaveTransitionOffset = 367712;

	private const int WaveTransitionHeaderBytes = 32;

	private const int WaveTransitionStride = 192;

	private const int WaveAppendOffset = 380032;

	private const int WaveAppendHeaderBytes = 152;

	private const int WaveAppendStride = 304;

	private const int WorldMotionOffset = 399640;

	private const int WorldMotionHeaderBytes = 48;

	private const int WorldMotionStride = 112;

	private const int EarlyGeometryOffset = 358496;

	private const int EarlyGeometryStride = 144;

	private const int ExecutionReceiptOffset = 299616;

	private const int ExecutionReceiptStride = 920;

	private const int TransitionOffset = 298512;

	private const int ScriptStopOffset = 299608;

	private const int CurrentClockOffset = 298448;

	private const int TimedWaveOffset = 292648;

	private const int BeamContextOffset = 290584;

	private const int WaveAttributionOffset = 287480;

	private const int ContactForecastOffset = 287408;

	private const int ContactCallbacksOffset = 287296;

	private const int ExplicitPhysicalOffset = 283080;

	private const int LivePhysicalOffset = 282944;

	private const int CompletedPhysicalOffset = 282848;

	private const int DynamicPhysicalOffset = 279688;

	private const int WaveRequestOffset = 279624;

	private const int AuthoredSourceOffset = 279560;

	private const int ProtectionStartOffset = 279480;

	private const int FinalResponseOffset = 279400;

	private const int MotionPreparationOffset = 279360;

	private const int DisplacementOffset = 279312;

	private const int MotionProducerOffset = 279280;

	private const int LateResponseOffset = 279120;

	private const int BlueOffset = 276976;

	private const int BlueTargetOffset = 279056;

	private const int SpatialOffset = 254376;

	private const int StatusPrefixSize = 55320;

	private const int EvadeExecutionOffset = 50128;

	private const int EvadeAttemptOffset = 48336;

	private const int CandidateAuditOffset = 44200;

	private static readonly NativeDefenseSiteKind[] RequiredDodgeSites = new NativeDefenseSiteKind[7]
	{
		NativeDefenseSiteKind.InputUpdate,
		NativeDefenseSiteKind.StickLeft,
		NativeDefenseSiteKind.StickRight,
		NativeDefenseSiteKind.Evade,
		NativeDefenseSiteKind.MotionUpdate,
		NativeDefenseSiteKind.ActionUpdate,
		NativeDefenseSiteKind.CandidateGate
	};

	private const int MeleeOffset = 39584;

	private const int DodgeOffset = 8776;

	private const int EvadeOffset = 12288;

	private const int MotionOffset = 17688;

	private const int LastInputEpochOffset = 4432;

	private const int InputSettingsGlobalOffset = 4440;

	private const int DiagnosticsOffset = 4448;

	private const int AuditsOffset = 4472;

	private const int HitDiagnosticsOffset = 5752;

	private const int ProtectionOffset = 5784;

	private const int ProtectionDecisionsOffset = 5816;

	private const int DecisionOffset = 17920;

	private const int DecisionAuditOffset = 17928;

	private const int DecisionAuditStride = 160;

	private const int ActionBridgeOffset = 28168;

	private const int RangedOffset = 28312;

	private const int RangedEntryOffset = 28456;

	private const int RangedEntryStride = 104;

	private const int RangedEntryCount = 64;

	private const int RangedEntryBytes = 6656;

	private const int InputAvailabilityOffset = 35112;

	private const int RangedDodgeOffset = 35160;

	private const int ForecastOffset = 35248;

	private const int ForecastStatusOffset = 35336;

	private const int ForecastEntryOffset = 35416;

	private const int ForecastEntryStride = 64;

	private const int ForecastEntryCount = 64;

	private const int ForecastEntryBytes = 4096;

	private const int ForecastContactFilterOffset = 39512;

	private const int GuardHelpersOffset = 39568;

	private const int ConcussionOffset = 41216;

	private const int ConcussionOriginOffset = 41312;

	private const int ConcussionOriginStride = 40;

	private const int PreviewOffset = 43872;

	private const int PreparedWaveOffset = 227536;

	private const int PreparedWaveEntryOffset = 227608;

	private const int PreparedWaveEntryStride = 64;

	private const int PreparedWaveEntryCount = 64;

	private const int PreparedWaveEntryBytes = 4096;

	private const int PreparedWaveStateBytes = 4168;

	private const int ContactOffset = 231704;

	private const int ContactHeaderBytes = 96;

	private const int ContactStride = 128;

	private const int ContactStateBytes = 8288;

	private const int ArrowPhaseOffset = 430984;

	private const int ArrowPhaseHeaderBytes = 176;

	private const int ArrowPhaseEntryStride = 144;

	private const int ArrowPhaseEntryCount = 64;

	private const int ArrowPhaseStateBytes = 9392;

	private const int ArrowSamplerOffset = 440400;

	private const int ArrowSamplerHeaderBytes = 64;

	private const int ArrowSamplerRecordStride = 384;

	private const int ArrowSamplerRecordCount = 256;

	private const int ArrowSamplerStateBytes = 123976;

	private const int ArrowSamplerReadProcessMemoryOffset = 564368;

	private const int ParryWindowReceiptOffset = 564376;

	private const int ParryWindowReceiptHeaderBytes = 16;

	private const int ParryWindowReceiptRecordStride = 240;

	private const int ParryWindowReceiptCapacity = 8;

	private const int ParryWindowReceiptStateBytes = 1936;

	private const int ShieldLeafOffset = 566312;

	private const int BlueSpatialOffset = 568400;

	private const int BlueSpatialStateBytes = 160;

	private const int NeutralMotionOffset = 568560;

	private const int NeutralMotionStateBytes = 624;

	private const int EarlyContactReceiptsOffset = 569184;

	private const int EarlyContactReceiptsHeaderBytes = 48;

	private const int EarlyContactReceiptsEntryStride = 4648;

	private const int EarlyContactReceiptsCapacity = 8;

	private const int EarlyContactReceiptsStateBytes = 37232;

	private const int EarlyRollLeaseOffset = 606416;

	private const int EarlyRollLeaseStateBytes = 176;

	private const int EarlyRollBudgetOffset = 606592;

	private const int EarlyRollBudgetStateBytes = 5152;

	private const int EarlyRollAttemptOffset = 611744;

	private const int EarlyRollAttemptStateBytes = 224;

	private const int EarlyRollGateOffset = 611968;

	private const int EarlyRollGateStateBytes = 17952;

	private const int EarlyRollGatePublishedBytes = 3616;

	private const int EarlyRollLifetimeOffset = 629920;

	private const int EarlyRollLifetimeStateBytes = 4128;

	private const int EarlyRollGateBudgetOffset = 634048;

	private const int EarlyRollGateBudgetStateBytes = 1056;

	private const int InputArbitrationOffset = 635104;

	private const int InputArbitrationStateBytes = 11808;

	private const int ArrowStage6ReceiptOffset = 646912;

	private const int ArrowStage6ReceiptHeaderBytes = 32;

	private const int ArrowStage6ReceiptEntryBytes = 256;

	private const int ArrowStage6ReceiptCapacity = 32;

	private const int ArrowStage6ReceiptStateBytes = 8224;

	internal const int LateArrowReceiptOffsetForTests = 655136;

	internal const int LateArrowReceiptStateBytesForTests = 8224;

	private const int LateArrowReceiptOffset = 655136;

	private const int LateArrowReceiptHeaderBytes = 32;

	private const int LateArrowReceiptEntryBytes = 256;

	private const int LateArrowReceiptCapacity = 32;

	private const int LateArrowReceiptStateBytes = 8224;

	internal const int ShieldLeafHeaderBytes = 40;

	internal const int ShieldLeafRecordStride = 256;

	internal const int ShieldLeafRecordCount = 8;

	private const int ShieldLeafStateBytes = 2088;

	private readonly WindowsHookMemory _memory;

	private readonly NativeDefenseBinding _binding;

	private readonly List<NativeCodePatch> _patches = new List<NativeCodePatch>();

	private RemoteNativeModule? _module;

	private ulong _state;

	private ulong _worldMotionVerifiedEpoch;

	private uint _worldMotionVerifiedRevision;

	private ulong _arrowSamplerReadSequence;

	private ulong _arrowSamplerMalformed;

	private ulong _arrowSamplerOverwritten;

	private ulong _waveAppendFallback;

	private bool _disposed;

	private bool _contextOwned;

	private bool _waveAppendFallbackOwned;

	private ulong _shieldLeafFallbackAddress;

	private ulong _shieldLeafFallbackActiveAddress;

	private ulong _shieldLeafFallbackValue;

	private bool _shieldLeafFallbackOwned;

	private ulong _escapeControllerFallbackAddress;

	private ulong _escapeControllerActiveAddress;

	private ulong _escapeControllerFallbackValue;

	private bool _escapeControllerFallbackOwned;

	private ulong _motionResolveFallbackAddress;

	private ulong _motionResolveActiveAddress;

	private ulong _motionResolveFallbackValue;

	private bool _motionResolveFallbackOwned;

	private ulong _hitSelectorFallbackAddress;

	private ulong _hitSelectorFallbackActiveAddress;

	private ulong _hitSelectorFallbackValue;

	private bool _hitSelectorSiteValid;

	private bool _hitSelectorHookReady;

	private bool _hitSelectorFallbackOwned;

	private ulong _evadeIntentFallbackAddress;

	private ulong _evadeIntentActiveAddress;

	private ulong _evadeIntentSmootherAddress;

	private ulong _evadeIntentFallbackValue;

	private ulong _evadeIntentSmootherValue;

	private bool _evadeIntentFallbackOwned;

	private bool _evadeIntentSmootherOwned;

	private uint _featureMask;

	private bool _decisionCleanupPending;

	private readonly object _featureWriteSync = new object();

	private bool _earlyRollAllowed;

	private NativeDefenseStatus _lastStatus = NativeDefenseStatus.Empty;

	private ulong _parryWindowReadSequence;

	private ulong _parryWindowReaderOverwritten;

	private ulong _parryWindowMalformed;

	private NativeArrowStage6ReceiptStatus? _lastArrowStage6ReceiptStatus;

	private ulong _lastArrowStage6Revision;

	private ulong _lastArrowStage6Next;

	private ulong _lastArrowStage6Dropped;

	private NativeLateArrowReceiptStatus? _lastLateArrowReceiptStatus;

	private long _lastLateArrowReceiptReadTicks;

	private ulong _shieldLeafReadSequence;

	private ulong _shieldLeafReaderOverwritten;

	private ulong _shieldLeafMalformed;

	private uint _neutralMotionReadRevision;

	private NativeNeutralMotionStatus? _lastNeutralMotionStatus;

	private NativeRefreshBoundaryStatus? _lastRefreshBoundaryStatus;

	private uint _earlyContactReadRevision;

	private ulong _earlyContactReaderUnstable;

	private NativeEarlyContactReceiptStatus? _lastEarlyContactReceiptStatus;

	private uint _earlyRollLeaseReadRevision;

	private ulong _earlyRollLeaseReaderUnstable;

	private NativeEarlyRollLeaseStatus? _lastEarlyRollLeaseStatus;

	private NativeEarlyRollGateStatus? _lastEarlyRollGateStatus;

	private NativeEarlyRollLifetimeStatus? _lastEarlyRollLifetimeStatus;

	private NativeEarlyRollGateBudgetStatus? _lastEarlyRollGateBudgetStatus;

	private NativeInputArbitrationStatus? _lastInputArbitrationStatus;

	private ulong _earlyRollLifetimeReaderUnstable;

	private ulong _earlyRollGateBudgetReaderUnstable;

	private ulong _inputArbitrationReaderUnstable;

	private ulong _earlyRollGateReaderUnstable;

	private const int ExecutionTraceOffset = 55320;

	private const int ExecutionTraceHeaderBytes = 64;

	private const int ExecutionTraceEventsOffset = 168;

	private const int ExecutionTraceEventStride = 336;

	private const int ExecutionTraceEventCount = 512;

	private ulong _executionTraceCursor;

	private ulong _executionTraceLost;

	private ulong _executionTraceReadErrors;

	private ulong _executionTraceCaptured;

	private ulong _executionTraceDropped;

	private bool CurrentClockReady
	{
		get
		{
			NativeCurrentClockBinding currentClock = _binding.CurrentClock;
			if ((object)currentClock != null && CurrentClockFunctions(currentClock).All((ulong x) => x != 0) && ContactForecastReady)
			{
				ulong? num = _binding.Forecast?.NormalizedClock;
				if (num.HasValue && num.GetValueOrDefault() != 0)
				{
					return _binding.Sites.Any((NativeDefenseSite x) => x.Kind == NativeDefenseSiteKind.TraceClock && x.Target != 0);
				}
			}
			return false;
		}
	}

	private bool TimedWaveReady
	{
		get
		{
			NativeTimedWaveBinding timedWave = _binding.TimedWave;
			if ((object)timedWave != null && TimedWaveFunctions(timedWave).All((ulong x) => x != 0) && ContactForecastReady)
			{
				NativeConcussionBinding concussion = _binding.Concussion;
				if ((object)concussion != null && concussion.HandleFromGo != 0 && concussion.BuildMatrix != 0 && concussion.UpdateGeometry != 0 && concussion.SphereOverlap != 0 && concussion.GeometryTest != 0 && concussion.RadiusLerp != 0 && concussion.MatrixRead != 0 && concussion.Worlds != 0)
				{
					NativeQueuedWaveBinding queuedWave = _binding.QueuedWave;
					if ((object)queuedWave != null && queuedWave.RadiusConstructor != 0 && queuedWave.PlaneConstructor != 0 && queuedWave.BoxConstructor != 0 && queuedWave.AttachmentResolver != 0)
					{
						NativeRangedBinding ranged = _binding.Ranged;
						if ((object)ranged != null && ranged.ArrowList != 0 && ranged.ResolveCreature != 0)
						{
							NativeWaveTargetBinding waveTarget = _binding.WaveTarget;
							if ((object)waveTarget != null && waveTarget.CurrentTarget != 0 && waveTarget.TargetKey != 0 && waveTarget.Hostile != 0 && waveTarget.Faction != 0 && waveTarget.TargetDamage != 0)
							{
								NativeSpatialBinding spatial = _binding.Spatial;
								if ((object)spatial != null && spatial.ResolveGameObject != 0 && spatial.FactionHostile != 0 && _binding.HandleTypeGlobal != 0L)
								{
									return _binding.Sites.Any((NativeDefenseSite x) => x.Kind == NativeDefenseSiteKind.TimedWaveEnqueue && x.Target != 0);
								}
							}
						}
					}
				}
			}
			return false;
		}
	}

	private bool BeamContextReady
	{
		get
		{
			NativeSpatialBinding spatial = _binding.Spatial;
			if ((object)spatial != null && spatial.BeamEmitterTransform != 0 && spatial.BeamFindArrow != 0)
			{
				ulong? num = _binding.Ranged?.ArrowList;
				if (num.HasValue)
				{
					return num.GetValueOrDefault() != 0;
				}
				return false;
			}
			return false;
		}
	}

	private bool ContactForecastReady
	{
		get
		{
			if (_binding.NativeContactClock != 0L)
			{
				ulong? num = _binding.QueuedWave?.PhysicsStepGlobal;
				if (num.HasValue && num.GetValueOrDefault() != 0)
				{
					num = _binding.Ranged?.ResolveCreature;
					if (num.HasValue)
					{
						return num.GetValueOrDefault() != 0;
					}
					return false;
				}
			}
			return false;
		}
	}

	private bool ContactCallbacksReady
	{
		get
		{
			NativeContactCallbacksBinding contactCallbacks = _binding.ContactCallbacks;
			if ((object)contactCallbacks != null && ContactCallbackFunctions(contactCallbacks).All((ulong x) => x != 0))
			{
				return _binding.NativeCompletedSweep != 0;
			}
			return false;
		}
	}

	public bool IsInstalled { get; private set; }

	public bool CanForceNoEvadeCoverage
	{
		get
		{
			if (IsInstalled)
			{
				return _hitSelectorHookReady;
			}
			return false;
		}
	}

	public string ForceNoEvadeCoverageCapability
	{
		get
		{
			if (!CanForceNoEvadeCoverage)
			{
				if (!_binding.IncludeHitSelectorHook)
				{
					return "optional D53800 selector Hook not bound";
				}
				return "D53800 selector CALL signature or native callback contract unavailable";
			}
			return "available";
		}
	}

	public bool RetainedMemory { get; private set; }

	public ulong StateAddress => _state;

	private static ulong ExpectedGameAddress(NativeDefenseBinding binding, uint referenceRva)
	{
		ResolvedGameAddresses gameAddresses = binding.GameAddresses;
		if (gameAddresses != null)
		{
			return gameAddresses.ResolveAddress(referenceRva);
		}
		if (!binding.AllowLegacyAddressMap)
		{
			throw new InvalidOperationException("生产原生绑定缺少ResolvedGameAddresses");
		}
		return checked(binding.ModuleBase + referenceRva);
	}

	private static ulong[] ResolveNativeGameAddresses(NativeDefenseBinding binding)
	{
		ResolvedGameAddresses gameAddresses = binding.GameAddresses;
		if (gameAddresses == null)
		{
			if (!binding.AllowLegacyAddressMap)
			{
				throw new InvalidOperationException("生产原生绑定必须提供完整ResolvedGameAddresses");
			}
			return ResolvedGameAddressReferences.Select((uint rva) => checked(binding.ModuleBase + rva)).ToArray();
		}
		if (binding.AllowLegacyAddressMap || gameAddresses.ModuleBase != binding.ModuleBase || gameAddresses.ModuleSize == 0 || string.IsNullOrWhiteSpace(gameAddresses.BuildLabel))
		{
			throw new InvalidOperationException("ResolvedGameAddresses与NativeDefenseBinding模块身份不一致");
		}
		ulong[] array = new ulong[ResolvedGameAddressReferences.Length];
		for (int num = 0; num < ResolvedGameAddressReferences.Length; num++)
		{
			uint num2 = ResolvedGameAddressReferences[num];
			if (!gameAddresses.TryGet(num2, out ResolvedAddress address) || address.ReferenceRva != num2 || address.Address == 0L || address.CurrentRva >= gameAddresses.ModuleSize || address.Address != checked(gameAddresses.ModuleBase + address.CurrentRva))
			{
				throw new InvalidOperationException($"ResolvedGameAddresses缺少有效Native地址 0x{num2:X}");
			}
			array[num] = address.Address;
		}
		return array;
	}

	internal static (ulong EffectDisabled, ulong ClockPaused) ResolveOptionalConcussionBindings(ResolvedGameAddresses? addresses)
	{
		if (addresses == null)
		{
			return (EffectDisabled: 0uL, ClockPaused: 0uL);
		}
		ulong num = ResolveOptional(88392920u);
		ulong num2 = ResolveOptional(88392921u);
		return (EffectDisabled: (num != 0L && num2 == num + 1) ? num : 0, ClockPaused: ResolveOptional(60869970u));
		ulong ResolveOptional(uint referenceRva)
		{
			if (!addresses.TryGet(referenceRva, out ResolvedAddress address) || address.ReferenceRva != referenceRva || address.Address == 0L || address.CurrentRva >= addresses.ModuleSize || address.Address != checked(addresses.ModuleBase + address.CurrentRva))
			{
				return 0uL;
			}
			return address.Address;
		}
	}

	private static ulong[] CurrentClockFunctions(NativeCurrentClockBinding b)
	{
		return new ulong[8] { b.ResolveNode, b.ConvertStep, b.DefaultStep, b.SignedStep, b.AddTime, b.SetTime, b.FreezeGlobal, b.ResolveOwner };
	}

	private static ulong[] TimedWaveFunctions(NativeTimedWaveBinding b)
	{
		return new ulong[11]
		{
			b.Service, b.BankUpdate, b.BankBlocked, b.ScriptVtable, b.GroupedGlobal, b.Periodic, b.ScriptType, b.EmitterType, b.TimerVtable, b.CreatureHandle,
			b.RequestConstructor
		};
	}

	private static ulong[] ContactCallbackFunctions(NativeContactCallbacksBinding b)
	{
		return new ulong[4] { b.Dispatcher, b.Component, b.Module, b.Filter };
	}

	private static ulong[] ExplicitFunctions(NativeExplicitPhysicalBinding b)
	{
		return new ulong[7] { b.Registry, b.GoActive, b.RegisterModifier, b.LookupModifier, b.Immunity, b.SourceItem, b.LookupEntry };
	}

	private bool ExplicitBindingsReady(NativeExplicitPhysicalBinding b)
	{
		if (ExplicitFunctions(b).All((ulong x) => x != 0) && (object)_binding.LivePhysical != null && _binding.NativeCompletedSweep != 0L)
		{
			ulong? num = _binding.Spatial?.ResolveGameObject;
			if (num.HasValue && num.GetValueOrDefault() != 0)
			{
				NativeWaveTargetBinding waveTarget = _binding.WaveTarget;
				if ((object)waveTarget != null && waveTarget.TargetKey != 0 && waveTarget.Hostile != 0 && waveTarget.Faction != 0)
				{
					return waveTarget.TargetDamage != 0;
				}
				return false;
			}
		}
		return false;
	}

	private static NativeExplicitPhysicalStatus ReadExplicitPhysical(byte[] b)
	{
		List<NativeExplicitSourceStatus> list = new List<NativeExplicitSourceStatus>();
		for (int i = 0; i < 64; i++)
		{
			int num = 120 + 64 * i;
			if (U64(b, num + 8) != 0L)
			{
				list.Add(ReadExplicitSource(b, i));
			}
		}
		return new NativeExplicitPhysicalStatus(Enumerable.Range(0, 7).All((int num2) => U64(b, 8 * num2) != 0), U64(b, 56), U64(b, 64), U64(b, 72), U64(b, 80), U64(b, 88), U64(b, 96), U64(b, 104), U32(b, 112), U32(b, 116), list);
	}

	private static NativeExplicitSourceStatus ReadExplicitSource(byte[] b, int i)
	{
		int num = 120 + 64 * i;
		return new NativeExplicitSourceStatus(i, U64(b, num), U64(b, num + 8), U64(b, num + 16), U64(b, num + 24), U64(b, num + 32), U64(b, num + 40), U64(b, num + 48), U32(b, num + 56), U32(b, num + 60));
	}

	internal ulong QteFunction(string name)
	{
		bool flag = IsInstalled && _module != null;
		if (flag)
		{
			bool flag2 = ((name == "NativeQteObserve" || name == "NativeQteMatch") ? true : false);
			flag = flag2;
		}
		if (!flag)
		{
			throw new InvalidOperationException("原生 QTE 组件尚未加载");
		}
		return _module.Export(name);
	}

	public NativeEscapeControllerStatus? ReadEscapeControllerStatus()
	{
		if (!IsInstalled || _module == null || !_binding.Sites.Any((NativeDefenseSite s) => s.Kind == NativeDefenseSiteKind.EscapeController))
		{
			return null;
		}
		ulong address = _module.Export("NativeEscapeControllerReceipt");
		for (int num = 0; num < 3; num++)
		{
			byte[] b = _memory.ReadExact(address, 48);
			byte[] bytes;
			if ((U64(b, 0) & 1) == 0L && U32(b, 40) == 0)
			{
				bytes = _memory.ReadExact(address, 1536);
				if (U64(_memory.ReadExact(address, 8), 0) == U64(b, 0))
				{
					bool flag = U64(bytes, 792) == _state && U64(bytes, 800) == U64(_memory.ReadExact(_module.Export("NativeEscapeControllerSession"), 8), 0) && U64(bytes, 808) == U64(_memory.ReadExact(_state + 96, 8), 0) && U64(bytes, 816) == U64(_memory.ReadExact(_state + 136, 8), 0);
					return new NativeEscapeControllerStatus(Bound: true, U64(bytes, 8), U64(bytes, 16), U64(bytes, 24), U64(bytes, 32), U32(bytes, 44), flag && U32(bytes, 900) != 0, U64(bytes, 808), (!flag && U32(bytes, 900) != 0) ? 6u : U32(bytes, 904), U32(bytes, 908), Value(912), Value(916), Value(920), Point(136), Point(152), Point(168), Point(184));
				}
			}
			float?[] Point(int at)
			{
				return (from i in Enumerable.Range(0, 4)
					select Value(792 + at + 4 * i)).ToArray();
			}
			float? Value(int at)
			{
				float num2 = BitConverter.ToSingle(bytes, at);
				if (!float.IsFinite(num2))
				{
					return null;
				}
				return num2;
			}
		}
		return new NativeEscapeControllerStatus(Bound: true, 0uL, 0uL, 0uL, 0uL, 0u, SnapshotValid: false, 0uL, 0u, 0u, null, null, null, Array.Empty<float?>(), Array.Empty<float?>(), Array.Empty<float?>(), Array.Empty<float?>(), ReadUnstable: true);
	}

	internal NativeScanPerformanceStatus? ReadScanPerformance()
	{
		if (!IsInstalled || _module == null || !_memory.IsAlive)
		{
			return null;
		}
		ulong address;
		try
		{
			address = _module.Export("NativeScanPerformance");
		}
		catch (KeyNotFoundException)
		{
			return null;
		}
		byte[] array;
		try
		{
			array = _memory.ReadExact(address, 256);
		}
		catch (Exception ex2) when (((ex2 is IOException || ex2 is InvalidOperationException || ex2 is Win32Exception) ? 1 : 0) != 0)
		{
			return null;
		}
		uint num = U32(array, 0);
		uint num2 = U32(array, 4);
		ulong num3 = U64(array, 8);
		if (num != 1 || num2 != 256 || num3 != _state)
		{
			return null;
		}
		return new NativeScanPerformanceStatus(num, num2, num3, U64(array, 16), U64(array, 24), Metric(array, 64), Metric(array, 128), Metric(array, 192));
		static NativeScanMetricStatus Metric(byte[] data, int offset)
		{
			return new NativeScanMetricStatus(U64(data, offset), U64(data, offset + 8), U64(data, offset + 16), U64(data, offset + 24), U64(data, offset + 32));
		}
	}

	internal NativeForceParryCoverageStatus? ReadForceParryCoverage()
	{
		if (!IsInstalled)
		{
			return null;
		}
		NativeDefenseSite nativeDefenseSite = _binding.Sites.SingleOrDefault((NativeDefenseSite x) => x.Kind == NativeDefenseSiteKind.ParryReaction);
		if ((object)nativeDefenseSite == null)
		{
			return null;
		}
		byte[] b = _memory.ReadExact(_state + 750040, 64);
		return new NativeForceParryCoverageStatus(U64(b, 0) == nativeDefenseSite.Target, U64(b, 8), U64(b, 16), U64(b, 24), U64(b, 32), U64(b, 40), U64(b, 48), U64(b, 56));
	}

	internal NativeFinalMotionStatus? ReadFinalMotion()
	{
		if (!IsInstalled || _module == null)
		{
			return null;
		}
		ulong address = _module.Export("NativeFinalMotion");
		byte[] b = _memory.ReadExact(address, 112);
		ulong num = U64(b, 0);
		if ((num & 1) != 0L || U64(b, 8) != _state || num != U64(_memory.ReadExact(address, 8), 0))
		{
			return null;
		}
		return new NativeFinalMotionStatus(U64(b, 40), U64(b, 32), U64(b, 48), U64(b, 56), U32(b, 64), Vector(b, 72), Vector(b, 88), U64(b, 104));
		static float[] Vector(byte[] value, int at)
		{
			return (from i in Enumerable.Range(0, 4)
				select BitConverter.ToSingle(value, at + i * 4)).ToArray();
		}
	}

	internal NativeLocomotionHeadingStatus? ReadLocomotionHeading()
	{
		if (!IsInstalled || _module == null)
		{
			return null;
		}
		ulong address = _module.Export("NativeLocomotionHeading");
		byte[] array = _memory.ReadExact(address, 152);
		ulong num = U64(array, 0);
		if ((num & 1) != 0L || U64(array, 8) != _state || num != U64(_memory.ReadExact(address, 8), 0))
		{
			return null;
		}
		float num2 = BitConverter.ToSingle(array, 144);
		return new NativeLocomotionHeadingStatus(U64(array, 40), U64(array, 32), U64(array, 48), U64(array, 56), U32(array, 64), U32(array, 68), Vector(array, 72), Vector(array, 88), U64(array, 104), U64(array, 16), U64(array, 112), U64(array, 120), U64(array, 128), U32(array, 136), U32(array, 140), (float.IsFinite(num2) && num2 >= 0f) ? new float?(num2) : ((float?)null), U32(array, 148) != 0);
		static float[] Vector(byte[] b, int at)
		{
			return (from i in Enumerable.Range(0, 4)
				select BitConverter.ToSingle(b, at + i * 4)).ToArray();
		}
	}

	internal NativeEvadeIntentStatus? ReadEvadeIntentStatus()
	{
		if (!IsInstalled || _module == null || !_memory.IsAlive)
		{
			return null;
		}
		ulong num = _module.Export("NativeEvadeIntentStatus");
		byte[] b = _memory.ReadExact(num, 64);
		ulong num2 = U64(b, 56);
		if ((num2 & 1) != 0L || num2 != U64(_memory.ReadExact(num + 56, 8), 0))
		{
			return null;
		}
		ulong num3 = U64(b, 0);
		if (num3 != _state)
		{
			return null;
		}
		float num4 = F32(b, 40);
		float num5 = F32(b, 44);
		return new NativeEvadeIntentStatus(num3, U64(b, 8), U64(b, 16), U64(b, 24), U64(b, 32), float.IsFinite(num4) ? new float?(num4) : ((float?)null), float.IsFinite(num5) ? new float?(num5) : ((float?)null), U32(b, 48), U32(b, 52) != 0);
	}

	public NativeDefenseHook(WindowsHookMemory memory, NativeDefenseBinding binding)
	{
		_memory = memory;
		_binding = binding;
		if (binding.GameAddresses == null && !binding.AllowLegacyAddressMap)
		{
			throw new InvalidOperationException("生产原生绑定缺少ResolvedGameAddresses");
		}
		if (binding.GameAddresses != null && binding.AllowLegacyAddressMap)
		{
			throw new InvalidOperationException("ResolvedGameAddresses绑定不能同时启用legacy地址回退");
		}
		if (binding.Sites.Count < 7 || binding.Sites.Any((NativeDefenseSite site) => !Enum.IsDefined(site.Kind)) || (from x in binding.Sites
			group x by x.Kind).Any((IGrouping<NativeDefenseSiteKind, NativeDefenseSite> g) => g.Count() != 1 && ((((g.Key != NativeDefenseSiteKind.DefenseCollect && g.Key != NativeDefenseSiteKind.DefenseWindow) || g.Count() != 8) && (g.Key != NativeDefenseSiteKind.ArrowContact || g.Count() != 3)) || g.Select((NativeDefenseSite x) => x.Target).Distinct().Count() != 1 || !g.All((NativeDefenseSite x) => !x.EntryPoint))) || binding.Sites.Select((NativeDefenseSite x) => x.Address).Distinct().Count() != binding.Sites.Count || Enum.GetValues<NativeDefenseSiteKind>().Take(7).Any((NativeDefenseSiteKind kind) => !binding.Sites.Any((NativeDefenseSite site) => site.Kind == kind)) || binding.IncludeArrowSampler != binding.Sites.Any((NativeDefenseSite site) => site.Kind == NativeDefenseSiteKind.ArrowContact) || (binding.IncludeArrowSampler && new NativeDefenseSiteKind[2]
		{
			NativeDefenseSiteKind.ArrowPredict,
			NativeDefenseSiteKind.ArrowConsume
		}.Any((NativeDefenseSiteKind kind) => binding.Sites.Count((NativeDefenseSite site) => site.Kind == kind) != 1)) || (!binding.IncludeArrowSampler && binding.Sites.Any(delegate(NativeDefenseSite site)
		{
			NativeDefenseSiteKind kind = site.Kind;
			return (uint)(kind - 37) <= 1u;
		})) || binding.IncludeShieldLeafObserver != binding.Sites.Any((NativeDefenseSite site) => site.Kind == NativeDefenseSiteKind.ShieldLeaf))
		{
			throw new ArgumentException("原生防御调用点集合不完整或重复");
		}
		NativeDefenseSite[] array = binding.Sites.Where(delegate(NativeDefenseSite site)
		{
			NativeDefenseSiteKind kind = site.Kind;
			return (kind == NativeDefenseSiteKind.Evade || (uint)(kind - 21) <= 2u) ? true : false;
		}).ToArray();
		ResolvedGameAddresses resolvedAddresses = binding.GameAddresses;
		if (resolvedAddresses != null && (array.Length != 4 || array.Any((NativeDefenseSite site) => site.Target != resolvedAddresses.ResolveAddress(10279584u) || site.EntryPoint || site.TargetReferenceRva != 10279584)))
		{
			throw new ArgumentException("闪避覆盖必须保持四个已验证的原生消费者并指向公共 9CDAA0 函数");
		}
		if (binding.TraceNativeExecution && new NativeDefenseSiteKind[3]
		{
			NativeDefenseSiteKind.TracePrefilter,
			NativeDefenseSiteKind.TraceBinding,
			NativeDefenseSiteKind.TraceClock
		}.Any((NativeDefenseSiteKind kind) => !binding.Sites.Any((NativeDefenseSite site) => site.Kind == kind && site.EntryPoint)))
		{
			throw new ArgumentException("原生执行诊断入口不完整");
		}
	}

	public void Install()
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		if (IsInstalled)
		{
			return;
		}
		if (_state != 0L || _patches.Count != 0)
		{
			throw new InvalidOperationException("旧原生连接尚未恢复");
		}
		ResetLateArrowReceiptReader();
		_hitSelectorSiteValid = false;
		_hitSelectorHookReady = false;
		ulong[] array = ResolveNativeGameAddresses(_binding);
		ValidateSites();
		if (_module == null)
		{
			_module = new RemoteNativeModule(_memory, _binding.CacheDirectory);
		}
		try
		{
			_module.Load();
			if (U64(_memory.ReadExact(_module.Export("NativeContext"), 8), 0) != 0L)
			{
				throw new IOException("旧原生诊断上下文尚未释放，请先完成旧连接的停止");
			}
			if (U64(_memory.ReadExact(_module.Export("NativeWaveAppendFallback"), 8), 0) != 0L)
			{
				throw new IOException("旧9B8660 original fallback 尚未释放，请先完成旧连接的停止");
			}
			if (_binding.IncludeShieldLeafObserver)
			{
				_shieldLeafFallbackAddress = _module.Export("NativeShieldLeafFallback");
				_shieldLeafFallbackActiveAddress = _module.Export("NativeShieldLeafFallbackActive");
				if (_shieldLeafFallbackAddress == 0L || _shieldLeafFallbackActiveAddress == 0L || U64(_memory.ReadExact(_shieldLeafFallbackAddress, 8), 0) != 0L || U64(_memory.ReadExact(_shieldLeafFallbackActiveAddress, 8), 0) != 0L)
				{
					throw new IOException("Shield-leaf原函数回退槽或在途计数非空，拒绝叠加Hook");
				}
				_shieldLeafFallbackValue = ExpectedGameAddress(_binding, 11778528u);
			}
			if (_binding.Sites.Any((NativeDefenseSite nativeDefenseSite) => nativeDefenseSite.Kind == NativeDefenseSiteKind.EscapeController))
			{
				_escapeControllerFallbackAddress = _module.Export("NativeEscapeControllerFallback");
				_escapeControllerActiveAddress = _module.Export("NativeEscapeControllerFallbackActive");
				if (U64(_memory.ReadExact(_escapeControllerFallbackAddress, 8), 0) != 0L || U64(_memory.ReadExact(_escapeControllerActiveAddress, 8), 0) != 0L)
				{
					throw new IOException("移动 profile 被动 Hook 原函数回退或在途计数非空");
				}
				_escapeControllerFallbackValue = ExpectedGameAddress(_binding, 14147600u);
				ulong address = _module.Export("NativeEscapeControllerSession");
				ulong num = U64(_memory.ReadExact(address, 8), 0) + 1;
				_memory.WriteExact(address, BitConverter.GetBytes((num == 0L) ? 1 : num));
			}
			if (_binding.Sites.Any((NativeDefenseSite nativeDefenseSite) => nativeDefenseSite.Kind == NativeDefenseSiteKind.MotionResolve))
			{
				_motionResolveFallbackAddress = _module.Export("NativeMotionResolveFallback");
				_motionResolveActiveAddress = _module.Export("NativeMotionResolveFallbackActive");
				if (_motionResolveFallbackAddress == 0L || _motionResolveActiveAddress == 0L || U64(_memory.ReadExact(_motionResolveFallbackAddress, 8), 0) != 0L || U64(_memory.ReadExact(_motionResolveActiveAddress, 8), 0) != 0L)
				{
					throw new IOException("Motion-resolve原函数回退槽或在途计数非空，拒绝叠加Hook");
				}
				_motionResolveFallbackValue = _binding.Sites.Single((NativeDefenseSite nativeDefenseSite) => nativeDefenseSite.Kind == NativeDefenseSiteKind.MotionResolve).Target;
			}
			if (_binding.Sites.Any((NativeDefenseSite nativeDefenseSite) => nativeDefenseSite.Kind == NativeDefenseSiteKind.EvadeIntentContext))
			{
				_evadeIntentFallbackAddress = _module.Export("NativeEvadeIntentContextFallback");
				_evadeIntentActiveAddress = _module.Export("NativeEvadeIntentContextFallbackActive");
				_evadeIntentSmootherAddress = _module.Export("NativeEvadeIntentSmoother");
				if (_evadeIntentFallbackAddress == 0L || _evadeIntentActiveAddress == 0L || _evadeIntentSmootherAddress == 0L || U64(_memory.ReadExact(_evadeIntentFallbackAddress, 8), 0) != 0L || U64(_memory.ReadExact(_evadeIntentActiveAddress, 8), 0) != 0L || U64(_memory.ReadExact(_evadeIntentSmootherAddress, 8), 0) != 0L)
				{
					throw new IOException("Evade-intent原函数、平滑器槽或在途计数非空，拒绝叠加Hook");
				}
				_evadeIntentFallbackValue = _binding.Sites.Single((NativeDefenseSite nativeDefenseSite) => nativeDefenseSite.Kind == NativeDefenseSiteKind.EvadeIntentContext).Target;
				_evadeIntentSmootherValue = ExpectedGameAddress(_binding, 10585984u);
			}
			if (_hitSelectorSiteValid)
			{
				try
				{
					_hitSelectorFallbackAddress = _module.Export("NativeHitSelectorFallback");
					_hitSelectorFallbackActiveAddress = _module.Export("NativeHitSelectorFallbackActive");
					_module.Export("NativeHitSelector");
					if (_hitSelectorFallbackAddress != 0L && _hitSelectorFallbackActiveAddress != 0L && U64(_memory.ReadExact(_hitSelectorFallbackAddress, 8), 0) == 0L && U64(_memory.ReadExact(_hitSelectorFallbackActiveAddress, 8), 0) == 0L)
					{
						_hitSelectorFallbackValue = _binding.Sites.Single((NativeDefenseSite nativeDefenseSite) => nativeDefenseSite.Kind == NativeDefenseSiteKind.HitSelector).Target;
						_hitSelectorHookReady = true;
					}
				}
				catch (KeyNotFoundException)
				{
					_hitSelectorFallbackAddress = 0uL;
					_hitSelectorFallbackActiveAddress = 0uL;
					_hitSelectorFallbackValue = 0uL;
					_hitSelectorHookReady = false;
				}
			}
			ulong num2 = RemoteNativeModule.RequireRemoteSystemExport(() => _module.RemoteSystemExport("ReadProcessMemory"));
			_state = _memory.AllocateNear(_binding.ModuleBase, 765776);
			_arrowSamplerReadSequence = 0uL;
			_arrowSamplerMalformed = 0uL;
			_arrowSamplerOverwritten = 0uL;
			_shieldLeafReadSequence = 0uL;
			_shieldLeafReaderOverwritten = 0uL;
			_shieldLeafMalformed = 0uL;
			ResetExecutionTraceReader();
			_worldMotionVerifiedEpoch = 0uL;
			_worldMotionVerifiedRevision = 0u;
			_neutralMotionReadRevision = 0u;
			_lastNeutralMotionStatus = null;
			_lastRefreshBoundaryStatus = null;
			_earlyContactReadRevision = 0u;
			_earlyContactReaderUnstable = 0uL;
			_lastEarlyContactReceiptStatus = null;
			_earlyRollLeaseReadRevision = 0u;
			_earlyRollLeaseReaderUnstable = 0uL;
			_lastEarlyRollLeaseStatus = null;
			_lastEarlyRollGateStatus = null;
			_earlyRollGateReaderUnstable = 0uL;
			_lastEarlyRollLifetimeStatus = null;
			_earlyRollLifetimeReaderUnstable = 0uL;
			_lastEarlyRollGateBudgetStatus = null;
			_earlyRollGateBudgetReaderUnstable = 0uL;
			_lastInputArbitrationStatus = null;
			_inputArbitrationReaderUnstable = 0uL;
			byte[] array2 = new byte[765776];
			Write32(array2, 0, 1196905025u);
			Write32(array2, 663372, 64u);
			Write64(array2, 16, _binding.ModuleBase);
			Write64(array2, 24, _binding.PlayerGlobal);
			Write64(array2, 32, _binding.ObjectTable);
			Write64(array2, 40, _binding.ObjectTableEnd);
			Write64(array2, 48, _binding.HandleTypeGlobal);
			for (int num3 = 0; num3 < array.Length; num3++)
			{
				Write64(array2, 751128 + num3 * 8, array[num3]);
			}
			(ulong, ulong) tuple = ResolveOptionalConcussionBindings(_binding.GameAddresses);
			Write64(array2, 765752, tuple.Item1);
			Write64(array2, 765760, tuple.Item2);
			Write64(array2, 4440, _binding.InputSettingsGlobal);
			NativeDodgeBinding dodge = _binding.Dodge;
			if ((object)dodge != null)
			{
				ulong[] array3 = new ulong[12]
				{
					dodge.TransformReader, dodge.TransformMode, dodge.SideQuery, dodge.SideSlot, dodge.AttributeQuery, dodge.MotionListGlobal, dodge.DynamicRules, dodge.FallbackActor, dodge.CameraReader, dodge.CameraGlobal,
					dodge.ProfileQuery, dodge.SideProfile
				};
				for (int num4 = 0; num4 < array3.Length; num4++)
				{
					Write64(array2, 8792 + 8 * num4, array3[num4]);
				}
				Write64(array2, 39568, dodge.SideAngle);
				Write64(array2, 39576, dodge.SideFromAngle);
			}
			NativeRangedBinding ranged = _binding.Ranged;
			if ((object)ranged != null)
			{
				Write64(array2, 28312, ranged.ArrowList);
				Write64(array2, 28320, ranged.ResolveCreature);
				Write64(array2, 28328, ranged.ArrowGameObject);
				Write64(array2, 28336, ranged.ShouldWarn);
			}
			NativeForecastBinding forecast = _binding.Forecast;
			if ((object)forecast != null)
			{
				ulong[] array4 = new ulong[11]
				{
					forecast.RayPredict, forecast.SpherePredict, forecast.SourcePlayerKind, forecast.Worlds, forecast.HalfToFloat, forecast.NormalizeWindow, forecast.MoveAnimHash, forecast.MoveAnimSpeed, forecast.FindAnimation, forecast.EvalWhen,
					forecast.DecisionEval
				};
				for (int num5 = 0; num5 < array4.Length; num5++)
				{
					Write64(array2, 35248 + 8 * num5, array4[num5]);
				}
				Write64(array2, 39512, forecast.ArrowContactFilter);
				Write64(array2, 55336, forecast.NormalizedClock);
				Write64(array2, 258128, forecast.AnimationInfo);
			}
			NativeConcussionBinding concussion = _binding.Concussion;
			if ((object)concussion != null)
			{
				Write64(array2, 41216, concussion.SphereOverlap);
				Write64(array2, 41224, concussion.GeometryTest);
				Write64(array2, 41232, concussion.RadiusLerp);
				Write64(array2, 41240, concussion.MatrixRead);
				Write64(array2, 41248, concussion.Worlds);
				Write64(array2, 227536, concussion.HandleFromGo);
				Write64(array2, 227544, concussion.BuildMatrix);
				Write64(array2, 258120, concussion.UpdateGeometry);
			}
			NativeWaveTargetBinding waveTarget = _binding.WaveTarget;
			if ((object)waveTarget != null)
			{
				ulong[] array5 = new ulong[5] { waveTarget.CurrentTarget, waveTarget.TargetKey, waveTarget.Hostile, waveTarget.Faction, waveTarget.TargetDamage };
				if (array5.Any((ulong value) => value == 0))
				{
					throw new InvalidOperationException("原生范围效果目标过滤接口不完整");
				}
				for (int num6 = 0; num6 < array5.Length; num6++)
				{
					Write64(array2, 254336 + num6 * 8, array5[num6]);
				}
			}
			NativeSpatialBinding spatial = _binding.Spatial;
			if ((object)spatial != null)
			{
				ulong[] array6 = new ulong[7] { spatial.ResolveGameObject, spatial.FactionHostile, spatial.BeamFilterInit, spatial.BeamQuery, spatial.BeamFilter, spatial.BeamInit, spatial.BeamPose };
				if (array6.Any((ulong value) => value == 0))
				{
					throw new InvalidOperationException("Native spatial attack binding is incomplete");
				}
				for (int num7 = 0; num7 < array6.Length; num7++)
				{
					Write64(array2, 254376 + num7 * 8, array6[num7]);
				}
			}
			Write32(array2, 44192, _binding.PreviewMeleeEvadeDirection ? 1u : 0u);
			NativeContactBinding contact = _binding.Contact;
			if ((object)contact != null)
			{
				ulong[] array7 = new ulong[8] { contact.Sweep, contact.Descriptor, contact.Velocity, contact.Properties, contact.BodyActive, contact.PartEnabled, contact.SelectCollision, contact.SelectSystem };
				if (array7.Any((ulong value) => value == 0) || !_binding.Sites.Any((NativeDefenseSite nativeDefenseSite) => nativeDefenseSite.Kind == NativeDefenseSiteKind.ContactPass))
				{
					throw new InvalidOperationException("近战接触预测的当前构建接口不完整");
				}
				for (int num8 = 0; num8 < array7.Length; num8++)
				{
					Write64(array2, 231712 + num8 * 8, array7[num8]);
				}
				if (contact.GuardRuleMatch == 0L)
				{
					throw new InvalidOperationException("原生格挡肯定资格接口不完整");
				}
				Write64(array2, 254328, contact.GuardRuleMatch);
			}
			Write32(array2, 55380, _binding.TraceNativeExecution ? 1u : 0u);
			Write64(array2, 259744, _binding.ArrowPartFlags);
			Write64(array2, 262496, _binding.Branches?.Event ?? 0);
			Write64(array2, 262504, _binding.Branches?.Mode ?? 0);
			Write64(array2, 262520, _binding.QueuedWave?.RadiusConstructor ?? 0);
			Write64(array2, 262528, _binding.QueuedWave?.PlaneConstructor ?? 0);
			Write64(array2, 262536, _binding.QueuedWave?.BoxConstructor ?? 0);
			Write64(array2, 262544, _binding.QueuedWave?.AttachmentResolver ?? 0);
			Write64(array2, 276960, _binding.QueuedWave?.PhysicsStepGlobal ?? 0);
			Write64(array2, 276968, _binding.Branches?.HoldThreshold ?? 0);
			Write64(array2, 276992, _binding.Blue?.ResolveReference ?? 0);
			Write64(array2, 277000, _binding.Blue?.ColorsGlobal ?? 0);
			Write64(array2, 279056, _binding.Blue?.SetTarget ?? 0);
			NativeLateResponseBinding lateResponse = _binding.LateResponse;
			if ((object)lateResponse != null)
			{
				ulong[] array8 = new ulong[5] { lateResponse.BuildContext, lateResponse.QueryEvent, lateResponse.FindState, lateResponse.CommitMove, lateResponse.InputEnabled };
				if (array8.Any((ulong value) => value == 0))
				{
					throw new InvalidOperationException("运动后原生防御接口不完整");
				}
				for (int num9 = 0; num9 < array8.Length; num9++)
				{
					Write64(array2, 279120 + num9 * 8, array8[num9]);
				}
			}
			NativeProtectionStartBinding protectionStart = _binding.ProtectionStart;
			if ((object)protectionStart != null)
			{
				if (protectionStart.StartScript != 0L && protectionStart.ModifierStart != 0L)
				{
					ulong? num10 = _binding.Ranged?.ResolveCreature;
					if (num10.HasValue && num10.GetValueOrDefault() != 0)
					{
						Write64(array2, 279480, protectionStart.StartScript);
						Write64(array2, 279488, protectionStart.ModifierStart);
						goto IL_0fd2;
					}
				}
				throw new InvalidOperationException("原生防御保护启动接口不完整");
			}
			goto IL_0fd2;
			IL_163b:
			NativeWaveRequestBinding waveRequest = _binding.WaveRequest;
			if ((object)waveRequest != null)
			{
				ulong[] array9 = new ulong[4] { waveRequest.Attachment, waveRequest.Equipment, waveRequest.JointIndex, waveRequest.JointMatrix };
				if (!array9.Any((ulong value) => value == 0))
				{
					ulong? num10 = _binding.Ranged?.ResolveCreature;
					if (num10.HasValue && num10.GetValueOrDefault() != 0)
					{
						num10 = _binding.Concussion?.HandleFromGo;
						if (num10.HasValue && num10.GetValueOrDefault() != 0)
						{
							for (int num11 = 0; num11 < array9.Length; num11++)
							{
								Write64(array2, 279624 + 8 * num11, array9[num11]);
							}
							goto IL_1750;
						}
					}
				}
				throw new InvalidOperationException("原生范围来源位置接口不完整");
			}
			goto IL_1750;
			IL_1750:
			NativeDisplacementBinding displacement = _binding.Displacement;
			if ((object)displacement != null)
			{
				if (displacement.Movement == 0L || displacement.Alternate == 0L)
				{
					throw new InvalidOperationException("原生闪避位移接口不完整");
				}
				Write64(array2, 279312, displacement.Movement);
				Write64(array2, 279320, displacement.Alternate);
			}
			Write64(array2, 279360, _binding.NativeFrameTags);
			Write64(array2, 279400, _binding.NativeBeamWork);
			Write64(array2, 276944, _binding.Spatial?.BeamIgnoredObject ?? 0);
			if (_binding.NativeBeamWork != 0L && !BeamContextReady)
			{
				throw new InvalidOperationException("原生射线来源与方向接口不完整");
			}
			Write64(array2, 290584, _binding.Spatial?.BeamEmitterTransform ?? 0);
			Write64(array2, 290592, _binding.Spatial?.BeamFindArrow ?? 0);
			Write64(array2, 757488, _binding.Spatial?.BeamChaseInit ?? 0);
			Write64(array2, 757496, _binding.Spatial?.BeamChaseScriptInit ?? 0);
			Write64(array2, 757504, _binding.Spatial?.BeamChaseScriptUpdate ?? 0);
			Write64(array2, 757512, _binding.Spatial?.BeamChasePlayerScriptInit ?? 0);
			Write64(array2, 757520, _binding.Spatial?.BeamChasePlayerScriptUpdate ?? 0);
			Write64(array2, 765768, _binding.Spatial?.BeamContactResolve ?? 0);
			if (num2 == 0L)
			{
				throw new InvalidOperationException("Current protection safe-copy function was not resolved");
			}
			Write64(array2, 564368, num2);
			if (_binding.IncludeArrowSampler)
			{
				Write64(array2, 440400, _binding.Sites.First((NativeDefenseSite s) => s.Kind == NativeDefenseSiteKind.ArrowContact).Target);
				Write64(array2, 440408, _binding.Sites.Single((NativeDefenseSite s) => s.Kind == NativeDefenseSiteKind.ArrowPredict).Target);
				Write64(array2, 440416, _binding.Sites.Single((NativeDefenseSite s) => s.Kind == NativeDefenseSiteKind.ArrowConsume).Target);
			}
			if (_binding.IncludeShieldLeafObserver)
			{
				Write64(array2, 566312, _binding.Sites.Single((NativeDefenseSite s) => s.Kind == NativeDefenseSiteKind.ShieldLeaf).Target);
			}
			foreach (NativeDefenseSite site2 in _binding.Sites)
			{
				int num12;
				switch (site2.Kind)
				{
				case NativeDefenseSiteKind.Frame:
					num12 = 56;
					break;
				case NativeDefenseSiteKind.Window:
					num12 = 64;
					break;
				case NativeDefenseSiteKind.Input:
					num12 = 72;
					break;
				case NativeDefenseSiteKind.Result:
					num12 = 80;
					break;
				case NativeDefenseSiteKind.Report:
					num12 = 88;
					break;
				case NativeDefenseSiteKind.Protection:
					num12 = 5784;
					break;
				case NativeDefenseSiteKind.InputUpdate:
					num12 = 8776;
					break;
				case NativeDefenseSiteKind.Evade:
				case NativeDefenseSiteKind.EvadeConcussion:
				case NativeDefenseSiteKind.EvadeArrow:
				case NativeDefenseSiteKind.EvadeBeam:
					num12 = 12288;
					break;
				case NativeDefenseSiteKind.MotionUpdate:
					num12 = 17688;
					break;
				case NativeDefenseSiteKind.ActionUpdate:
					num12 = 28168;
					break;
				case NativeDefenseSiteKind.CollisionTiming:
					num12 = 39584;
					break;
				case NativeDefenseSiteKind.CandidateGate:
					num12 = 44200;
					break;
				case NativeDefenseSiteKind.PrepareThreats:
					num12 = 55200;
					break;
				case NativeDefenseSiteKind.MotionCommit:
					num12 = 55312;
					break;
				case NativeDefenseSiteKind.MotionProduce:
					num12 = 279280;
					break;
				case NativeDefenseSiteKind.MotionResolve:
					num12 = 0;
					break;
				case NativeDefenseSiteKind.EvadeIntentContext:
					num12 = 0;
					break;
				case NativeDefenseSiteKind.ParryReaction:
					num12 = 750040;
					break;
				case NativeDefenseSiteKind.GlobalInput:
					num12 = 227520;
					break;
				case NativeDefenseSiteKind.ContactPass:
					num12 = 231704;
					break;
				case NativeDefenseSiteKind.DefenseCommit:
					num12 = 258136;
					break;
				case NativeDefenseSiteKind.Transition:
					num12 = 298512;
					break;
				case NativeDefenseSiteKind.ScriptStop:
					num12 = 299608;
					break;
				case NativeDefenseSiteKind.DefenseCollect:
					num12 = 262344;
					break;
				case NativeDefenseSiteKind.DefenseWindow:
					num12 = 262384;
					break;
				case NativeDefenseSiteKind.WaveBirth:
					num12 = 262512;
					break;
				case NativeDefenseSiteKind.TimedWaveEnqueue:
					num12 = 292648;
					break;
				case NativeDefenseSiteKind.WaveAppend:
					num12 = 380032;
					break;
				case NativeDefenseSiteKind.BlueCueBegin:
					num12 = 276976;
					break;
				case NativeDefenseSiteKind.BlueCueEnd:
					num12 = 276984;
					break;
				case NativeDefenseSiteKind.StickLeft:
				case NativeDefenseSiteKind.StickRight:
					num12 = 8784;
					break;
				default:
					num12 = 0;
					break;
				}
				int num13 = num12;
				if (num13 != 0)
				{
					Write64(array2, num13, site2.Target);
				}
			}
			_memory.WriteExact(_state, array2);
			_memory.WriteExact(_module.Export("NativeContext"), BitConverter.GetBytes(_state));
			_contextOwned = true;
			if (_binding.IncludeShieldLeafObserver)
			{
				_memory.WriteExact(_shieldLeafFallbackAddress, BitConverter.GetBytes(_shieldLeafFallbackValue));
				_shieldLeafFallbackOwned = true;
			}
			if (_escapeControllerFallbackAddress != 0L)
			{
				_memory.WriteExact(_escapeControllerFallbackAddress, BitConverter.GetBytes(_escapeControllerFallbackValue));
				_escapeControllerFallbackOwned = true;
			}
			if (_motionResolveFallbackAddress != 0L)
			{
				_memory.WriteExact(_motionResolveFallbackAddress, BitConverter.GetBytes(_motionResolveFallbackValue));
				_motionResolveFallbackOwned = true;
			}
			if (_evadeIntentFallbackAddress != 0L)
			{
				_memory.WriteExact(_evadeIntentFallbackAddress, BitConverter.GetBytes(_evadeIntentFallbackValue));
				_evadeIntentFallbackOwned = true;
				_memory.WriteExact(_evadeIntentSmootherAddress, BitConverter.GetBytes(_evadeIntentSmootherValue));
				_evadeIntentSmootherOwned = true;
			}
			if (_hitSelectorHookReady)
			{
				_memory.WriteExact(_hitSelectorFallbackAddress, BitConverter.GetBytes(_hitSelectorFallbackValue));
				_hitSelectorFallbackOwned = true;
			}
			foreach (NativeDefenseSite site in _binding.Sites.Where((NativeDefenseSite nativeDefenseSite) => nativeDefenseSite.Kind != NativeDefenseSiteKind.HitSelector || _hitSelectorHookReady))
			{
				ulong function = _module.Export("Native" + ((site.Kind == NativeDefenseSiteKind.Bind) ? "BindInput" : site.Kind.ToString()));
				NativeCodePatch nativeCodePatch = new NativeCodePatch(_memory, site.Address, site.Original, delegate(ulong remote, ulong _, ulong returnAddress)
				{
					if (site.EntryPoint)
					{
						return BuildTraceEntry(site, function, remote, returnAddress);
					}
					NativeDefenseSiteKind kind = site.Kind;
					bool flag = (uint)(kind - 36) <= 2u;
					return flag ? BuildArrowSamplerThunk(site.Kind, _state, function, ArrowSamplerSiteReference(site, _binding)) : BuildThunk(site.Kind, _state, function);
				}, !site.EntryPoint && !site.TailJump);
				_patches.Add(nativeCodePatch);
				nativeCodePatch.Install();
			}
			IsInstalled = true;
			RetainedMemory = false;
			_featureMask = 0u;
			_earlyRollAllowed = false;
			_decisionCleanupPending = false;
			return;
			IL_0fd2:
			NativeAuthoredSourceBinding authoredSource = _binding.AuthoredSource;
			if ((object)authoredSource != null)
			{
				if (authoredSource.SelectIf != 0L && authoredSource.ActionGate != 0L && authoredSource.ConcussionStart != 0L && authoredSource.EnumerateStacks != 0L)
				{
					ulong? num10 = _binding.LateResponse?.FindState;
					if (num10.HasValue && num10.GetValueOrDefault() != 0)
					{
						num10 = _binding.Forecast?.SourcePlayerKind;
						if (num10.HasValue && num10.GetValueOrDefault() != 0)
						{
							Write64(array2, 279560, authoredSource.SelectIf);
							Write64(array2, 279568, authoredSource.ActionGate);
							Write64(array2, 279576, authoredSource.ConcussionStart);
							Write64(array2, 279616, authoredSource.EnumerateStacks);
							goto IL_10d9;
						}
					}
				}
				throw new InvalidOperationException("原生攻击来源条件接口不完整");
			}
			goto IL_10d9;
			IL_12c6:
			NativeExplicitPhysicalBinding explicitPhysical = _binding.ExplicitPhysical;
			if ((object)explicitPhysical != null)
			{
				if (!ExplicitBindingsReady(explicitPhysical))
				{
					throw new InvalidOperationException("原生显式物理来源接口不完整");
				}
				ulong[] array10 = ExplicitFunctions(explicitPhysical);
				for (int num14 = 0; num14 < array10.Length; num14++)
				{
					Write64(array2, 283080 + 8 * num14, array10[num14]);
				}
			}
			if ((object)_binding.LivePhysical != null && !ContactCallbacksReady)
			{
				throw new InvalidOperationException("原生接触回调接口不完整");
			}
			if (((object)_binding.LivePhysical != null || _binding.NativeContactClock != 0L) && !ContactForecastReady)
			{
				throw new InvalidOperationException("原生接触预测时钟接口不完整");
			}
			Write64(array2, 287408, _binding.NativeContactClock);
			if (((object)_binding.LivePhysical != null || (object)_binding.CurrentClock != null) && !CurrentClockReady)
			{
				throw new InvalidOperationException("原生当前动作时钟接口不完整");
			}
			NativeCurrentClockBinding currentClock = _binding.CurrentClock;
			if ((object)currentClock != null)
			{
				ulong[] array11 = CurrentClockFunctions(currentClock);
				for (int num15 = 0; num15 < array11.Length; num15++)
				{
					Write64(array2, 298448 + 8 * num15, array11[num15]);
				}
			}
			if (((object)_binding.LivePhysical != null || (object)_binding.TimedWave != null) && !TimedWaveReady)
			{
				throw new InvalidOperationException("原生定时范围来源接口不完整");
			}
			NativeTimedWaveBinding timedWave = _binding.TimedWave;
			if ((object)timedWave != null)
			{
				if (!TimedWaveReady)
				{
					throw new InvalidOperationException("原生定时范围来源接口不完整");
				}
				ulong[] array12 = TimedWaveFunctions(timedWave);
				for (int num16 = 0; num16 < array12.Length; num16++)
				{
					Write64(array2, 292656 + 8 * num16, array12[num16]);
				}
			}
			NativeContactCallbacksBinding contactCallbacks = _binding.ContactCallbacks;
			if ((object)contactCallbacks != null)
			{
				if (!ContactCallbacksReady)
				{
					throw new InvalidOperationException("原生接触回调接口不完整");
				}
				ulong[] array13 = ContactCallbackFunctions(contactCallbacks);
				for (int num17 = 0; num17 < array13.Length; num17++)
				{
					Write64(array2, 287296 + 8 * num17, array13[num17]);
				}
			}
			Write64(array2, 282848, _binding.NativeCompletedSweep);
			Write64(array2, 282912, _binding.NativeCurvePreparation);
			NativeDynamicPhysicalBinding dynamicPhysical = _binding.DynamicPhysical;
			if ((object)dynamicPhysical != null)
			{
				ulong[] array14 = new ulong[5] { dynamicPhysical.FullLookup, dynamicPhysical.OverrideComponent, dynamicPhysical.OverrideCollision, dynamicPhysical.SelectDynamic, dynamicPhysical.Clock };
				if (!array14.Any((ulong value) => value == 0))
				{
					ulong? num10 = _binding.Ranged?.ResolveCreature;
					if (num10.HasValue && num10.GetValueOrDefault() != 0)
					{
						num10 = _binding.Concussion?.HandleFromGo;
						if (num10.HasValue && num10.GetValueOrDefault() != 0)
						{
							NativeContactBinding contact2 = _binding.Contact;
							if ((object)contact2 != null && contact2.SelectCollision != 0 && contact2.SelectSystem != 0)
							{
								for (int num18 = 0; num18 < array14.Length; num18++)
								{
									Write64(array2, 279688 + 8 * num18, array14[num18]);
								}
								goto IL_163b;
							}
						}
					}
				}
				throw new InvalidOperationException("原生动态碰撞接口不完整");
			}
			goto IL_163b;
			IL_10d9:
			NativeLivePhysicalBinding livePhysical = _binding.LivePhysical;
			if ((object)livePhysical != null)
			{
				ulong[] array15 = new ulong[9] { livePhysical.CreatureLists, livePhysical.AddGo, livePhysical.ComponentIterator, livePhysical.EquipmentNext, livePhysical.EquipmentPrimary, livePhysical.EquipmentSecondary, livePhysical.EquipmentSuppressed, livePhysical.AiLookup, livePhysical.AlternateSource };
				if (!array15.Any((ulong value) => value == 0))
				{
					ulong? num10 = _binding.Concussion?.HandleFromGo;
					if (num10.HasValue && num10.GetValueOrDefault() != 0)
					{
						num10 = _binding.Ranged?.ResolveCreature;
						if (num10.HasValue && num10.GetValueOrDefault() != 0 && _binding.NativeCompletedSweep != 0L && _binding.NativeCurvePreparation != 0L && _binding.HandleTypeGlobal != 0L)
						{
							num10 = _binding.WaveTarget?.Hostile;
							if (num10.HasValue && num10.GetValueOrDefault() != 0 && _binding.Sites.Any((NativeDefenseSite nativeDefenseSite) => nativeDefenseSite.Kind == NativeDefenseSiteKind.PrepareThreats && nativeDefenseSite.Target != 0))
							{
								for (int num19 = 0; num19 < array15.Length; num19++)
								{
									Write64(array2, 282944 + 8 * num19, array15[num19]);
								}
								goto IL_12c6;
							}
						}
					}
				}
				throw new InvalidOperationException("原生当前物理对象接口不完整");
			}
			goto IL_12c6;
		}
		catch (Exception ex2)
		{
			try
			{
				Detach(allowPartial: true);
			}
			catch (Exception ex3)
			{
				throw new AggregateException("原生连接失败且恢复未完成；保留组件和输入所有权", ex2, ex3);
			}
			throw;
		}
	}

	public void SetEnabled(bool enabled)
	{
		SetFeatures(enabled ? 1u : 0u);
	}

	public string SetEarlyRollExperimentAllowed(bool allowed)
	{
		lock (_featureWriteSync)
		{
			ObjectDisposedException.ThrowIf(_disposed, this);
			_earlyRollAllowed = allowed;
			if (allowed)
			{
				return "armed_for_next_poll";
			}
			if (_state == 0L || !_memory.IsAlive)
			{
				_featureMask &= 4294967287u;
				return "target_unavailable";
			}
			uint num = U32(_memory.ReadExact(_state + 4, 4), 0);
			if ((num & 8) != 0)
			{
				_memory.WriteExact(_state + 4, BitConverter.GetBytes(num & 0xFFFFFFF7u));
			}
			_featureMask &= 4294967287u;
			return ((num & 8) != 0) ? "revoked_native_bit" : "already_revoked";
		}
	}

	public string SetFeatures(uint featureMask)
	{
		lock (_featureWriteSync)
		{
			ObjectDisposedException.ThrowIf(_disposed, this);
			if ((featureMask & 0xFFFFFFC0u) != 0)
			{
				throw new ArgumentOutOfRangeException("featureMask");
			}
			if ((featureMask & 0x20) != 0 && (featureMask & 1) == 0)
			{
				throw new ArgumentException("强制弹反需要自动格挡／弹反", "featureMask");
			}
			if ((featureMask & 8) != 0 && (featureMask & 2) == 0)
			{
				throw new ArgumentException("NO_EVADE 提前翻滚实验需要自动闪避", "featureMask");
			}
			if ((featureMask & 0x10) != 0 && (featureMask & 2) == 0)
			{
				throw new ArgumentException("NO_EVADE 强制覆盖闪避需要自动闪避", "featureMask");
			}
			bool flag = (featureMask & 0x10) != 0 && !CanForceNoEvadeCoverage;
			if (flag)
			{
				featureMask &= 0xFFFFFFEFu;
			}
			if (!_earlyRollAllowed)
			{
				featureMask &= 0xFFFFFFF7u;
			}
			if ((featureMask & 4) != 0)
			{
				NativeBlueBinding blue = _binding.Blue;
				if ((object)blue == null || blue.ResolveReference == 0L || blue.ColorsGlobal == 0L || !_binding.Sites.Any((NativeDefenseSite site) => site.Kind == NativeDefenseSiteKind.BlueCueBegin) || !_binding.Sites.Any((NativeDefenseSite site) => site.Kind == NativeDefenseSiteKind.BlueCueEnd))
				{
					throw new InvalidOperationException("原生蓝圈与盾击接口尚未就绪");
				}
			}
			if ((featureMask & 2) != 0 && ((object)_binding.Dodge == null || RequiredDodgeSites.Any((NativeDefenseSiteKind kind) => !_binding.Sites.Any((NativeDefenseSite site) => site.Kind == kind)) || (_binding.PreviewMeleeEvadeDirection && (!_binding.Sites.Any((NativeDefenseSite site) => site.Kind == NativeDefenseSiteKind.MotionCommit) || !_binding.Sites.Any((NativeDefenseSite site) => site.Kind == NativeDefenseSiteKind.MotionProduce)))))
			{
				throw new InvalidOperationException("原生方向输入调用点尚未就绪");
			}
			if ((featureMask & 2) != 0 && (object)_binding.LateResponse != null)
			{
				NativeProtectionStartBinding protectionStart = _binding.ProtectionStart;
				if ((object)protectionStart != null && protectionStart.StartScript != 0 && protectionStart.ModifierStart != 0)
				{
					ulong? num = _binding.Ranged?.ResolveCreature;
					if (num.HasValue && num.GetValueOrDefault() != 0 && _binding.Sites.Any((NativeDefenseSite site) => site.Kind == NativeDefenseSiteKind.Transition && site.EntryPoint) && _binding.Sites.Any((NativeDefenseSite site) => site.Kind == NativeDefenseSiteKind.ScriptStop && site.EntryPoint))
					{
						goto IL_02da;
					}
				}
				throw new InvalidOperationException("原生防御保护启动接口不完整");
			}
			goto IL_02da;
			IL_049b:
			if ((featureMask & 3) != 0)
			{
				NativeLivePhysicalBinding livePhysical = _binding.LivePhysical;
				if ((object)livePhysical != null)
				{
					if (!new ulong[9] { livePhysical.CreatureLists, livePhysical.AddGo, livePhysical.ComponentIterator, livePhysical.EquipmentNext, livePhysical.EquipmentPrimary, livePhysical.EquipmentSecondary, livePhysical.EquipmentSuppressed, livePhysical.AiLookup, livePhysical.AlternateSource }.Any((ulong value) => value == 0) && _binding.NativeCompletedSweep != 0L && _binding.NativeCurvePreparation != 0L && _binding.HandleTypeGlobal != 0L)
					{
						ulong? num = _binding.WaveTarget?.Hostile;
						if (num.HasValue && num.GetValueOrDefault() != 0 && _binding.Sites.Any((NativeDefenseSite site) => site.Kind == NativeDefenseSiteKind.PrepareThreats && site.Target != 0))
						{
							num = _binding.Concussion?.HandleFromGo;
							if (num.HasValue && num.GetValueOrDefault() != 0)
							{
								num = _binding.Ranged?.ResolveCreature;
								if (num.HasValue && num.GetValueOrDefault() != 0)
								{
									goto IL_0664;
								}
							}
						}
					}
					throw new InvalidOperationException("原生当前物理对象接口不完整");
				}
			}
			goto IL_0664;
			IL_02da:
			if ((featureMask & 3) != 0)
			{
				NativeAuthoredSourceBinding authoredSource = _binding.AuthoredSource;
				if ((object)authoredSource != null)
				{
					if (authoredSource.SelectIf != 0L && authoredSource.ActionGate != 0L && authoredSource.ConcussionStart != 0L && authoredSource.EnumerateStacks != 0L)
					{
						ulong? num = _binding.LateResponse?.FindState;
						if (num.HasValue && num.GetValueOrDefault() != 0)
						{
							num = _binding.Forecast?.SourcePlayerKind;
							if (num.HasValue && num.GetValueOrDefault() != 0)
							{
								goto IL_039b;
							}
						}
					}
					throw new InvalidOperationException("原生攻击来源条件接口不完整");
				}
			}
			goto IL_039b;
			IL_039b:
			if ((featureMask & 3) != 0)
			{
				NativeDynamicPhysicalBinding dynamicPhysical = _binding.DynamicPhysical;
				if ((object)dynamicPhysical != null)
				{
					if (dynamicPhysical.FullLookup != 0L && dynamicPhysical.OverrideComponent != 0L && dynamicPhysical.OverrideCollision != 0L && dynamicPhysical.SelectDynamic != 0L && dynamicPhysical.Clock != 0L)
					{
						ulong? num = _binding.Ranged?.ResolveCreature;
						if (num.HasValue && num.GetValueOrDefault() != 0)
						{
							num = _binding.Concussion?.HandleFromGo;
							if (num.HasValue && num.GetValueOrDefault() != 0)
							{
								NativeContactBinding contact = _binding.Contact;
								if ((object)contact != null && contact.SelectCollision != 0 && contact.SelectSystem != 0)
								{
									goto IL_049b;
								}
							}
						}
					}
					throw new InvalidOperationException("原生动态碰撞接口不完整");
				}
			}
			goto IL_049b;
			IL_0664:
			if ((featureMask & 3) != 0)
			{
				NativeExplicitPhysicalBinding explicitPhysical = _binding.ExplicitPhysical;
				if ((object)explicitPhysical != null && !ExplicitBindingsReady(explicitPhysical))
				{
					throw new InvalidOperationException("原生显式物理来源接口不完整");
				}
			}
			if ((featureMask & 3) != 0 && ((object)_binding.LivePhysical != null || (object)_binding.ContactCallbacks != null) && !ContactCallbacksReady)
			{
				throw new InvalidOperationException("原生接触回调接口不完整");
			}
			if ((featureMask & 3) != 0 && ((object)_binding.LivePhysical != null || _binding.NativeContactClock != 0L) && !ContactForecastReady)
			{
				throw new InvalidOperationException("原生接触预测时钟接口不完整");
			}
			if ((featureMask & 3) != 0 && ((object)_binding.LivePhysical != null || (object)_binding.CurrentClock != null) && !CurrentClockReady)
			{
				throw new InvalidOperationException("原生当前动作时钟接口不完整");
			}
			if ((featureMask & 3) != 0 && _binding.NativeBeamWork != 0L && !BeamContextReady)
			{
				throw new InvalidOperationException("原生射线来源与方向接口不完整");
			}
			if ((featureMask & 3) != 0 && ((object)_binding.LivePhysical != null || (object)_binding.TimedWave != null) && !TimedWaveReady)
			{
				throw new InvalidOperationException("原生定时范围来源接口不完整");
			}
			uint featureMask2 = _featureMask;
			if ((featureMask & 3) != 0)
			{
				NativeWaveRequestBinding waveRequest = _binding.WaveRequest;
				if ((object)waveRequest != null)
				{
					if (waveRequest.Attachment != 0L && waveRequest.Equipment != 0L && waveRequest.JointIndex != 0L && waveRequest.JointMatrix != 0L)
					{
						ulong? num = _binding.Ranged?.ResolveCreature;
						if (num.HasValue && num.GetValueOrDefault() != 0)
						{
							num = _binding.Concussion?.HandleFromGo;
							if (num.HasValue && num.GetValueOrDefault() != 0)
							{
								goto IL_084b;
							}
						}
					}
					throw new InvalidOperationException("原生范围来源位置接口不完整");
				}
			}
			goto IL_084b;
			IL_084b:
			if (_state == 0L || !_memory.IsAlive)
			{
				return "target_unavailable";
			}
			if (featureMask != 0 && !IsInstalled)
			{
				throw new InvalidOperationException("原生调用点未就绪");
			}
			if (featureMask == 0)
			{
				_memory.WriteExact(_state + 4, new byte[4]);
				_featureMask = 0u;
				if (featureMask2 != 0)
				{
					_decisionCleanupPending = true;
				}
				if (_decisionCleanupPending)
				{
					using IDisposable disposable = _memory.TryQuiesce(CodeRanges().ToArray());
					if (disposable == null)
					{
						return "quiescence_deferred";
					}
					if (U32(_memory.ReadExact(_state + 12, 4), 0) != 0)
					{
						return "active_callbacks_deferred";
					}
					ClearDecisionTransitionState(_memory.ReadExact(_state, 765776));
					_decisionCleanupPending = false;
				}
				TryReleaseInput();
				return "disabled";
			}
			if (featureMask != _featureMask || _decisionCleanupPending)
			{
				using IDisposable disposable2 = _memory.TryQuiesce(CodeRanges().ToArray());
				if (disposable2 == null)
				{
					return "quiescence_deferred";
				}
				if (U32(_memory.ReadExact(_state + 12, 4), 0) != 0)
				{
					return "active_callbacks_deferred";
				}
				byte[] b = _memory.ReadExact(_state, 765776);
				ClearDecisionTransitionState(b);
				_decisionCleanupPending = false;
				_memory.WriteExact(_state + 4, BitConverter.GetBytes(featureMask));
				_featureMask = featureMask;
			}
			if ((featureMask2 & ~featureMask) != 0)
			{
				TryReleaseInput();
			}
			return flag ? "force_noevade_selector_unavailable" : ((featureMask2 == featureMask) ? "unchanged" : "applied");
		}
	}

	private void ClearDecisionTransitionState(byte[] b)
	{
		uint num = U32(b, 276);
		_memory.WriteExact(_state + 276, BitConverter.GetBytes(num + 1));
		ReleaseBlueInput(b);
		_memory.WriteExact(_state + 276976 + 208, new byte[16]);
		_memory.WriteExact(_state + 276976 + 224, new byte[1536]);
		_memory.WriteExact(_state + 4432, b.AsSpan(96, 8));
		for (int i = 0; i < 64; i++)
		{
			int num2 = 17928 + i * 160;
			_memory.WriteExact((ulong)((long)_state + (long)num2 + 152), new byte[4]);
			if (U32(b, num2 + 116) == 1)
			{
				_memory.WriteExact((ulong)((long)_state + (long)num2 + 116), BitConverter.GetBytes(2u));
			}
			uint num3 = U32(b, num2 + 108);
			ulong num4 = U64(b, num2 + 72);
			uint num5 = U32(b, num2 + 24);
			ulong num6 = U64(b, num2 + 8);
			if ((num4 != 0L || (num5 != 0 && num6 != 0)) && (num3 & 0x100) == 0)
			{
				_memory.WriteExact((ulong)((long)_state + (long)num2 + 108), BitConverter.GetBytes(num3 | 0x100));
			}
		}
		if (U32(b, 17764) != 0)
		{
			_memory.WriteExact(_state + 17688 + 224, BitConverter.GetBytes(U64(b, 17912) + 1));
		}
		_memory.WriteExact(_state + 17688 + 76, new byte[4]);
		_memory.WriteExact(_state + 28168 + 32, new byte[8]);
		_memory.WriteExact(_state + 28312 + 32, new byte[8]);
		_memory.WriteExact(_state + 28312 + 80, new byte[64]);
		_memory.WriteExact(_state + 28456, new byte[6656]);
		_memory.WriteExact(_state + 28312 + 72, BitConverter.GetBytes(U64(b, 28384) + 1));
		_memory.WriteExact(_state + 35112, new byte[48]);
		_memory.WriteExact(_state + 35160 + 80, new byte[8]);
		_memory.WriteExact(_state + 35336, new byte[64]);
		_memory.WriteExact(_state + 35416, new byte[4096]);
		_memory.WriteExact(_state + 48336, new byte[1536]);
		byte[] array = new byte[58880];
		for (int j = 0; j < 64; j++)
		{
			BinaryPrimitives.WriteUInt64LittleEndian(array.AsSpan(j * 920), U64(b, 299616 + j * 920) + 1);
		}
		_memory.WriteExact(_state + 299616, array);
		_memory.WriteExact(_state + 49872, new byte[256]);
		_memory.WriteExact(_state + 50128, new byte[4872]);
		_memory.WriteExact(_state + 55000, new byte[88]);
		_memory.WriteExact(_state + 55144, new byte[56]);
		_memory.WriteExact(_state + 55232, new byte[72]);
		_memory.WriteExact(_state + 227608, new byte[4096]);
		_memory.WriteExact(_state + 292648 + 152, new byte[16]);
		_memory.WriteExact(_state + 292648 + 168, new byte[5632]);
		_memory.WriteExact(_state + 278736, new byte[320]);
		_memory.WriteExact(_state + 279056 + 8, new byte[56]);
		_memory.WriteExact(_state + 279120 + 40, new byte[120]);
		_memory.WriteExact(_state + 231704 + 96, new byte[8192]);
		_memory.WriteExact(_state + 358496, new byte[9216]);
		_memory.WriteExact(_state + 367712 + 32, new byte[12288]);
		_memory.WriteExact(_state + 254376 + 96, new byte[3648]);
		_memory.WriteExact(_state + 757496 + 64, new byte[8192]);
		_memory.WriteExact(_state + 276, BitConverter.GetBytes(num + 2));
	}

	public NativeDefenseStatus ReadStatus()
	{
		if (_state == 0L || !_memory.IsAlive)
		{
			return NativeDefenseStatus.Empty;
		}
		for (int i = 0; i < 3; i++)
		{
			uint num = U32(_memory.ReadExact(_state + 276, 4), 0);
			if ((num & 1) != 0)
			{
				continue;
			}
			byte[] array = _memory.ReadExact(_state, 55320);
			byte[] ownerlessArrowRaw = _memory.ReadExact(_state + 751312, 6176);
			byte[] raw = _memory.ReadExact(_state + 227536, 4168);
			byte[] sourceSequences = _memory.ReadExact(_state + 278736, 256);
			byte[] raw2 = _memory.ReadExact(_state + 231704, 8288);
			byte[] early = _memory.ReadExact(_state + 358496, 9216);
			byte[] state = _memory.ReadExact(_state + 367712, 12320);
			byte[] state2 = _memory.ReadExact(_state + 380032, 19608);
			byte[] check = _memory.ReadExact(_state + 380032, 19608);
			byte[] data = _memory.ReadExact(_state + 399640, 28720);
			byte[] spatialRaw = _memory.ReadExact(_state + 254376, 3744);
			byte[] b = _memory.ReadExact(_state + 276976, 1760);
			byte[] data2 = _memory.ReadExact(_state + 568400, 160);
			byte[] b2 = _memory.ReadExact(_state + 279056, 64);
			byte[] lateRaw = _memory.ReadExact(_state + 279120, 160);
			byte[] raw3 = _memory.ReadExact(_state + 681760, 104);
			byte[] raw4 = _memory.ReadExact(_state + 690056, 208);
			byte[] b3 = _memory.ReadExact(_state + 279280, 32);
			byte[] b4 = _memory.ReadExact(_state + 279312, 48);
			byte[] b5 = _memory.ReadExact(_state + 279360, 40);
			byte[] b6 = _memory.ReadExact(_state + 279400, 80);
			byte[] b7 = _memory.ReadExact(_state + 279480, 80);
			byte[] b8 = _memory.ReadExact(_state + 298512, 64);
			byte[] b9 = _memory.ReadExact(_state + 279560, 64);
			byte[] array2 = _memory.ReadExact(_state + 279688, 3160);
			byte[] array3 = _memory.ReadExact(_state + 282848, 96);
			byte[] livePhysicalRaw = _memory.ReadExact(_state + 282944, 136);
			byte[] array4 = _memory.ReadExact(_state + 283080, 4216);
			byte[] callbacksRaw = _memory.ReadExact(_state + 287296, 112);
			byte[] array5 = _memory.ReadExact(_state + 287408, 72);
			byte[] data3 = _memory.ReadExact(_state + 287480, 3104);
			byte[] data4 = _memory.ReadExact(_state + 290584, 2064);
			byte[] data5 = _memory.ReadExact(_state + 292648, 5800);
			byte[] b10 = _memory.ReadExact(_state + 757496, 64);
			if (U64(b10, 32) != 0L)
			{
				b10 = _memory.ReadExact(_state + 757496, 8256);
			}
			byte[] b11 = _memory.ReadExact(_state + 279624, 64);
			NativeArrowPhaseStatus arrowPhase = ReadArrowPhaseSnapshot();
			uint num2 = U32(_memory.ReadExact(_state + 276, 4), 0);
			if (num == num2 && U32(array, 276) == num && (num2 & 1) == 0)
			{
				if (U32(array, 0) != 1196905025)
				{
					throw new IOException("原生共享状态标识发生变化");
				}
				float num3 = BitConverter.ToSingle(array, 272);
				NativePreparedWaveStatus preparedWaves = ReadPreparedWaves(raw, sourceSequences);
				uint num4 = U32(b, 216);
				int num5 = (int)((num4 < 32) ? (224 + num4 * 48) : 0);
				bool flag = num5 != 0 && U64(b, 152) != 0L && U64(b, num5) == U64(b, 152);
				NativeArrowGuardPointStatus status;
				NativeCurrentActionProtectionStatus status2;
				return _lastStatus = new NativeDefenseStatus(U32(array, 4) != 0, U32(array, 12), U64(array, 96), U64(array, 104), U64(array, 112) != 0, U64(array, 120), U64(array, 128), U64(array, 136), U64(array, 144), U64(array, 152), U64(array, 160), U64(array, 168), U64(array, 176), U64(array, 184), U64(array, 192), U64(array, 200), U64(array, 208), U64(array, 216), U64(array, 224), U32(array, 264) != 0, U32(array, 268) != 0, float.IsFinite(num3) ? new float?(num3) : ((float?)null), U64(array, 280), U64(array, 288), U64(array, 296), U64(array, 304), U64(array, 312), U64(array, 320), U64(array, 328), ReadDiagnostics(array), ReadProtection(array), U64(array, 6584), ReadBlockEvidence(array), U32(array, 4), ReadDodge(array, preparedWaves, spatialRaw, array4), ReadEvade(array), ReadRanged(array, ownerlessArrowRaw), ReadInputAvailability(array), ReadMelee(array), ReadConcussion(array), ReadEvadePreview(array), ReadCandidateAudit(array), ReadEvadeExecution(array), new NativeDefensePriorityStatus(U64(array, 55000) != 0, U64(array, 55072), U64(array, 55080), U64(array, 55120), U64(array, 55128), U32(array, 55136) != 0), ReadHoldInput(array), ReadPreparation(array), ReadExecutionTrace(), U64(_memory.ReadExact(_state + 227528, 8), 0), preparedWaves, ReadContacts(raw2, early, array, U64(array, 96)), new NativeSpatialStatus(U64(spatialRaw, 56), U64(spatialRaw, 64), U64(spatialRaw, 72), U64(spatialRaw, 80), Enumerable.Range(0, 64).Count((int num6) => U64(spatialRaw, 96 + 56 * num6) != 0)), ReadDefenseCommit(), ReadQueuedWave(), new NativeBlueStatus(U64(b, 32), U64(b, 40), U64(b, 48), U64(b, 56), U64(b, 64), U64(b, 72), U64(b, 80), U64(b, 88), U64(b, 96), U64(b, 104), U32(b, 208), U32(b, 212) != 0, U64(b, 152), flag ? U64(b, num5 + 16) : 0, flag ? U64(b, num5 + 24) : 0, flag ? U64(b, num5 + 32) : 0, new NativeBlueTargetStatus(U64(b2, 8), U64(b2, 16), U64(b2, 24), U64(b2, 32), U64(b2, 40), U64(b2, 48), U64(b2, 56))), new NativeLateResponseStatus(Enumerable.Range(0, 5).All((int num6) => U64(lateRaw, num6 * 8) != 0), U64(lateRaw, 40), U64(lateRaw, 48), U64(lateRaw, 56), U64(lateRaw, 64), U64(lateRaw, 72), U64(lateRaw, 80), U64(lateRaw, 88), U64(lateRaw, 96), U64(lateRaw, 104), U64(lateRaw, 112), U64(lateRaw, 120), U64(lateRaw, 128), U64(lateRaw, 136), float.IsFinite(BitConverter.ToSingle(lateRaw, 144)) ? new float?(BitConverter.ToSingle(lateRaw, 144)) : ((float?)null), U32(lateRaw, 148), U32(lateRaw, 152), U32(lateRaw, 156) != 0), new NativeMotionProducerStatus(U64(b3, 0) != 0, U64(b3, 8), U64(b3, 16), U64(b3, 24)), new NativeDisplacementStatus(U64(b4, 0) != 0L && U64(b4, 8) != 0, U64(b4, 16), U64(b4, 24), U64(b4, 32), U64(b4, 40)), new NativeMotionPreparationStatus(U64(b5, 0) != 0, U64(b5, 8), U64(b5, 16), U64(b5, 24), U32(b5, 32), U32(b5, 36)), new NativeFinalResponseStatus(U64(b6, 0) != 0, U64(b6, 8), U64(b6, 16), U64(b6, 24), U64(b6, 32), U64(b6, 40), U64(b6, 48), U64(b6, 56), U64(b6, 64), U32(b6, 72), U32(b6, 76)), new NativeProtectionStartStatus(U64(b7, 0) != 0L && U64(b7, 8) != 0, U64(b7, 16), U64(b7, 24), U64(b7, 32), U64(b7, 40), U64(b7, 48), U64(b7, 56), U64(b7, 64), U32(b7, 72), U32(b7, 76) != 0), new NativeAuthoredSourceStatus(U64(b9, 0) != 0L && U64(b9, 8) != 0L && U64(b9, 16) != 0L && U64(b9, 56) != 0, U64(b9, 24), U64(b9, 32), U64(b9, 40), U64(b9, 48)), new NativeWaveRequestStatus(U64(b11, 0) != 0L && U64(b11, 8) != 0L && U64(b11, 16) != 0L && U64(b11, 24) != 0, U64(b11, 32), U64(b11, 40), U64(b11, 48), U64(b11, 56)), new NativeDynamicPhysicalStatus(U64(array2, 0) != 0L && U64(array2, 8) != 0L && U64(array2, 16) != 0L && U64(array2, 24) != 0L && U64(array2, 32) != 0, U64(array2, 40), U64(array2, 48), U64(array2, 56), U64(array2, 64), U64(array2, 72), U64(array2, 80), ReadUnframedSources(array2)), new NativeCompletedPhysicalStatus(U64(array3, 0) != 0, U64(array3, 8), U64(array3, 16), U64(array3, 24), U64(array3, 32), U64(array3, 40), U64(array3, 48), float.IsFinite(BitConverter.ToSingle(array3, 56)) ? new float?(BitConverter.ToSingle(array3, 56)) : ((float?)null), U32(array3, 60), U64(array3, 64) != 0, U64(array3, 72), U64(array3, 80), U64(array3, 88)), new NativeLivePhysicalStatus(Enumerable.Range(0, 9).All((int num6) => U64(livePhysicalRaw, 8 * num6) != 0), U64(livePhysicalRaw, 72), U64(livePhysicalRaw, 80), U64(livePhysicalRaw, 88), U64(livePhysicalRaw, 96), U64(livePhysicalRaw, 104), U64(livePhysicalRaw, 112), U64(livePhysicalRaw, 120), U32(livePhysicalRaw, 128), U32(livePhysicalRaw, 132)), ReadExplicitPhysical(array4), new NativeContactCallbacksStatus(Enumerable.Range(0, 4).All((int num6) => U64(callbacksRaw, 8 * num6) != 0), U64(callbacksRaw, 32), U64(callbacksRaw, 40), U64(callbacksRaw, 48), U64(callbacksRaw, 56), U64(callbacksRaw, 64), U64(callbacksRaw, 72), U64(callbacksRaw, 80), U64(callbacksRaw, 88), U64(callbacksRaw, 96), U32(callbacksRaw, 104), U32(callbacksRaw, 108)), new NativeContactForecastStatus(U64(array5, 0) != 0, U64(array5, 8), U64(array5, 16), U64(array5, 24), U64(array5, 32), U64(array5, 40), U64(array5, 48), float.IsFinite(BitConverter.ToSingle(array5, 56)) ? new float?(BitConverter.ToSingle(array5, 56)) : ((float?)null), U32(array5, 60), U32(array5, 64)), ReadWaveAttribution(data3), ReadBeamContext(data4), ReadTimedWave(data5), new NativeTransitionStatus(U64(b8, 0) != 0, U64(b8, 40), U64(b8, 48), U64(b8, 56), U64(b8, 24), U64(b8, 32), U64(b8, 8)), ReadWaveTransition(state), ReadWaveAppendForCurrentImage(state2, check), ReadWorldMotion(data), arrowPhase, ReadArrowSamplerStatus(), ReadParryWindowReceiptStatus(), ReadShieldLeafStatus(), ReadBlueSpatial(data2), ReadNeutralMotionStatus(), ReadEarlyContactReceiptStatus(), ReadEarlyRollLeaseStatus(), ReadEarlyRollGateStatus(), ReadEarlyRollLifetimeStatus(), ReadEarlyRollGateBudgetStatus(), ReadInputArbitrationStatus(), ReadArrowStage6ReceiptStatus(), ReadLateArrowReceiptStatus(), ReadParryRuntimeStatus(), TryReadArrowGuardPointHeader(raw3, out status) ? status : NativeArrowGuardPointStatus.Unavailable("invalid_guard_point_header"), TryReadCurrentActionProtection(raw4, out status2) ? status2 : NativeCurrentActionProtectionStatus.Unavailable, ReadRefreshBoundaryStatus(), ReadPendingBeams(b10));
			}
		}
		return _lastStatus;
	}

	private static NativePendingBeamStatus ReadPendingBeams(byte[] b)
	{
		List<NativePendingBeamSample> list = new List<NativePendingBeamSample>();
		int num = 0;
		while (b.Length >= 8256 && num < 64)
		{
			int num2 = 64 + num * 128;
			if (U64(b, num2 + 48) != 0L)
			{
				list.Add(new NativePendingBeamSample(num, U64(b, num2), U64(b, num2 + 8), U64(b, num2 + 16), U64(b, num2 + 24), U64(b, num2 + 32), U64(b, num2 + 40), U64(b, num2 + 48), U64(b, num2 + 56), U64(b, num2 + 64), U64(b, num2 + 72), U64(b, num2 + 80), U64(b, num2 + 88), U32(b, num2 + 96), U32(b, num2 + 100), Number(b, num2 + 104), Number(b, num2 + 108), Number(b, num2 + 112), Number(b, num2 + 116), U32(b, num2 + 120), U32(b, num2 + 124)));
			}
			num++;
		}
		return new NativePendingBeamStatus(U64(b, 40), U64(b, 48), list);
		static float? Number(byte[] data, int offset)
		{
			if (!float.IsFinite(BitConverter.ToSingle(data, offset)))
			{
				return null;
			}
			return BitConverter.ToSingle(data, offset);
		}
	}

	public NativeArrowSamplerStatus? ReadArrowSamplerStatus()
	{
		if (!_binding.IncludeArrowSampler || _state == 0L || !_memory.IsAlive)
		{
			return null;
		}
		byte[] b = _memory.ReadExact(_state + 440400, 64);
		ulong num = U64(b, 0);
		ulong num2 = U64(b, 8);
		ulong num3 = U64(b, 16);
		ulong num4 = U64(b, 24);
		ulong dropped = U64(b, 32);
		bool num5 = num != 0L && num2 != 0L && num3 != 0;
		uint activeCalls = U32(b, 56);
		uint num6 = U32(b, 60);
		if (!num5)
		{
			return new NativeArrowSamplerStatus(Bound: false, num4, dropped, 256, _arrowSamplerReadSequence, Array.Empty<NativeArrowSamplerRecord>(), _arrowSamplerOverwritten, ReadUnstable: true, _arrowSamplerMalformed, activeCalls, GuardSameScopeUnavailable: true, num6);
		}
		ulong num7 = ((num4 >= 256) ? (num4 - 256 + 1) : 1);
		ulong num8 = _arrowSamplerReadSequence + 1;
		ulong num9 = ((num8 < num7) ? (num7 - num8) : 0);
		if (num9 != 0L)
		{
			checked
			{
				_arrowSamplerOverwritten += num9;
			}
			_arrowSamplerReadSequence = num7 - 1;
		}
		ulong num10 = Math.Max(num8, num7);
		List<NativeArrowSamplerRecord> list = new List<NativeArrowSamplerRecord>();
		bool readUnstable = false;
		for (ulong num11 = num10; num11 <= num4; num11++)
		{
			int num12 = (int)(num11 % 256);
			ulong address = _state + (ulong)(440464 + num12 * 384);
			ulong num13 = U64(_memory.ReadExact(address, 8), 0);
			byte[] array = _memory.ReadExact(address, 384);
			ulong num14 = U64(_memory.ReadExact(address, 8), 0);
			ulong num15 = num11 << 1;
			if (num13 != num15 || num14 != num15 || U64(array, 0) != num15)
			{
				readUnstable = true;
				break;
			}
			_arrowSamplerReadSequence = num11;
			if (TryReadArrowSamplerRecord(array, out NativeArrowSamplerRecord record))
			{
				list.Add(record);
			}
			else
			{
				_arrowSamplerMalformed++;
			}
		}
		return new NativeArrowSamplerStatus(Bound: true, num4, dropped, 256, _arrowSamplerReadSequence, list, _arrowSamplerOverwritten, readUnstable, _arrowSamplerMalformed, activeCalls, GuardSameScopeUnavailable: true, num6);
	}

	public NativeShieldLeafStatus? ReadShieldLeafStatus()
	{
		if (!_binding.IncludeShieldLeafObserver || _state == 0L || !_memory.IsAlive)
		{
			return null;
		}
		for (int i = 0; i < 3; i++)
		{
			byte[] array = _memory.ReadExact(_state + 566312, 40);
			ulong num = U64(array, 0);
			ulong num2 = U64(array, 8);
			ulong nativeOverwrites = U64(array, 16);
			ulong num3 = U64(array, 24);
			uint dropped = U32(array, 32);
			if (num != ExpectedGameAddress(_binding, 11778528u) || num2 > num3 || num3 > long.MaxValue || num3 < _shieldLeafReadSequence)
			{
				_shieldLeafMalformed++;
				return new NativeShieldLeafStatus(Bound: false, num2, num3, nativeOverwrites, 8, _shieldLeafReadSequence, Array.Empty<NativeShieldLeafRecord>(), _shieldLeafReaderOverwritten, dropped, ReadUnstable: true, _shieldLeafMalformed);
			}
			ulong num4 = ((num3 > 8) ? (num3 - 8) : 0);
			ulong num5 = _shieldLeafReadSequence;
			ulong num6 = ((num5 < num4) ? (num4 - num5) : 0);
			if (num6 != 0L)
			{
				num5 = num4;
			}
			List<NativeShieldLeafRecord> list = new List<NativeShieldLeafRecord>();
			ulong num7 = 0uL;
			bool readUnstable = false;
			for (ulong num8 = num5; num8 < num3; num8++)
			{
				int num9 = (int)(num8 % 8);
				ulong address = _state + (ulong)(566352 + num9 * 256);
				ulong num10 = num8 * 2 + 1;
				ulong num11 = num10 + 1;
				ulong num12 = U64(_memory.ReadExact(address, 8), 0);
				byte[] array2 = _memory.ReadExact(address, 256);
				ulong num13 = U64(_memory.ReadExact(address, 8), 0);
				if (num12 == num11 && num13 == num11 && U64(array2, 0) == num11)
				{
					if (TryReadShieldLeafRecord(array2, num8 + 1, out NativeShieldLeafRecord record))
					{
						list.Add(record);
					}
					else
					{
						num7++;
					}
					num5 = num8 + 1;
					continue;
				}
				if (num12 == num10 || num13 == num10 || U32(_memory.ReadExact(_state + 12, 4), 0) != 0 || num12 != num13)
				{
					readUnstable = true;
					break;
				}
				if (num12 > num11)
				{
					num6++;
					num5 = num8 + 1;
				}
				else
				{
					num6++;
					num5 = num8 + 1;
				}
			}
			byte[] array3 = _memory.ReadExact(_state + 566312, 40);
			checked
			{
				if (((ReadOnlySpan<byte>)array.AsSpan()).SequenceEqual((ReadOnlySpan<byte>)array3))
				{
					_shieldLeafReadSequence = num5;
					_shieldLeafReaderOverwritten += num6;
					_shieldLeafMalformed += num7;
					return new NativeShieldLeafStatus(Bound: true, num2, num3, nativeOverwrites, 8, _shieldLeafReadSequence, list, _shieldLeafReaderOverwritten, dropped, readUnstable, _shieldLeafMalformed);
				}
			}
		}
		return new NativeShieldLeafStatus(Bound: true, 0uL, _shieldLeafReadSequence, 0uL, 8, _shieldLeafReadSequence, Array.Empty<NativeShieldLeafRecord>(), _shieldLeafReaderOverwritten, 0u, ReadUnstable: true, _shieldLeafMalformed);
	}

	internal static bool TryReadShieldLeafRecord(byte[] raw, ulong sequence, out NativeShieldLeafRecord record)
	{
		record = null;
		if (raw.Length != 256 || sequence == 0L)
		{
			return false;
		}
		NativeShieldLeafThreat nativeShieldLeafThreat = ReadThreat(raw, 80);
		NativeShieldLeafQuality nativeShieldLeafQuality = (NativeShieldLeafQuality)U32(raw, 220);
		uint num = U32(raw, 192);
		uint num2 = U32(raw, 216);
		uint num3 = U32(raw, 212);
		uint num4 = U32(raw, 248);
		uint num5 = U32(raw, 252);
		NativeShieldLeafMove differenceMove = ReadMove(raw, 224);
		bool flag = nativeShieldLeafQuality.HasFlag(NativeShieldLeafQuality.GuardScope);
		bool flag2 = nativeShieldLeafThreat.Owner != 0L && nativeShieldLeafThreat.GameObject != 0L && nativeShieldLeafThreat.Target != 0L && nativeShieldLeafThreat.Collision != 0L && nativeShieldLeafThreat.Sequence != 0 && nativeShieldLeafThreat.Consumed == 0 && nativeShieldLeafThreat.Epoch != 0L && U64(raw, 64) != 0;
		bool flag3 = (nativeShieldLeafQuality & (NativeShieldLeafQuality.OwnerFrame | NativeShieldLeafQuality.PlayerSystem | NativeShieldLeafQuality.StableFrame | NativeShieldLeafQuality.SourceIdentity)) == (NativeShieldLeafQuality.OwnerFrame | NativeShieldLeafQuality.PlayerSystem | NativeShieldLeafQuality.StableFrame | NativeShieldLeafQuality.SourceIdentity) && U64(raw, 8) != 0L && U64(raw, 16) != 0L && U64(raw, 24) != 0L && U64(raw, 32) != 0L && U64(raw, 40) != 0L && U64(raw, 48) != 0L && U64(raw, 64) != 0;
		if (((uint)nativeShieldLeafQuality & 0xFFFF8000u) != 0 || (nativeShieldLeafQuality & (NativeShieldLeafQuality.Callsite | NativeShieldLeafQuality.OwnerFrame | NativeShieldLeafQuality.PlayerSystem | NativeShieldLeafQuality.Type16 | NativeShieldLeafQuality.LeafMember | NativeShieldLeafQuality.OriginalOnce | NativeShieldLeafQuality.UniqueLeaf)) != (NativeShieldLeafQuality.Callsite | NativeShieldLeafQuality.OwnerFrame | NativeShieldLeafQuality.PlayerSystem | NativeShieldLeafQuality.Type16 | NativeShieldLeafQuality.LeafMember | NativeShieldLeafQuality.OriginalOnce | NativeShieldLeafQuality.UniqueLeaf) || num != 11776865 || num2 > 3 || num4 > 4 || (num2 == 1 && (num3 != 0 || num5 != 0 || num4 != 1)) || (num2 == 2 && (num3 != 1 || num4 != 2 || !nativeShieldLeafQuality.HasFlag(NativeShieldLeafQuality.DiffComplete))) || (num2 == 3 && (num3 < 2 || num4 != 4)) || (num4 == 1 && num2 != 1) || (num4 == 2 && (num2 != 2 || num3 != 1)) || (num4 == 3 && (num2 != 0 || num3 != 0 || num5 == 0)) || (num4 == 4 && num2 != 3) || (num4 == 0 && num2 != 0) || (nativeShieldLeafQuality.HasFlag(NativeShieldLeafQuality.SourceIdentity) && (!flag2 || (nativeShieldLeafThreat.MoveHash == 0L && !flag))) || (flag && (!nativeShieldLeafQuality.HasFlag(NativeShieldLeafQuality.SourceIdentity) || !flag2 || !flag3)) || (nativeShieldLeafQuality.HasFlag(NativeShieldLeafQuality.UniqueLeaf) && (!nativeShieldLeafQuality.HasFlag(NativeShieldLeafQuality.LeafMember) || U64(raw, 48) == 0L)))
		{
			return false;
		}
		record = new NativeShieldLeafRecord(sequence, U64(raw, 8), U64(raw, 16), U64(raw, 24), U64(raw, 32), U64(raw, 40), U64(raw, 48), U64(raw, 56), U64(raw, 64), U64(raw, 72), nativeShieldLeafThreat, ReadMove(raw, 144), ReadMove(raw, 168), num, U32(raw, 196), U32(raw, 200), U32(raw, 204), U32(raw, 208), num3, num5, num2, differenceMove, num4, nativeShieldLeafQuality);
		return true;
		static NativeShieldLeafMove ReadMove(byte[] b, int p)
		{
			return new NativeShieldLeafMove(U64(b, p), U64(b, p + 8), U32(b, p + 16), U32(b, p + 20));
		}
		static NativeShieldLeafThreat ReadThreat(byte[] b, int p)
		{
			return new NativeShieldLeafThreat(U64(b, p), U64(b, p + 8), U64(b, p + 16), U64(b, p + 24), U64(b, p + 32), U32(b, p + 40), U32(b, p + 44), U64(b, p + 48), U64(b, p + 56));
		}
	}

	public NativeParryWindowReceiptStatus? ReadParryWindowReceiptStatus()
	{
		if (_state == 0L || !_memory.IsAlive)
		{
			return null;
		}
		for (int i = 0; i < 3; i++)
		{
			byte[] array = _memory.ReadExact(_state + 564376, 16);
			ulong num = U64(array, 0);
			uint num2 = U32(array, 8);
			uint num3 = U32(array, 12);
			if (num2 >= 8 || num2 != num % 8 || num < _parryWindowReadSequence)
			{
				_parryWindowMalformed++;
				return new NativeParryWindowReceiptStatus(Bound: true, num, num2, num3, _parryWindowReadSequence, Array.Empty<NativeParryWindowReceipt>(), _parryWindowReaderOverwritten, ReadUnstable: true, _parryWindowMalformed);
			}
			ulong num4 = _parryWindowReadSequence + 1;
			ulong num5 = OldestParryWindowSequence(num);
			ulong num6 = ((num4 < num5) ? (num5 - num4) : 0);
			ulong num7 = ((num6 == 0L) ? _parryWindowReadSequence : (num5 - 1));
			List<NativeParryWindowReceipt> list = new List<NativeParryWindowReceipt>();
			ulong num8 = 0uL;
			bool flag = false;
			for (ulong num9 = num7 + 1; num9 <= num; num9++)
			{
				if (num9 > long.MaxValue)
				{
					flag = true;
					break;
				}
				int num10 = (int)((num9 - 1) % 8);
				ulong address = _state + (ulong)(564392 + num10 * 240);
				ulong num11 = U64(_memory.ReadExact(address, 8), 0);
				byte[] array2 = _memory.ReadExact(address, 240);
				ulong num12 = U64(_memory.ReadExact(address, 8), 0);
				ulong num13 = num9 * 2;
				if (num11 != num13 || num12 != num13 || U64(array2, 0) != num13)
				{
					flag = true;
					break;
				}
				if (TryReadParryWindowReceipt(array2, num9, out NativeParryWindowReceipt receipt))
				{
					list.Add(receipt);
				}
				else
				{
					num8++;
				}
				num7 = num9;
			}
			byte[] array3 = _memory.ReadExact(_state + 564376, 16);
			checked
			{
				if (((ReadOnlySpan<byte>)array.AsSpan()).SequenceEqual((ReadOnlySpan<byte>)array3))
				{
					if (!flag)
					{
						_parryWindowReadSequence = num7;
						_parryWindowReaderOverwritten += num6;
						_parryWindowMalformed += num8;
					}
					else
					{
						list.Clear();
					}
					return new NativeParryWindowReceiptStatus(Bound: true, num, num2, num3, _parryWindowReadSequence, list, _parryWindowReaderOverwritten, flag, _parryWindowMalformed);
				}
			}
		}
		return new NativeParryWindowReceiptStatus(Bound: true, _parryWindowReadSequence, 0u, 0uL, _parryWindowReadSequence, Array.Empty<NativeParryWindowReceipt>(), _parryWindowReaderOverwritten, ReadUnstable: true, _parryWindowMalformed);
	}

	internal static bool TryReadArrowGuardPointHeader(byte[] raw, out NativeArrowGuardPointStatus status)
	{
		status = NativeArrowGuardPointStatus.Unavailable("short_guard_point_header");
		if (raw.Length != 104)
		{
			return false;
		}
		ulong num = U64(raw, 0);
		ulong num2 = U64(raw, 8);
		ulong num3 = U64(raw, 16);
		if (num2 > num || num3 > num || num2 > num - num3 || U32(raw, 72) > 64 || U32(raw, 76) > 9 || U32(raw, 80) > 2 || U32(raw, 92) > 1 || (U32(raw, 92) != 0 && U64(raw, 96) == 0L))
		{
			status = NativeArrowGuardPointStatus.Unavailable("invalid_guard_point_header");
			return false;
		}
		status = new NativeArrowGuardPointStatus(Readable: true, Unknown: false, null, num, num2, num3, U64(raw, 24), U64(raw, 32), U64(raw, 40), U64(raw, 48), U64(raw, 56), U64(raw, 64), U32(raw, 72), U32(raw, 76), U32(raw, 80), U32(raw, 84), U32(raw, 88), U32(raw, 92) != 0, U64(raw, 96));
		return true;
	}

	internal static bool TryReadCurrentActionProtection(byte[] raw, out NativeCurrentActionProtectionStatus status)
	{
		status = NativeCurrentActionProtectionStatus.Unavailable;
		if (raw.Length != 208)
		{
			return false;
		}
		ulong num = U64(raw, 0);
		int num2 = BitConverter.ToInt32(raw, 56);
		bool flag = U64(raw, 8) > num || U64(raw, 16) > num || U64(raw, 32) > num;
		if (!flag)
		{
			bool flag2 = ((num2 < -1 || num2 > 1) ? true : false);
			flag = flag2;
		}
		if (flag || U32(raw, 48) > 8 || U32(raw, 52) > 64 || U32(raw, 60) != 0 || U32(raw, 176) > 2 || U32(raw, 180) > 15 || U32(raw, 184) > 1 || U32(raw, 188) > 1 || U32(raw, 192) > 255 || U32(raw, 196) > 1 || U64(raw, 200) != 0L)
		{
			return false;
		}
		if (num != 0L && num2 == 0 && (U32(raw, 160) > 8 || U32(raw, 164) > 64))
		{
			return false;
		}
		bool flag3 = (U64(raw, 88) & 0x10100) != 0;
		bool flag4 = U32(raw, 188) != 0;
		bool flag5 = U32(raw, 196) != 0;
		if (flag4 && flag5 != (U32(raw, 192) != 0))
		{
			return false;
		}
		if (num != 0L && num2 == 1 && !flag3 && !(flag4 && flag5))
		{
			return false;
		}
		if (num != 0L && num2 == 0 && (flag3 || flag5 || !flag4))
		{
			return false;
		}
		status = new NativeCurrentActionProtectionStatus(Readable: true, num == 0L || num2 < 0, num, U64(raw, 8), U64(raw, 16), U64(raw, 24), U64(raw, 32), U64(raw, 40), U32(raw, 48), U32(raw, 52), num2, U64(raw, 64), U64(raw, 72), U64(raw, 88), U64(raw, 104), U64(raw, 120), U64(raw, 128), U64(raw, 152), U32(raw, 160), U32(raw, 164), U32(raw, 176), U32(raw, 180), U32(raw, 184) != 0, U32(raw, 188) != 0, U32(raw, 192), U32(raw, 196) != 0);
		return true;
	}

	public NativeParryRuntimeStatus ReadParryRuntimeStatus()
	{
		if (_state == 0L || !_memory.IsAlive)
		{
			return NativeParryRuntimeStatus.UnknownTail("state_unavailable", readable: false);
		}
		try
		{
			(byte[], string, uint?) tuple = ReadParryRuntimeSnapshot((int offset, int length) => _memory.ReadExact(_state + (ulong)(663360 + offset), length));
			if (tuple.Item1 == null)
			{
				return NativeParryRuntimeStatus.UnknownTail(tuple.Item2 ?? "unstable", readable: true, tuple.Item3);
			}
			NativeParryRuntimeStatus status;
			string error;
			return TryReadParryRuntimeTail(tuple.Item1, out status, out error) ? status : NativeParryRuntimeStatus.UnknownTail(error ?? "invalid_tail", readable: true, tuple.Item3);
		}
		catch (Exception ex) when (((ex is IOException || ex is ArgumentOutOfRangeException || ex is OverflowException || ex is Win32Exception) ? 1 : 0) != 0)
		{
			return NativeParryRuntimeStatus.UnknownTail("unreadable_or_legacy_short_state", readable: false);
		}
	}

	internal static (byte[]? Bytes, string? Reason, uint? Revision) ReadParryRuntimeSnapshot(Func<int, int, byte[]> read, int attempts = 3)
	{
		bool flag = false;
		for (int i = 0; i < attempts; i++)
		{
			byte[] array = read(0, 128);
			if (array.Length != 128)
			{
				return (Bytes: null, Reason: "short_header", Revision: null);
			}
			uint num = U32(array, 0);
			if ((num & 1) != 0)
			{
				flag = true;
				continue;
			}
			byte[] array2 = read(0, 18400);
			if (array2.Length != 18400)
			{
				return (Bytes: null, Reason: "short_tail", Revision: num);
			}
			byte[] array3 = read(0, 128);
			if (array3.Length != 128)
			{
				return (Bytes: null, Reason: "short_header", Revision: num);
			}
			uint num2 = U32(array3, 0);
			if (num == num2 && (num2 & 1) == 0 && U32(array2, 0) == num && ((ReadOnlySpan<byte>)array.AsSpan()).SequenceEqual((ReadOnlySpan<byte>)array3))
			{
				return (Bytes: array2, Reason: null, Revision: num);
			}
		}
		return (Bytes: null, Reason: flag ? "odd_revision" : "seqlock_unstable", Revision: null);
	}

	internal static bool TryReadParryRuntimeTail(byte[] raw, out NativeParryRuntimeStatus status, out string? error)
	{
		status = NativeParryRuntimeStatus.UnknownTail("invalid_tail");
		error = null;
		if (raw.Length != 18400)
		{
			error = "short_tail";
			return false;
		}
		uint num = U32(raw, 0);
		if ((num & 1) != 0)
		{
			error = "odd_revision";
			return false;
		}
		uint num2 = U32(raw, 4);
		uint num3 = U32(raw, 8);
		uint num4 = U32(raw, 12);
		if (num == 0 && ((num4 & 0xFFFFFFBFu) != 0 || ((ReadOnlySpan<byte>)raw.AsSpan(4, 8)).IndexOfAnyExcept((byte)0) >= 0 || ((ReadOnlySpan<byte>)raw.AsSpan(16)).IndexOfAnyExcept((byte)0) >= 0))
		{
			error = "unpublished_revision_with_data";
			return false;
		}
		if (num2 > 8 || num3 > 15)
		{
			error = "invalid_stage_or_reason";
			return false;
		}
		if ((num4 & 0xFFFFF000u) != 0)
		{
			error = "invalid_header_flags";
			return false;
		}
		ulong num5 = U64(raw, 14040);
		if (num5 > 18446744073709551583uL)
		{
			error = "receipt_sequence_overflow";
			return false;
		}
		List<NativeParryRuntimeBudget> list = new List<NativeParryRuntimeBudget>();
		Dictionary<uint, NativeParryRuntimeBudget> dictionary = new Dictionary<uint, NativeParryRuntimeBudget>();
		for (uint num6 = 0u; num6 < 64; num6++)
		{
			int num7 = (int)(728 + num6 * 208);
			NativeParryRuntimeBudget nativeParryRuntimeBudget = ReadParryRuntimeBudget(raw, num7);
			if (nativeParryRuntimeBudget.Flags > 255 || (nativeParryRuntimeBudget.Flags & 0x80) != 0 || U32(raw, num7 + 204) > 2)
			{
				error = "invalid_budget_slot";
				return false;
			}
			if (HasParryRuntimeSourceData(nativeParryRuntimeBudget.Source) || nativeParryRuntimeBudget.Generation.HasValue || nativeParryRuntimeBudget.PlayerGameObject.HasValue || nativeParryRuntimeBudget.LastEpoch.HasValue)
			{
				list.Add(nativeParryRuntimeBudget);
				dictionary.Add(num6, nativeParryRuntimeBudget);
			}
		}
		NativeParryRuntimeBudget nativeParryRuntimeBudget2 = ReadParryRuntimeBudget(raw, 128);
		if (nativeParryRuntimeBudget2.Flags > 255 || U32(raw, 332) > 2)
		{
			error = "invalid_guard_owner_slot";
			return false;
		}
		if ((nativeParryRuntimeBudget2.Flags & 0x80) != 0 && (nativeParryRuntimeBudget2.Lifetime != "proved_ended" || (nativeParryRuntimeBudget2.Flags & 2) == 0))
		{
			error = "invalid_guard_owner_slot";
			return false;
		}
		if (!HasParryRuntimeSourceData(nativeParryRuntimeBudget2.Source) && !nativeParryRuntimeBudget2.Generation.HasValue && !nativeParryRuntimeBudget2.PlayerGameObject.HasValue && !nativeParryRuntimeBudget2.LastEpoch.HasValue)
		{
			nativeParryRuntimeBudget2 = null;
		}
		NativeParryRuntimeLease nativeParryRuntimeLease = ReadParryRuntimeLease(raw, 336);
		if (nativeParryRuntimeLease.Stage > 8 || nativeParryRuntimeLease.Reason > 15)
		{
			error = "invalid_lease_stage_or_reason";
			return false;
		}
		if (nativeParryRuntimeLease.UnknownFlags != 0)
		{
			error = "invalid_lease_flags";
			return false;
		}
		if ((nativeParryRuntimeLease.SameActiveSource && (nativeParryRuntimeLease.Flags & 2) == 0) || (nativeParryRuntimeLease.RepressQueryClaimed && (nativeParryRuntimeLease.Flags & 0x1C) != 28))
		{
			error = "invalid_lease_flags";
			return false;
		}
		if (nativeParryRuntimeLease.Stage == 0 && nativeParryRuntimeLease.Reason == 0 && nativeParryRuntimeLease.Flags == 0 && !HasParryRuntimeSourceData(nativeParryRuntimeLease.Source) && !nativeParryRuntimeLease.Token.HasValue && !nativeParryRuntimeLease.Generation.HasValue)
		{
			nativeParryRuntimeLease = null;
		}
		List<NativeParryRuntimeReceipt> list2 = new List<NativeParryRuntimeReceipt>();
		int num8 = (int)Math.Min(num5, 32uL);
		ulong num9 = (ulong)((long)num5 - (long)num8 + 1);
		int num10 = 0;
		while (num10 < num8)
		{
			ulong num11 = num9 + (ulong)num10;
			int num12 = (int)((num11 - 1) % 32);
			int num13 = 14048 + num12 * 136;
			if (U64(raw, num13) != num11)
			{
				error = "invalid_receipt_slot";
				return false;
			}
			if (U32(raw, num13 + 116) > 64)
			{
				error = "invalid_receipt_fields";
				return false;
			}
			NativeParryRuntimeReceipt nativeParryRuntimeReceipt = ReadParryRuntimeReceipt(raw, num13, dictionary);
			if (nativeParryRuntimeReceipt.Stage <= 9 && nativeParryRuntimeReceipt.Reason <= 22)
			{
				uint? budgetSlot = nativeParryRuntimeReceipt.BudgetSlot;
				if (budgetSlot.HasValue)
				{
					uint valueOrDefault = budgetSlot.GetValueOrDefault();
					if (valueOrDefault >= 64)
					{
						goto IL_0424;
					}
				}
				if (nativeParryRuntimeReceipt.UnknownFlags == 0 && (!nativeParryRuntimeReceipt.FirstStartup || (!nativeParryRuntimeReceipt.SameActiveSource && !nativeParryRuntimeReceipt.RepressQueryClaimed)) && (!nativeParryRuntimeReceipt.SameActiveSource || nativeParryRuntimeReceipt.ActualGuard) && (!nativeParryRuntimeReceipt.RepressQueryClaimed || (nativeParryRuntimeReceipt.Flags & 0x1C) == 28))
				{
					list2.Add(nativeParryRuntimeReceipt);
					num10++;
					continue;
				}
			}
			goto IL_0424;
			IL_0424:
			error = "invalid_receipt_fields";
			return false;
		}
		status = new NativeParryRuntimeStatus(Readable: true, Unknown: false, null, num, num2, ParryStageName(num2), num3, ParryReasonName(num3), num4, U64(raw, 16), NullableU64(raw, 24), NullableU64(raw, 32), U64(raw, 40), U64(raw, 48), U64(raw, 56), U64(raw, 64), U64(raw, 72), U64(raw, 80), U64(raw, 88), NullableU64(raw, 96), NullableU64(raw, 104), NullableU64(raw, 112), NullableU64(raw, 120), nativeParryRuntimeBudget2, nativeParryRuntimeLease, num5, list, list2, 0uL);
		return true;
	}

	private static NativeParryRuntimeBudget ReadParryRuntimeBudget(byte[] raw, int at)
	{
		ulong?[] array = new ulong?[14];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = NullableU64(raw, at + 64 + i * 8);
		}
		return new NativeParryRuntimeBudget(ReadParryRuntimeSource(raw, at, array), NullableU64(raw, at + 176), NullableU64(raw, at + 184), NullableU64(raw, at + 192), U32(raw, at + 200), ParryLifetimeName(U32(raw, at + 204)));
	}

	private static NativeParryRuntimeSource ReadParryRuntimeSource(byte[] raw, int at, IReadOnlyList<ulong?> facts)
	{
		return new NativeParryRuntimeSource(NullableU64(raw, at), NullableU64(raw, at + 8), NullableU64(raw, at + 16), NullableU64(raw, at + 24), NullableU64(raw, at + 32), NullableU32(raw, at + 40), NullableU32(raw, at + 44), NullableU64(raw, at + 48), NullableU64(raw, at + 56), facts, ParrySourceFamily(facts));
	}

	private static NativeParryRuntimeLease ReadParryRuntimeLease(byte[] raw, int at)
	{
		ulong?[] array = new ulong?[14];
		for (int i = 0; i < 14; i++)
		{
			array[i] = NullableU64(raw, at + 64 + 8 * i);
		}
		uint num = U32(raw, at + 332);
		uint num2 = U32(raw, at + 336);
		return new NativeParryRuntimeLease(ReadParryRuntimeSource(raw, at, array), ReadParryRuntimeSource(raw, at + 176, Array.Empty<ulong?>()), NullableU64(raw, at + 240), NullableU64(raw, at + 248), NullableU64(raw, at + 256), NullableU64(raw, at + 264), NullableU64(raw, at + 272), NullableU64(raw, at + 280), NullableU64(raw, at + 288), NullableU64(raw, at + 296), NullableU64(raw, at + 304), NullableU64(raw, at + 312), NullableU32(raw, at + 320), NullableU32(raw, at + 324), NullableU32(raw, at + 328), num, ParryStageName(num), num2, ParryReasonName(num2), U32(raw, at + 340), U32(raw, at + 344), U32(raw, at + 348), NullableFloat(raw, at + 352), NullableFloat(raw, at + 356), NullableFloat(raw, at + 360), NullableFloat(raw, at + 364), NullableU64(raw, at + 368), NullableU64(raw, at + 376), NullableU32(raw, at + 384));
	}

	private static NativeParryRuntimeReceipt ReadParryRuntimeReceipt(byte[] raw, int at, IReadOnlyDictionary<uint, NativeParryRuntimeBudget> budgets)
	{
		uint num = U32(raw, at + 116);
		uint? budgetSlot = ((num < 64) ? new uint?(num) : ((uint?)null));
		object obj;
		if (budgetSlot.HasValue)
		{
			uint valueOrDefault = budgetSlot.GetValueOrDefault();
			if (budgets.TryGetValue(valueOrDefault, out NativeParryRuntimeBudget value))
			{
				obj = value.Source.SourceFamily;
				goto IL_0052;
			}
		}
		obj = "sourceFamily_unknown";
		goto IL_0052;
		IL_0052:
		string sourceFamily = (string)obj;
		return new NativeParryRuntimeReceipt(U64(raw, at), NullableU64(raw, at + 8), NullableU64(raw, at + 16), NullableU64(raw, at + 24), NullableU64(raw, at + 32), NullableU64(raw, at + 40), NullableU64(raw, at + 48), NullableU64(raw, at + 56), NullableU64(raw, at + 64), NullableU64(raw, at + 72), NullableU64(raw, at + 80), NullableU64(raw, at + 88), U32(raw, at + 96), U32(raw, at + 100), U32(raw, at + 104), ParryStageName(U32(raw, at + 104)), U32(raw, at + 108), ParryReasonName(U32(raw, at + 108)), U32(raw, at + 112), budgetSlot, NullableFloat(raw, at + 120), NullableFloat(raw, at + 124), NullableFloat(raw, at + 128), NullableFloat(raw, at + 132), sourceFamily);
	}

	private static bool HasParryRuntimeSourceData(NativeParryRuntimeSource source)
	{
		if (!source.Owner.HasValue && !source.GameObject.HasValue && !source.Target.HasValue && !source.Collision.HasValue && !source.Snapshot.HasValue && !source.Sequence.HasValue && !source.Epoch.HasValue && !source.MoveHash.HasValue)
		{
			return source.Facts.Any((ulong? value) => value.HasValue);
		}
		return true;
	}

	private static ulong? NullableU64(byte[] b, int at)
	{
		ulong num = U64(b, at);
		if (num != 0L)
		{
			return num;
		}
		return null;
	}

	private static uint? NullableU32(byte[] b, int at)
	{
		uint num = U32(b, at);
		if (num != 0)
		{
			return num;
		}
		return null;
	}

	private static float? NullableFloat(byte[] b, int at)
	{
		float num = BitConverter.ToSingle(b, at);
		if (!float.IsFinite(num))
		{
			return null;
		}
		return num;
	}

	private static string ParrySourceFamily(IReadOnlyList<ulong?> facts)
	{
		if (facts.Count == 0)
		{
			return "sourceFamily_unknown";
		}
		return facts[0] switch
		{
			2uL => "arrow", 
			4uL => "prepared_or_authored_wave", 
			8uL => "concussion", 
			16uL => "beam", 
			32uL => "dynamic_physical", 
			64uL => "explicit_physical", 
			_ => "sourceFamily_unknown", 
		};
	}

	private static string ParryLifetimeName(uint value)
	{
		return value switch
		{
			0u => "proved_ended", 
			1u => "witnessed_current", 
			2u => "unknown", 
			_ => "invalid", 
		};
	}

	private static string ParryStageName(uint value)
	{
		return value switch
		{
			0u => "idle", 
			1u => "resource_reference", 
			2u => "release", 
			3u => "wait_up", 
			4u => "ready", 
			5u => "requested", 
			6u => "started", 
			7u => "reset", 
			8u => "cancelled", 
			9u => "first_reference", 
			_ => "unknown", 
		};
	}

	private static string ParryReasonName(uint value)
	{
		return value switch
		{
			0u => "none", 
			1u => "disabled", 
			2u => "identity", 
			3u => "resource", 
			4u => "manual", 
			5u => "competing", 
			6u => "history", 
			7u => "deadline", 
			8u => "native_rejected", 
			9u => "no_reset", 
			10u => "capacity", 
			11u => "ownership", 
			12u => "lifetime_unknown", 
			13u => "no_parry", 
			14u => "window", 
			15u => "roster", 
			16u => "no_future_admission", 
			17u => "queue_effect_unknown", 
			18u => "offer_consumption_unknown", 
			19u => "resource_unknown", 
			20u => "qualification_not_positive", 
			21u => "world_unavailable", 
			22u => "current_guard_not_positive", 
			_ => "unknown", 
		};
	}

	internal static ulong OldestParryWindowSequence(ulong writes)
	{
		if (writes <= 8)
		{
			return 1uL;
		}
		return writes - 8 + 1;
	}

	internal static ulong ParryWindowSequencesLost(ulong cursor, ulong writes)
	{
		if (writes < cursor)
		{
			return 0uL;
		}
		ulong num = cursor + 1;
		ulong num2 = OldestParryWindowSequence(writes);
		if (num >= num2)
		{
			return 0uL;
		}
		return num2 - num;
	}

	internal static bool TryReadParryWindowReceipt(byte[] bytes, ulong ringSequence, out NativeParryWindowReceipt receipt)
	{
		receipt = null;
		bool flag = bytes.Length >= 240 && (U32(bytes, 152) & 0x100) != 0;
		if (bytes.Length != 240 || ringSequence == 0L || ringSequence > long.MaxValue || U64(bytes, 0) != ringSequence * 2 || (U64(bytes, 0) & 1) != 0L || U64(bytes, 24) == 0L || U64(bytes, 32) == 0L || U64(bytes, 56) == 0L || U64(bytes, 64) == 0L || U64(bytes, 80) == 0L || (!flag && (U64(bytes, 40) == 0L || U64(bytes, 48) == 0L)) || (flag && (U64(bytes, 8) == 0L || U64(bytes, 56) == 0L || U32(bytes, 120) == 0)) || U32(bytes, 120) == 0 || U32(bytes, 124) != 1 || U32(bytes, 132) > 1 || U32(bytes, 156) > 8192 || U16(bytes, 186) > 1)
		{
			return false;
		}
		receipt = new NativeParryWindowReceipt(ringSequence, U64(bytes, 8), U64(bytes, 16), U64(bytes, 24), U64(bytes, 32), NullableU64(bytes, 40), NullableU64(bytes, 48), U64(bytes, 56), U64(bytes, 64), U64(bytes, 72), U64(bytes, 80), U64(bytes, 88), U64(bytes, 96), U64(bytes, 104), U64(bytes, 112), U32(bytes, 120), U32(bytes, 124), U32(bytes, 128), U32(bytes, 132), U32(bytes, 136), U32(bytes, 140), U32(bytes, 144), U32(bytes, 148), U32(bytes, 152), U32(bytes, 156), U32(bytes, 160), U32(bytes, 164), U32(bytes, 168), U32(bytes, 172), U16(bytes, 176), U16(bytes, 178), U16(bytes, 180), U16(bytes, 182), U16(bytes, 184), U16(bytes, 186), Number(bytes, 188), Number(bytes, 192), Number(bytes, 196), Number(bytes, 200), Number(bytes, 204), Number(bytes, 208), Number(bytes, 212), Number(bytes, 216), Number(bytes, 220), Number(bytes, 224), Number(bytes, 228), Number(bytes, 232), Number(bytes, 236));
		return true;
		static float? Number(byte[] b, int offset)
		{
			float num = BitConverter.ToSingle(b, offset);
			if (!float.IsFinite(num))
			{
				return null;
			}
			return num;
		}
	}

	internal static bool TryReadArrowSamplerRecord(byte[] bytes, out NativeArrowSamplerRecord record)
	{
		record = null;
		if (bytes.Length != 384)
		{
			return false;
		}
		uint num = U32(bytes, 112);
		if ((num < 1 || num > 7) ? true : false)
		{
			return false;
		}
		NativeArrowSamplerKind nativeArrowSamplerKind = (NativeArrowSamplerKind)num;
		uint num2 = U32(bytes, 116);
		bool flag;
		bool flag2;
		switch (nativeArrowSamplerKind)
		{
		case NativeArrowSamplerKind.Contact:
			flag2 = ((num2 == 12986776 || num2 == 12987209 || num2 == 12987497) ? true : false);
			flag = flag2;
			break;
		case NativeArrowSamplerKind.Predict:
			flag = num2 == 12989541;
			break;
		case NativeArrowSamplerKind.Consume:
			flag = num2 == 13716322;
			break;
		case NativeArrowSamplerKind.ForecastContactFilter:
			flag = num2 == 0;
			break;
		case NativeArrowSamplerKind.BirthFlight:
			flag = num2 == 0;
			break;
		case NativeArrowSamplerKind.BirthKind0Input:
			flag = num2 == 0;
			break;
		case NativeArrowSamplerKind.ScanReceipt:
			flag = num2 == 0;
			break;
		default:
			flag = false;
			break;
		}
		bool num3 = flag;
		uint num4 = U32(bytes, 124);
		uint num5 = U32(bytes, 120);
		flag = !num3;
		if (!flag)
		{
			bool flag3 = nativeArrowSamplerKind == NativeArrowSamplerKind.Contact;
			if (flag3)
			{
				bool flag4 = (num4 == 118 && ((num5 & 1) == 0 || (num5 & 0x100000) != 0)) || (num4 == 0 && ((num5 & 0x100000) == 0 || (num5 & 1) != 0));
				if (!flag4)
				{
					bool flag5 = ((num4 == 0 || num4 == 118) ? true : false);
					flag4 = !flag5;
				}
				flag3 = flag4;
			}
			flag = flag3;
		}
		flag2 = flag;
		if (!flag2)
		{
			bool flag3 = nativeArrowSamplerKind == NativeArrowSamplerKind.Predict;
			if (flag3)
			{
				bool flag4 = (num4 == 224 && ((num5 & 0x800) == 0 || (num5 & 0x400000) != 0)) || (num4 == 0 && (num5 & 0x400020) == 0);
				if (!flag4)
				{
					bool flag5 = ((num4 == 0 || num4 == 224) ? true : false);
					flag4 = !flag5;
				}
				flag3 = flag4;
			}
			flag2 = flag3;
		}
		if (flag2 || (nativeArrowSamplerKind == NativeArrowSamplerKind.Consume && num4 != 0) || (nativeArrowSamplerKind == NativeArrowSamplerKind.ForecastContactFilter && (num4 != 192 || (num5 & 0x2000000) == 0 || U64(bytes, 104) > uint.MaxValue || U64(bytes, 88) != U64(bytes, 208) || U64(bytes, 96) != U64(bytes, 216))) || (nativeArrowSamplerKind == NativeArrowSamplerKind.BirthFlight && (num4 != 224 || (num5 & 0x4000000) == 0 || U64(bytes, 104) > 1 || U32(bytes, 360) != 1 || (U32(bytes, 204) & 0xFFFFC000u) != 0 || U32(bytes, 356) > 14)) || (nativeArrowSamplerKind == NativeArrowSamplerKind.BirthKind0Input && (num4 != 160 || (num5 & 0x8000000) == 0 || U64(bytes, 104) > 1 || U32(bytes, 128) > 1 || U32(bytes, 296) != 1 || (U32(bytes, 264) & 0xFFFFFE00u) != 0 || U32(bytes, 268) > 14 || U32(bytes, 300) > 10)) || (nativeArrowSamplerKind == NativeArrowSamplerKind.ScanReceipt && (num4 != 224 || U32(bytes, 144) != 827540289 || U32(bytes, 148) != 1 || U64(bytes, 32) == 0L || U64(bytes, 32) != U64(bytes, 40) || U64(bytes, 160) != U64(bytes, 88) || U64(bytes, 168) != U64(bytes, 96) || U64(bytes, 176) != U64(bytes, 24))))
		{
			return false;
		}
		if (nativeArrowSamplerKind == NativeArrowSamplerKind.BirthKind0Input && (U32(bytes, 264) & 0x102) == 258)
		{
			return false;
		}
		flag2 = nativeArrowSamplerKind == NativeArrowSamplerKind.BirthKind0Input && U32(bytes, 268) == 10;
		if (flag2)
		{
			uint num6 = U32(bytes, 264);
			flag = ((num6 == 255 || num6 == 509) ? true : false);
			flag2 = !flag || U64(bytes, 104) != 1 || U32(bytes, 128) != 1 || U32(bytes, 300) != 1 || bytes[144] != 0;
		}
		if (flag2)
		{
			return false;
		}
		if (nativeArrowSamplerKind == NativeArrowSamplerKind.BirthFlight)
		{
			uint num7 = U32(bytes, 204);
			bool flag6 = (num7 & 0x80) != 0;
			uint num8 = U32(bytes, 356);
			uint num9 = U32(bytes, 200);
			if ((num7 & 0x2800) == 10240)
			{
				return false;
			}
			if (num9 == 1)
			{
				flag2 = num7 == 1023 && U32(bytes, 128) == 1 && U64(bytes, 184) == 0;
			}
			else
			{
				flag = num9 == 0;
				if (flag)
				{
					bool flag3 = ((num7 == 8191 || num7 == 14335) ? true : false);
					flag = flag3;
				}
				flag2 = flag && U32(bytes, 128) == 0;
			}
			bool flag7 = flag2;
			if (flag6 != (num8 == 10) || (flag6 && (!flag7 || U64(bytes, 104) != 1 || U32(bytes, 196) != 1 || !float.IsFinite(F32(bytes, 208)) || (num9 == 1 && F32(bytes, 208) <= 0f))))
			{
				return false;
			}
			if (flag6)
			{
				for (int i = 0; i < 4; i++)
				{
					if (F32(bytes, 296 + i * 4) != 0f || !float.IsFinite(F32(bytes, 336 + i * 4)))
					{
						return false;
					}
				}
			}
		}
		bool flag8 = U64(bytes, 32) != 0L && U64(bytes, 32) == U64(bytes, 40);
		uint num10 = 7340032u;
		bool flag9 = (num5 & 0x7C0) == 1984 && (num5 & num10) == 0 && (nativeArrowSamplerKind != NativeArrowSamplerKind.Predict || num4 == 224) && flag8 && U64(bytes, 40) != 0L && U64(bytes, 48) != 0L && U64(bytes, 56) != 0L && U64(bytes, 64) != 0L && U64(bytes, 72) != 0L && U64(bytes, 80) != 0L && (num5 & 0xE0030) == 0;
		if (nativeArrowSamplerKind == NativeArrowSamplerKind.BirthFlight)
		{
			flag9 &= U64(bytes, 104) == 1 && (U32(bytes, 204) & 0x210) == 528;
		}
		if (nativeArrowSamplerKind == NativeArrowSamplerKind.BirthKind0Input)
		{
			flag9 &= U64(bytes, 104) == 1 && (U32(bytes, 264) & 0x10) != 0;
		}
		flag2 = nativeArrowSamplerKind - 4 <= NativeArrowSamplerKind.Predict;
		bool flag10 = !flag2 && (num5 & 0x10004) == 65540 && U64(bytes, 16) != 0L && U64(bytes, 24) != 0L && (num5 & (0xE0020 | num10)) == 0;
		string identityStatus = (((num5 & 0xA0010) != 0 || !flag8) ? "ambiguous" : (nativeArrowSamplerKind switch
		{
			NativeArrowSamplerKind.ScanReceipt => "manager_roster_receipt", 
			NativeArrowSamplerKind.BirthKind0Input => flag9 ? "birth_input_key" : "unknown", 
			NativeArrowSamplerKind.BirthFlight => flag9 ? "birth_key" : "unknown", 
			NativeArrowSamplerKind.ForecastContactFilter => flag9 ? "forecast_key" : "unknown", 
			_ => (!flag10) ? "unknown" : (((num5 & 8) != 0) ? "candidate" : (flag9 ? "exact_key" : "unknown")), 
		}));
		byte[] array = new byte[checked((int)num4)];
		if (num4 != 0)
		{
			Array.Copy(bytes, 144, array, 0, array.Length);
		}
		record = new NativeArrowSamplerRecord(U64(bytes, 8), U64(bytes, 16), U64(bytes, 24), U64(bytes, 32), U64(bytes, 40), U64(bytes, 48), U64(bytes, 56), U64(bytes, 64), U64(bytes, 72), U64(bytes, 80), U64(bytes, 88), U64(bytes, 96), U64(bytes, 104), nativeArrowSamplerKind, num2, num5, num4, U32(bytes, 128), U32(bytes, 132), U32(bytes, 136), array, flag9, flag10, SameHitProven: false, identityStatus);
		return true;
	}

	public void Detach()
	{
		Detach(allowPartial: false);
	}

	private NativeArrowPhaseStatus? ReadArrowPhaseSnapshot()
	{
		byte[] before = _memory.ReadExact(_state + 430984, 176);
		byte[] array = _memory.ReadExact(_state + 430984, 9392);
		byte[] after = _memory.ReadExact(_state + 430984, 176);
		bool snapshotStable = ArrowPhaseHeadersStable(before, array, after);
		return ReadArrowPhase(array, snapshotStable);
	}

	internal static bool ArrowPhaseHeadersStable(byte[] before, byte[] snapshot, byte[] after)
	{
		if (before.Length == 176 && after.Length == 176 && snapshot.Length >= 176 && ((ReadOnlySpan<byte>)before.AsSpan()).SequenceEqual((ReadOnlySpan<byte>)after))
		{
			return ((ReadOnlySpan<byte>)before.AsSpan()).SequenceEqual((ReadOnlySpan<byte>)snapshot.AsSpan(0, 176));
		}
		return false;
	}

	internal static NativeArrowPhaseStatus? ReadArrowPhase(byte[] raw, bool snapshotStable = false)
	{
		if (U64(raw, 0) == 0L)
		{
			return null;
		}
		uint num = U32(raw, 156);
		uint num2 = Math.Min(num, 64u);
		List<NativeArrowPhaseEntryStatus> list = new List<NativeArrowPhaseEntryStatus>((int)num2);
		for (int i = 0; i < num2; i++)
		{
			int num3 = 176 + i * 144;
			NativeArrowPhaseSampleStatus nativeArrowPhaseSampleStatus = Sample(num3);
			NativeArrowPhaseSampleStatus nativeArrowPhaseSampleStatus2 = Sample(num3 + 72);
			if (nativeArrowPhaseSampleStatus.Arrow != 0L || nativeArrowPhaseSampleStatus2.Arrow != 0L)
			{
				list.Add(new NativeArrowPhaseEntryStatus(nativeArrowPhaseSampleStatus, nativeArrowPhaseSampleStatus2));
			}
		}
		return new NativeArrowPhaseStatus(U64(raw, 0), U64(raw, 8), U64(raw, 16), U64(raw, 24), U64(raw, 32), U64(raw, 40), U64(raw, 48), U64(raw, 56), U64(raw, 64), U64(raw, 72), U64(raw, 80), U64(raw, 88), U64(raw, 96), U64(raw, 104), U64(raw, 112), U64(raw, 120), U64(raw, 128), U64(raw, 136), U64(raw, 144), Number(raw, 152), U32(raw, 160), U32(raw, 164), U32(raw, 168), list, num, 64u, snapshotStable, U32(raw, 172));
		static float? Number(byte[] b, int at)
		{
			float num4 = BitConverter.ToSingle(b, at);
			if (!float.IsFinite(num4))
			{
				return null;
			}
			return num4;
		}
		NativeArrowPhaseSampleStatus Sample(int at)
		{
			return new NativeArrowPhaseSampleStatus(U64(raw, at), U64(raw, at + 8), U64(raw, at + 16), U64(raw, at + 24), U64(raw, at + 32), Number(raw, at + 40), Number(raw, at + 44), Number(raw, at + 48), U32(raw, at + 52), U32(raw, at + 56), U32(raw, at + 60), U32(raw, at + 64));
		}
	}

	private static NativeBlueSpatialStatus ReadBlueSpatial(byte[] data)
	{
		return new NativeBlueSpatialStatus(Sample(data, 0), Sample(data, 80));
		static NativeBlueSpatialSample Sample(byte[] bytes, int offset)
		{
			float[] playerWorld = (from i in Enumerable.Range(0, 4)
				select BitConverter.ToSingle(bytes, offset + 40 + 4 * i)).ToArray();
			float[] sourceWorld = (from i in Enumerable.Range(0, 4)
				select BitConverter.ToSingle(bytes, offset + 56 + 4 * i)).ToArray();
			uint num = U32(bytes, offset + 76);
			float num2 = BitConverter.ToSingle(bytes, offset + 72);
			return new NativeBlueSpatialSample(U64(bytes, offset), U64(bytes, offset + 8), U64(bytes, offset + 16), U64(bytes, offset + 24), U64(bytes, offset + 32), playerWorld, sourceWorld, ((num & 7) == 7 && float.IsFinite(num2)) ? new float?(num2) : ((float?)null), num);
		}
	}

	private NativeNeutralMotionStatus? ReadNeutralMotionStatus()
	{
		uint num = U32(_memory.ReadExact(_state + 568560, 16), 0);
		if ((num & 1) != 0 || num == _neutralMotionReadRevision)
		{
			return _lastNeutralMotionStatus;
		}
		byte[] array = _memory.ReadExact(_state + 568560, 624);
		byte[] b = _memory.ReadExact(_state + 568560, 4);
		if (U32(array, 0) != num || U32(b, 0) != num)
		{
			return _lastNeutralMotionStatus;
		}
		_neutralMotionReadRevision = num;
		return _lastNeutralMotionStatus = ParseNeutralMotionState(array);
	}

	private NativeRefreshBoundaryStatus ReadRefreshBoundaryStatus()
	{
		byte[] b = _memory.ReadExact(_state + 690376, 64);
		ulong num = U64(b, 0);
		if ((num & 1) != 0L)
		{
			NativeRefreshBoundaryStatus? obj = _lastRefreshBoundaryStatus ?? new NativeRefreshBoundaryStatus(num, U64(b, 8), U64(b, 16), U64(b, 24), U64(b, 32), U64(b, 40), U32(b, 48), U32(b, 52), U32(b, 56), Array.Empty<NativeRefreshBoundaryReceipt>());
			return obj with
			{
				ReadUnstable = true
			};
		}
		NativeRefreshBoundaryStatus lastRefreshBoundaryStatus = _lastRefreshBoundaryStatus;
		if ((object)lastRefreshBoundaryStatus != null && lastRefreshBoundaryStatus.Revision == num && lastRefreshBoundaryStatus.Writes == U64(b, 8) && lastRefreshBoundaryStatus.Dropped == U64(b, 24) && lastRefreshBoundaryStatus.Overwrites == U64(b, 16))
		{
			return lastRefreshBoundaryStatus;
		}
		byte[] array = _memory.ReadExact(_state + 690376, 16448);
		byte[] b2 = _memory.ReadExact(_state + 690376, 8);
		NativeRefreshBoundaryStatus nativeRefreshBoundaryStatus = NativeRefreshBoundaryReader.Parse(array, U64(b2, 0));
		if (U64(array, 0) != num)
		{
			nativeRefreshBoundaryStatus = nativeRefreshBoundaryStatus with
			{
				ReadUnstable = true,
				Records = Array.Empty<NativeRefreshBoundaryReceipt>()
			};
		}
		if (!nativeRefreshBoundaryStatus.ReadUnstable)
		{
			_lastRefreshBoundaryStatus = nativeRefreshBoundaryStatus;
		}
		return nativeRefreshBoundaryStatus;
	}

	internal static NativeNeutralMotionStatus ParseNeutralMotionState(byte[] raw)
	{
		if (raw.Length != 624)
		{
			throw new ArgumentException("neutral motion state size", "raw");
		}
		uint revision = U32(raw, 0);
		uint num = U32(raw, 4);
		List<NativeNeutralMotionSample> list = new List<NativeNeutralMotionSample>(4);
		for (uint num2 = ((num > 4) ? (num - 4) : 0u); num2 < num; num2++)
		{
			int num3 = (int)(16 + (num2 & 3) * 152);
			if (U64(raw, num3) != 0L)
			{
				uint num4 = U32(raw, num3 + 56);
				float num5 = BitConverter.UInt32BitsToSingle(num4);
				list.Add(new NativeNeutralMotionSample(num2, U64(raw, num3), U64(raw, num3 + 8), U64(raw, num3 + 16), U64(raw, num3 + 24), U64(raw, num3 + 32), U32(raw, num3 + 40), U32(raw, num3 + 44), U32(raw, num3 + 48), float.IsFinite(num5) ? new float?(num5) : ((float?)null), num4, Vector(raw, num3 + 60), Vector(raw, num3 + 76), Vector(raw, num3 + 92), Vector(raw, num3 + 108), U64(raw, num3 + 128), U32(raw, num3 + 136), U32(raw, num3 + 140), U32(raw, num3 + 144), U32(raw, num3 + 148)));
			}
		}
		return new NativeNeutralMotionStatus(revision, num, U64(raw, 8), list);
		static NativeNeutralMotionVector Vector(byte[] b, int at)
		{
			float?[] array = new float?[4];
			uint[] array2 = new uint[4];
			for (int i = 0; i < 4; i++)
			{
				array2[i] = U32(b, at + i * 4);
				float num6 = BitConverter.UInt32BitsToSingle(array2[i]);
				array[i] = (float.IsFinite(num6) ? new float?(num6) : ((float?)null));
			}
			return new NativeNeutralMotionVector(array, array2);
		}
	}

	private NativeEarlyContactReceiptStatus? ReadEarlyContactReceiptStatus()
	{
		if (!_binding.IncludeArrowSampler)
		{
			return null;
		}
		byte[] b = _memory.ReadExact(_state + 569184, 32);
		uint num = U32(b, 0);
		ulong dropped = U64(b, 24);
		if ((num & 1) != 0)
		{
			return Unstable();
		}
		if (num == _earlyContactReadRevision && (object)_lastEarlyContactReceiptStatus != null)
		{
			NativeEarlyContactReceiptStatus obj = _lastEarlyContactReceiptStatus with
			{
				Dropped = Math.Max(_lastEarlyContactReceiptStatus.Dropped, dropped)
			};
			NativeEarlyContactReceiptStatus result = obj;
			_lastEarlyContactReceiptStatus = obj;
			return result;
		}
		byte[] array = _memory.ReadExact(_state + 569184, 37232);
		uint num2 = U32(_memory.ReadExact(_state + 569184, 4), 0);
		if (num != num2 || U32(array, 0) != num || (num2 & 1) != 0)
		{
			return Unstable();
		}
		NativeEarlyContactReceiptStatus nativeEarlyContactReceiptStatus = ParseEarlyContactReceiptState(array);
		if (nativeEarlyContactReceiptStatus.UnstableEntries != 0)
		{
			return Unstable();
		}
		_earlyContactReadRevision = num;
		return _lastEarlyContactReceiptStatus = nativeEarlyContactReceiptStatus with
		{
			Dropped = Math.Max(nativeEarlyContactReceiptStatus.Dropped, dropped),
			ReaderUnstable = _earlyContactReaderUnstable
		};
		NativeEarlyContactReceiptStatus? Unstable()
		{
			_earlyContactReaderUnstable++;
			if ((object)_lastEarlyContactReceiptStatus != null)
			{
				return _lastEarlyContactReceiptStatus with
				{
					Dropped = Math.Max(_lastEarlyContactReceiptStatus.Dropped, dropped),
					ReaderUnstable = _earlyContactReaderUnstable
				};
			}
			return null;
		}
	}

	private NativeEarlyRollLeaseStatus? ReadEarlyRollLeaseStatus()
	{
		uint num = U32(_memory.ReadExact(_state + 606416, 4), 0);
		if ((num & 1) != 0)
		{
			return Unstable();
		}
		if (num == _earlyRollLeaseReadRevision && (object)_lastEarlyRollLeaseStatus != null)
		{
			return _lastEarlyRollLeaseStatus;
		}
		byte[] array = _memory.ReadExact(_state + 606416, 176);
		uint num2 = U32(_memory.ReadExact(_state + 606416, 4), 0);
		if (num != num2 || U32(array, 0) != num || (num2 & 1) != 0)
		{
			return Unstable();
		}
		_earlyRollLeaseReadRevision = num2;
		return _lastEarlyRollLeaseStatus = ParseEarlyRollLeaseState(array)with
		{
			ReaderUnstable = _earlyRollLeaseReaderUnstable
		};
		NativeEarlyRollLeaseStatus? Unstable()
		{
			_earlyRollLeaseReaderUnstable++;
			return _lastEarlyRollLeaseStatus = (((object)_lastEarlyRollLeaseStatus == null) ? null : _lastEarlyRollLeaseStatus with
			{
				ReaderUnstable = _earlyRollLeaseReaderUnstable
			});
		}
	}

	private NativeEarlyRollGateStatus? ReadEarlyRollGateStatus()
	{
		uint[] array = new uint[3]
		{
			U32(_memory.ReadExact(_state + 606592, 4), 0),
			U32(_memory.ReadExact(_state + 611744, 4), 0),
			U32(_memory.ReadExact(_state + 611968, 4), 0)
		};
		if (array.Any((uint revision) => (revision & 1) != 0))
		{
			return Unstable();
		}
		NativeEarlyRollGateStatus lastEarlyRollGateStatus = _lastEarlyRollGateStatus;
		if ((object)lastEarlyRollGateStatus != null && lastEarlyRollGateStatus.BudgetRevision == array[0] && lastEarlyRollGateStatus.CurrentAttempt.Revision == array[1] && lastEarlyRollGateStatus.Revision == array[2])
		{
			return lastEarlyRollGateStatus;
		}
		byte[] array2 = _memory.ReadExact(_state + 606592, 8992);
		uint[] array3 = new uint[3]
		{
			U32(_memory.ReadExact(_state + 606592, 4), 0),
			U32(_memory.ReadExact(_state + 611744, 4), 0),
			U32(_memory.ReadExact(_state + 611968, 4), 0)
		};
		if (!((ReadOnlySpan<uint>)array).SequenceEqual((ReadOnlySpan<uint>)array3) || U32(array2, 0) != array[0] || U32(array2, 5152) != array[1] || U32(array2, 5376) != array[2])
		{
			return Unstable();
		}
		NativeEarlyRollGateStatus nativeEarlyRollGateStatus = ParseEarlyRollGateState(array2);
		if (nativeEarlyRollGateStatus.UnstableEntries != 0)
		{
			return Unstable();
		}
		return _lastEarlyRollGateStatus = nativeEarlyRollGateStatus with
		{
			ReaderUnstable = _earlyRollGateReaderUnstable
		};
		NativeEarlyRollGateStatus? Unstable()
		{
			_earlyRollGateReaderUnstable++;
			return _lastEarlyRollGateStatus = (((object)_lastEarlyRollGateStatus == null) ? null : _lastEarlyRollGateStatus with
			{
				ReaderUnstable = _earlyRollGateReaderUnstable
			});
		}
	}

	internal static NativeEarlyRollGateStatus ParseEarlyRollGateState(byte[] raw)
	{
		if (raw.Length != 8992)
		{
			throw new ArgumentException("early Roll budget/attempt/gate state size", "raw");
		}
		List<NativeEarlyRollBudgetEntry> list = new List<NativeEarlyRollBudgetEntry>(64);
		for (int i = 0; i < 64; i++)
		{
			int num = 32 + i * 80;
			if (U64(raw, num) != 0L)
			{
				list.Add(new NativeEarlyRollBudgetEntry(i, U64(raw, num), U64(raw, num + 8), U64(raw, num + 16), U64(raw, num + 24), U64(raw, num + 32), U64(raw, num + 40), U64(raw, num + 48), U64(raw, num + 56), U32(raw, num + 64), U32(raw, num + 68) != 0, U32(raw, num + 72)));
			}
		}
		int a = 5152;
		uint num2 = U32(raw, a + 12);
		bool identity = (num2 & 1) != 0;
		bool queues = (num2 & 4) != 0;
		NativeEarlyRollCurrentAttempt currentAttempt = new NativeEarlyRollCurrentAttempt(U32(raw, a), U32(raw, a + 4) != 0, U32(raw, a + 8), num2, U64(raw, a + 16), U64(raw, a + 24), U64(raw, a + 32), U64(raw, a + 40), U64(raw, a + 48), Id(56), Id(64), Id(72), Id(80), Id(88), Id(96), Id(104), Id(112), Id(120), Id(128), Id(136), Id(144), Id(152), Id(160), Id(168), Queue(176), Queue(184), Queue(192), identity ? new uint?(U32(raw, a + 200)) : ((uint?)null), identity ? new uint?(U32(raw, a + 204)) : ((uint?)null), queues ? new uint?(U32(raw, a + 208)) : ((uint?)null), queues ? new uint?(U32(raw, a + 212)) : ((uint?)null), Number(raw, a + 216, (num2 & 2) != 0), Number(raw, a + 220, (num2 & 8) != 0));
		int num3 = a + 224;
		List<NativeEarlyRollGateReceipt> list2 = new List<NativeEarlyRollGateReceipt>(16);
		uint num4 = 0u;
		for (int j = 0; j < 16; j++)
		{
			int p = num3 + 32 + j * 224;
			ulong num5 = U64(raw, p);
			bool known;
			bool queueKnown;
			if (num5 != 0L)
			{
				if ((num5 & 1) != 0L)
				{
					num4++;
					continue;
				}
				uint num6 = U32(raw, p + 128);
				known = (num6 & 1) != 0;
				queueKnown = (num6 & 4) != 0;
				list2.Add(new NativeEarlyRollGateReceipt(j, num5, U64(raw, p + 8), U64(raw, p + 16), U64(raw, p + 24), U64(raw, p + 32), U64(raw, p + 40), Field(48), Field(56), Field(64), Field(72), Field(80), QueueField(88), QueueField(96), QueueField(104), Field(112), known ? new uint?(U32(raw, p + 120)) : ((uint?)null), U32(raw, p + 124), num6, U32(raw, p + 132), Number(raw, p + 136, (num6 & 2) != 0), Number(raw, p + 140, (num6 & 8) != 0), U64(raw, p + 144), U64(raw, p + 152), U64(raw, p + 160), U64(raw, p + 168), U64(raw, p + 176), U64(raw, p + 184), Field(192), Field(200), U32(raw, p + 208), queueKnown ? new uint?(U32(raw, p + 212)) : ((uint?)null), queueKnown ? new uint?(U32(raw, p + 216)) : ((uint?)null)));
			}
			ulong? Field(int at)
			{
				if (!known)
				{
					return null;
				}
				return U64(raw, p + at);
			}
			ulong? QueueField(int at)
			{
				if (!queueKnown)
				{
					return null;
				}
				return U64(raw, p + at);
			}
		}
		return new NativeEarlyRollGateStatus(U32(raw, 0), U32(raw, 4), U64(raw, 8), U64(raw, 16), U64(raw, 24), list, currentAttempt, U32(raw, num3), U32(raw, num3 + 4), U64(raw, num3 + 8), U64(raw, num3 + 16), U64(raw, num3 + 24), list2.OrderBy((NativeEarlyRollGateReceipt receipt) => receipt.Ordinal).ToArray(), 0uL, num4);
		ulong? Id(int at)
		{
			if (!identity)
			{
				return null;
			}
			return U64(raw, a + at);
		}
		static float? Number(byte[] bytes, int at, bool flag)
		{
			float num7 = BitConverter.ToSingle(bytes, at);
			if (!flag || !float.IsFinite(num7))
			{
				return null;
			}
			return num7;
		}
		ulong? Queue(int at)
		{
			if (!queues)
			{
				return null;
			}
			return U64(raw, a + at);
		}
	}

	private NativeEarlyRollLifetimeStatus? ReadEarlyRollLifetimeStatus()
	{
		return ReadTailStatus(629920, 4128, () => _lastEarlyRollLifetimeStatus, delegate(NativeEarlyRollLifetimeStatus value)
		{
			_lastEarlyRollLifetimeStatus = value;
		}, delegate
		{
			_earlyRollLifetimeReaderUnstable++;
		}, () => _earlyRollLifetimeReaderUnstable, ParseEarlyRollLifetimeState, (NativeEarlyRollLifetimeStatus value, ulong count) => value with
		{
			ReaderUnstable = count
		});
	}

	private NativeEarlyRollGateBudgetStatus? ReadEarlyRollGateBudgetStatus()
	{
		return ReadTailStatus(634048, 1056, () => _lastEarlyRollGateBudgetStatus, delegate(NativeEarlyRollGateBudgetStatus value)
		{
			_lastEarlyRollGateBudgetStatus = value;
		}, delegate
		{
			_earlyRollGateBudgetReaderUnstable++;
		}, () => _earlyRollGateBudgetReaderUnstable, ParseEarlyRollGateBudgetState, (NativeEarlyRollGateBudgetStatus value, ulong count) => value with
		{
			ReaderUnstable = count
		});
	}

	private NativeInputArbitrationStatus? ReadInputArbitrationStatus()
	{
		return ReadTailStatus(635104, 11808, () => _lastInputArbitrationStatus, delegate(NativeInputArbitrationStatus value)
		{
			_lastInputArbitrationStatus = value;
		}, delegate
		{
			_inputArbitrationReaderUnstable++;
		}, () => _inputArbitrationReaderUnstable, ParseInputArbitrationState, (NativeInputArbitrationStatus value, ulong count) => value with
		{
			ReaderUnstable = count
		});
	}

	private NativeArrowStage6ReceiptStatus? ReadArrowStage6ReceiptStatus()
	{
		if (_state == 0L || !_memory.IsAlive)
		{
			return null;
		}
		byte[] b = _memory.ReadExact(_state + 646912, 32);
		ulong num = U64(b, 0);
		ulong num2 = U64(b, 16);
		ulong num3 = U64(b, 24);
		NativeArrowStage6ReceiptStatus lastArrowStage6ReceiptStatus = _lastArrowStage6ReceiptStatus;
		if ((object)lastArrowStage6ReceiptStatus != null && num == _lastArrowStage6Revision && num2 == _lastArrowStage6Next && num3 == _lastArrowStage6Dropped)
		{
			return lastArrowStage6ReceiptStatus;
		}
		List<NativeArrowStage6Receipt> list = new List<NativeArrowStage6Receipt>(32);
		ulong num4 = 0uL;
		ulong num5 = 0uL;
		for (int i = 0; i < 32; i++)
		{
			ulong address = _state + (ulong)(646944 + i * 256);
			ulong num6 = U64(_memory.ReadExact(address, 8), 0);
			if (num6 == 0L)
			{
				continue;
			}
			if ((num6 & 1) != 0L)
			{
				num4++;
				continue;
			}
			byte[] raw = _memory.ReadExact(address, 256);
			ulong num7 = U64(_memory.ReadExact(address, 8), 0);
			if (num6 != num7 || (num7 & 1) != 0L)
			{
				num4++;
				continue;
			}
			if (!TryParseArrowStage6Receipt(raw, num6, num7, i, out NativeArrowStage6Receipt receipt))
			{
				num5++;
				continue;
			}
			if (receipt.InvalidFlaggedFloatCount != 0)
			{
				num5++;
			}
			list.Add(receipt);
		}
		byte[] b2 = _memory.ReadExact(_state + 646912, 32);
		ulong next = U64(b2, 16);
		foreach (NativeArrowStage6Receipt item in list)
		{
			if (item.RingSequence > next)
			{
				num5++;
			}
		}
		list.RemoveAll((NativeArrowStage6Receipt nativeArrowStage6Receipt) => nativeArrowStage6Receipt.RingSequence > next);
		NativeArrowStage6ReceiptStatus result = (_lastArrowStage6ReceiptStatus = new NativeArrowStage6ReceiptStatus(num, U64(b2, 0), U64(b2, 8), next, U64(b2, 24), list.OrderBy((NativeArrowStage6Receipt nativeArrowStage6Receipt) => nativeArrowStage6Receipt.RingSequence).ToArray(), num4, num5));
		_lastArrowStage6Revision = num;
		_lastArrowStage6Next = num2;
		_lastArrowStage6Dropped = num3;
		return result;
	}

	private void ResetLateArrowReceiptReader()
	{
		_lastLateArrowReceiptStatus = null;
		_lastLateArrowReceiptReadTicks = 0L;
	}

	private NativeLateArrowReceiptStatus? ReadLateArrowReceiptStatus()
	{
		if (_state == 0L || !_memory.IsAlive)
		{
			return null;
		}
		long timestamp = Stopwatch.GetTimestamp();
		NativeLateArrowReceiptStatus lastLateArrowReceiptStatus = _lastLateArrowReceiptStatus;
		if ((object)lastLateArrowReceiptStatus != null && !lastLateArrowReceiptStatus.HasUnknownReadState && timestamp - _lastLateArrowReceiptReadTicks < Stopwatch.Frequency / 10)
		{
			return lastLateArrowReceiptStatus;
		}
		_lastLateArrowReceiptReadTicks = timestamp;
		byte[] b = _memory.ReadExact(_state + 655136, 32);
		ulong num = U64(b, 0);
		ulong num2 = U64(b, 8);
		ulong num3 = U64(b, 16);
		ulong num4 = U64(b, 24);
		NativeLateArrowReceiptStatus lastLateArrowReceiptStatus2 = _lastLateArrowReceiptStatus;
		if ((object)lastLateArrowReceiptStatus2 != null && !lastLateArrowReceiptStatus2.HasUnknownReadState && num == lastLateArrowReceiptStatus2.RevisionAfter && num2 == lastLateArrowReceiptStatus2.Next && num3 == lastLateArrowReceiptStatus2.Writes && num4 == lastLateArrowReceiptStatus2.Dropped)
		{
			return lastLateArrowReceiptStatus2;
		}
		List<NativeLateArrowReceipt> list = new List<NativeLateArrowReceipt>(32);
		ulong num5 = 0uL;
		ulong num6 = 0uL;
		for (int i = 0; i < 32; i++)
		{
			ulong address = _state + (ulong)(655168 + i * 256);
			ulong num7 = U64(_memory.ReadExact(address, 8), 0);
			if (num7 == 0L)
			{
				continue;
			}
			if ((num7 & 1) != 0L)
			{
				num5++;
				continue;
			}
			byte[] raw = _memory.ReadExact(address, 256);
			ulong num8 = U64(_memory.ReadExact(address, 8), 0);
			if (num7 != num8 || (num8 & 1) != 0L)
			{
				num5++;
				continue;
			}
			if (!TryParseLateArrowReceipt(raw, num7, num8, i, out NativeLateArrowReceipt receipt))
			{
				num6++;
				continue;
			}
			if (receipt.TimingClaimedButUnknown || receipt.ImminentClaimedButUnknown)
			{
				num6++;
			}
			list.Add(receipt);
		}
		byte[] b2 = _memory.ReadExact(_state + 655136, 32);
		ulong num9 = U64(b2, 8);
		ulong assignedThrough = ((num9 == 0L) ? 0 : (num9 - 1));
		foreach (NativeLateArrowReceipt item in list)
		{
			if (item.RingSequence > assignedThrough)
			{
				num6++;
			}
		}
		list.RemoveAll((NativeLateArrowReceipt nativeLateArrowReceipt) => nativeLateArrowReceipt.RingSequence > assignedThrough);
		return _lastLateArrowReceiptStatus = new NativeLateArrowReceiptStatus(num, U64(b2, 0), U64(b2, 16), num9, U64(b2, 24), list.OrderBy((NativeLateArrowReceipt nativeLateArrowReceipt) => nativeLateArrowReceipt.RingSequence).ToArray(), num5, num6);
	}

	internal static bool TryParseLateArrowReceipt(byte[] raw, ulong stampBefore, ulong stampAfter, int slot, out NativeLateArrowReceipt receipt)
	{
		receipt = null;
		if (raw.Length != 256 || slot < 0 || slot >= 32 || stampBefore == 0L || stampBefore != stampAfter || (stampBefore & 1) != 0L)
		{
			return false;
		}
		ulong num = U64(raw, 8);
		if (U64(raw, 0) != stampBefore || num == 0L || num > long.MaxValue || stampBefore != num * 2 || ((num - 1) & 0x1F) != (ulong)slot)
		{
			return false;
		}
		uint validityFlags = U32(raw, 236);
		float candidateEtaRaw = BitConverter.ToSingle(raw, 152);
		float contactTimeRaw = BitConverter.ToSingle(raw, 156);
		receipt = new NativeLateArrowReceipt(num, U64(raw, 16), U64(raw, 24), U64(raw, 32), U64(raw, 40), U64(raw, 48), U64(raw, 56), U64(raw, 64), U64(raw, 72), U64(raw, 80), U64(raw, 88), U64(raw, 96), U64(raw, 104), U64(raw, 112), U64(raw, 120), U64(raw, 128), U64(raw, 136), U64(raw, 144), candidateEtaRaw, contactTimeRaw, U32(raw, 160), U32(raw, 164), U32(raw, 168), U32(raw, 172), U32(raw, 176), U32(raw, 180), U32(raw, 184), U32(raw, 188), U32(raw, 192), U32(raw, 196), U32(raw, 200), U32(raw, 204), U32(raw, 208), U32(raw, 212), U32(raw, 216), U32(raw, 220), U32(raw, 224), U32(raw, 228), U32(raw, 232), validityFlags, U32(raw, 240), U32(raw, 244), U32(raw, 248), U32(raw, 252));
		return true;
	}

	internal static bool TryParseArrowStage6Receipt(byte[] raw, ulong stampBefore, ulong stampAfter, int slot, out NativeArrowStage6Receipt receipt)
	{
		receipt = null;
		if (raw.Length != 256 || slot < 0 || slot >= 32 || stampBefore == 0L || stampBefore != stampAfter || (stampBefore & 1) != 0L)
		{
			return false;
		}
		ulong num = U64(raw, 8);
		if (num == 0L || num != stampBefore / 2 || ((num - 1) & 0x1F) != (ulong)slot)
		{
			return false;
		}
		uint num2 = U32(raw, 252);
		receipt = new NativeArrowStage6Receipt(num, U64(raw, 16), U64(raw, 24), U64(raw, 32), U64(raw, 40), U64(raw, 48), U64(raw, 56), U64(raw, 64), U64(raw, 72), U64(raw, 80), U64(raw, 88), U64(raw, 96), U64(raw, 104), U64(raw, 112), U64(raw, 120), U64(raw, 128), U64(raw, 136), U64(raw, 144), U64(raw, 152), U64(raw, 160), U64(raw, 168), U32(raw, 176), ValidFloat(raw, 180, (num2 & 0x2000) != 0), ValidFloat(raw, 184, (num2 & 0x4000) != 0), ValidFloat(raw, 188, (num2 & 0x4000) != 0), ValidFloat(raw, 192, (num2 & 0x2000000) != 0), U32(raw, 196), U32(raw, 200), U32(raw, 204), U32(raw, 208), BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(212)), U32(raw, 216), BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(220)), BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(224)), U32(raw, 228), U32(raw, 232), U32(raw, 236), U32(raw, 240), U32(raw, 244), U32(raw, 248), num2);
		return true;
		static float? ValidFloat(byte[] bytes, int offset, bool valid)
		{
			if (!valid)
			{
				return null;
			}
			float num3 = BitConverter.ToSingle(bytes, offset);
			if (!float.IsFinite(num3))
			{
				return null;
			}
			return num3;
		}
	}

	private T? ReadTailStatus<T>(int offset, int size, Func<T?> getLast, Action<T> setLast, Action countUnstable, Func<ulong> unstableCount, Func<byte[], T> parse, Func<T, ulong, T> withUnstable) where T : class
	{
		if (_state == 0L || !_memory.IsAlive)
		{
			return null;
		}
		T val = getLast();
		ulong num = U64(_memory.ReadExact(_state + (ulong)offset, 8), 0);
		if ((num & 1) != 0L)
		{
			return Unstable();
		}
		if (val != null && TailRevision(val) == num)
		{
			if (TailReaderUnstable(val) != unstableCount())
			{
				val = withUnstable(val, unstableCount());
				setLast(val);
			}
			return val;
		}
		byte[] array = _memory.ReadExact(_state + (ulong)offset, size);
		ulong num2 = U64(_memory.ReadExact(_state + (ulong)offset, 8), 0);
		if (num != num2 || U64(array, 0) != num || (num2 & 1) != 0L)
		{
			return Unstable();
		}
		T val2 = withUnstable(parse(array), unstableCount());
		setLast(val2);
		return val2;
		T? Unstable()
		{
			countUnstable();
			T val3 = getLast();
			if (val3 == null)
			{
				return null;
			}
			val3 = withUnstable(val3, unstableCount());
			setLast(val3);
			return val3;
		}
	}

	private static ulong TailRevision<T>(T status) where T : class
	{
		if (!(status is NativeEarlyRollLifetimeStatus { Revision: var revision }))
		{
			if (!(status is NativeEarlyRollGateBudgetStatus { Revision: var revision2 }))
			{
				if (!(status is NativeInputArbitrationStatus { Revision: var revision3 }))
				{
					throw new InvalidOperationException("Unsupported NativeState tail reader: " + typeof(T).Name);
				}
				return revision3;
			}
			return revision2;
		}
		return revision;
	}

	private static ulong TailReaderUnstable<T>(T status) where T : class
	{
		if (!(status is NativeEarlyRollLifetimeStatus { ReaderUnstable: var readerUnstable }))
		{
			if (!(status is NativeEarlyRollGateBudgetStatus { ReaderUnstable: var readerUnstable2 }))
			{
				if (!(status is NativeInputArbitrationStatus { ReaderUnstable: var readerUnstable3 }))
				{
					throw new InvalidOperationException("Unsupported NativeState tail reader: " + typeof(T).Name);
				}
				return readerUnstable3;
			}
			return readerUnstable2;
		}
		return readerUnstable;
	}

	internal static NativeEarlyRollLifetimeStatus ParseEarlyRollLifetimeState(byte[] raw)
	{
		if (raw.Length != 4128)
		{
			throw new ArgumentException("early Roll lifetime state size", "raw");
		}
		List<NativeEarlyRollLifetimeWitness> list = new List<NativeEarlyRollLifetimeWitness>(64);
		for (int i = 0; i < 64; i++)
		{
			int num = 32 + i * 64;
			ulong num2 = U64(raw, num);
			if (num2 != 0L)
			{
				uint num3 = U32(raw, num + 48);
				uint num4 = U32(raw, num + 52);
				bool flag = (num4 == 1 || num4 == 3) && (num3 & 7) == 7;
				list.Add(new NativeEarlyRollLifetimeWitness(i, num2, U64(raw, num + 8), flag ? new ulong?(U64(raw, num + 16)) : ((ulong?)null), flag ? new ulong?(U64(raw, num + 24)) : ((ulong?)null), flag ? new ulong?(U64(raw, num + 32)) : ((ulong?)null), flag ? new ulong?(U64(raw, num + 40)) : ((ulong?)null), num3, num4, U32(raw, num + 56)));
			}
		}
		return new NativeEarlyRollLifetimeStatus(U64(raw, 0), U64(raw, 8), U64(raw, 16), U64(raw, 24), list, 0uL);
	}

	internal static NativeEarlyRollGateBudgetStatus ParseEarlyRollGateBudgetState(byte[] raw)
	{
		if (raw.Length != 1056)
		{
			throw new ArgumentException("early Roll captured gate budget state size", "raw");
		}
		List<NativeEarlyRollGateBudgetSnapshot> list = new List<NativeEarlyRollGateBudgetSnapshot>(16);
		for (int i = 0; i < 16; i++)
		{
			int num = 32 + i * 64;
			ulong num2 = U64(raw, num);
			if (num2 != 0L)
			{
				uint continuity = U32(raw, num + 40);
				U32(raw, num + 60);
				list.Add(new NativeEarlyRollGateBudgetSnapshot(num2, U64(raw, num + 8), U64(raw, num + 16), U64(raw, num + 24), U64(raw, num + 32), continuity, U32(raw, num + 44) != 0, U32(raw, num + 48), U32(raw, num + 52), U32(raw, num + 56), U32(raw, num + 60)));
			}
		}
		return new NativeEarlyRollGateBudgetStatus(U64(raw, 0), U64(raw, 8), U64(raw, 16), U64(raw, 24), list.OrderBy((NativeEarlyRollGateBudgetSnapshot item) => item.Ordinal).ToArray(), 0uL);
	}

	internal static NativeInputArbitrationStatus ParseInputArbitrationState(byte[] raw)
	{
		if (raw.Length != 11808)
		{
			throw new ArgumentException("input arbitration state size", "raw");
		}
		List<NativeInputArbitrationReceipt> list = new List<NativeInputArbitrationReceipt>(32);
		for (int i = 0; i < 32; i++)
		{
			int num = 32 + i * 368;
			ulong num2 = U64(raw, num);
			if (num2 != 0L)
			{
				uint num3 = U32(raw, num + 356);
				uint num4 = U32(raw, num + 352);
				float? nextTime = (((num4 & 0x80) != 0) ? Number(raw, num + 320) : ((float?)null));
				float? incumbentTime = (((num4 & 0x100) != 0) ? Number(raw, num + 324) : ((float?)null));
				bool flag = num3 - 1 <= 1;
				float? processedStick = (flag ? Number(raw, num + 328) : ((float?)null));
				list.Add(new NativeInputArbitrationReceipt(num2, U64(raw, num + 8), U64(raw, num + 16), U64(raw, num + 24), U64(raw, num + 32), U64(raw, num + 40), U64(raw, num + 48), U64(raw, num + 56), Identity(raw, num + 64), Identity(raw, num + 128), Identity(raw, num + 192), Identity(raw, num + 256), nextTime, incumbentTime, processedStick, U32(raw, num + 332), U32(raw, num + 336), U32(raw, num + 340), U32(raw, num + 344), U32(raw, num + 348), num4, num3));
			}
		}
		return new NativeInputArbitrationStatus(U64(raw, 0), U64(raw, 8), U64(raw, 16), U64(raw, 24), list.OrderBy((NativeInputArbitrationReceipt item) => item.Ordinal).ToArray(), 0uL);
		static NativeArbitrationIdentity? Identity(byte[] data, int p)
		{
			if (((ReadOnlySpan<byte>)data.AsSpan(p, 64)).IndexOfAnyExcept((byte)0) < 0)
			{
				return null;
			}
			return new NativeArbitrationIdentity(U64(data, p), U64(data, p + 8), U64(data, p + 16), U64(data, p + 24), U64(data, p + 32), U64(data, p + 40), U64(data, p + 48), U32(data, p + 56), U32(data, p + 60));
		}
		static float? Number(byte[] data, int p)
		{
			float num5 = BitConverter.ToSingle(data, p);
			if (!float.IsFinite(num5))
			{
				return null;
			}
			return num5;
		}
	}

	internal static NativeEarlyRollLeaseStatus ParseEarlyRollLeaseState(byte[] raw)
	{
		if (raw.Length != 176)
		{
			throw new ArgumentException("early Roll lease state size", "raw");
		}
		return new NativeEarlyRollLeaseStatus(U32(raw, 0), U32(raw, 4), U32(raw, 8), U32(raw, 12), U64(raw, 16), U64(raw, 24), U64(raw, 32), U64(raw, 40), U64(raw, 48), U64(raw, 56), U64(raw, 64), U64(raw, 72), U64(raw, 80), U64(raw, 88), U64(raw, 96), U64(raw, 104), U64(raw, 112), U64(raw, 120), U64(raw, 128), U64(raw, 136), U32(raw, 144), U32(raw, 148), U32(raw, 152), Finite(raw, 160), Finite(raw, 164), Finite(raw, 168), Finite(raw, 172), 0uL);
		static float? Finite(byte[] bytes, int offset)
		{
			float num = BitConverter.ToSingle(bytes, offset);
			if (!float.IsFinite(num))
			{
				return null;
			}
			return num;
		}
	}

	internal static NativeEarlyContactReceiptStatus ParseEarlyContactReceiptState(byte[] raw)
	{
		if (raw.Length != 37232)
		{
			throw new ArgumentException("early contact receipt state size", "raw");
		}
		List<NativeEarlyContactReceipt> list = new List<NativeEarlyContactReceipt>(8);
		uint num = 0u;
		for (int i = 0; i < 8; i++)
		{
			int p = 48 + i * 4648;
			ulong num2 = U64(raw, p);
			if ((num2 & 1) != 0L)
			{
				num++;
				continue;
			}
			ulong num3 = U64(raw, p + 8);
			if (num3 != 0L)
			{
				uint num4 = U32(raw, p + 208);
				bool flag = (num4 & 1) != 0;
				bool flag2 = (num4 & 2) != 0;
				bool flag3 = (num4 & 4) != 0;
				bool known = (num4 & 8) != 0;
				bool flag4 = (num4 & 0x10) != 0;
				bool flag5 = (num4 & 0x20) != 0;
				bool flag6 = (num4 & 0x40) != 0;
				bool flag7 = (num4 & 0x800) != 0;
				bool flag8 = (num4 & 0x2000) != 0;
				bool flag9 = (num4 & 0x4000) != 0;
				bool flag10 = (num4 & 0x8000) != 0;
				bool flag11 = (num4 & 0x20000) != 0;
				bool flag12 = (num4 & 0x40000) != 0;
				uint num5 = U32(raw, p + 4640);
				uint snapshotDetailMask = U32(raw, p + 2992);
				int count = (int)(flag12 ? Math.Min(U32(raw, p + 2656), 8u) : 0);
				uint count2 = Math.Min(U32(raw, p + 3596), 128u);
				bool flag13 = U32(raw, p + 232) != 0;
				bool flag14 = U32(raw, p + 240) != 0;
				bool flag15 = U32(raw, p + 244) != 0;
				uint num6 = Math.Min(U32(raw, p + 2452), 256u);
				list.Add(new NativeEarlyContactReceipt
				{
					Slot = i,
					Stamp = num2,
					Generation = num3,
					FirstEpoch = U64(raw, p + 16),
					LastEpoch = U64(raw, p + 24),
					Status2Epoch = U64(raw, p + 32),
					CandidateEpoch = U64(raw, p + 40),
					AutoDefenseActionEpoch = ((U32(raw, p + 240) != 0) ? new ulong?(U64(raw, p + 48)) : ((ulong?)null)),
					HitEpoch = U64(raw, p + 56),
					Player = (flag2 ? new ulong?(U64(raw, p + 64)) : ((ulong?)null)),
					PlayerGameObject = (flag2 ? new ulong?(U64(raw, p + 72)) : ((ulong?)null)),
					Source = (flag ? new ulong?(U64(raw, p + 80)) : ((ulong?)null)),
					SourceGameObject = (flag ? new ulong?(U64(raw, p + 88)) : ((ulong?)null)),
					Collision = (flag ? new ulong?(U64(raw, p + 96)) : ((ulong?)null)),
					Target = (flag ? new ulong?(U64(raw, p + 104)) : ((ulong?)null)),
					Snapshot = (flag ? new ulong?(U64(raw, p + 112)) : ((ulong?)null)),
					MoveHash = (flag ? new ulong?(U64(raw, p + 120)) : ((ulong?)null)),
					PlayerState = (flag6 ? new ulong?(U64(raw, p + 128)) : ((ulong?)null)),
					PlayerMoveHash = (flag6 ? new ulong?(U64(raw, p + 136)) : ((ulong?)null)),
					Input = (flag5 ? new ulong?(U64(raw, p + 144)) : ((ulong?)null)),
					InputMask = (flag5 ? new ulong?(U64(raw, p + 152)) : ((ulong?)null)),
					InputHistory = (flag4 ? new ulong?(U64(raw, p + 160)) : ((ulong?)null)),
					HitFlags = U64(raw, p + 168),
					CandidateBranch = (flag13 ? new ulong?(U64(raw, p + 176)) : ((ulong?)null)),
					CandidateMoveHash = (flag13 ? new ulong?(U64(raw, p + 184)) : ((ulong?)null)),
					AutoDefenseActionMove = (flag14 ? new ulong?(U64(raw, p + 192)) : ((ulong?)null)),
					Sequence = U32(raw, p + 200),
					PlayerSequence = (flag6 ? new uint?(U32(raw, p + 204)) : ((uint?)null)),
					Quality = num4,
					ContactStatus = U32(raw, p + 212),
					Eligibility = U32(raw, p + 216),
					SourcePart = (flag3 ? new uint?(U32(raw, p + 220)) : ((uint?)null)),
					TargetPart = (flag3 ? new uint?(U32(raw, p + 224)) : ((uint?)null)),
					GuardQualification = (((num4 & 0x80) != 0) ? new uint?(U32(raw, p + 228)) : ((uint?)null)),
					CandidateObserved = flag13,
					CandidateResult = (flag13 ? new uint?(U32(raw, p + 236)) : ((uint?)null)),
					AutoDefenseActionObserved = flag14,
					HitObserved = flag15,
					HitEvadeResult = (flag15 ? new uint?(U32(raw, p + 248)) : ((uint?)null)),
					HitBlocked = (flag15 ? new uint?(U32(raw, p + 252)) : ((uint?)null)),
					CollisionFlags = U32(raw, p + 256),
					SourceOn = Number(raw, p + 260, known),
					SourceOff = Number(raw, p + 264, known),
					SecondsUntilOn = Number(raw, p + 268, known),
					ContactRemaining = Number(raw, p + 272, U64(raw, p + 32) != 0),
					Separation = Number(raw, p + 276, flag3),
					SourceWorld = Vector(raw, p + 280, flag3),
					TargetWorld = Vector(raw, p + 296, flag3),
					SourceVelocity = Vector(raw, p + 312, flag3),
					TargetVelocity = Vector(raw, p + 328, flag3),
					HitDamage = Number(raw, p + 344, flag15),
					PlayerTimerRaw = (flag7 ? (from num7 in Enumerable.Range(0, 4)
						select U64(raw, p + 352 + num7 * 8)).ToArray() : null),
					HistoryWords = (flag4 ? (from num7 in Enumerable.Range(0, (int)num6)
						select U64(raw, p + 384 + num7 * 8)).ToArray() : null),
					InputValues = ((flag5 && U64(raw, p + 2432) != 0L) ? new ulong?(U64(raw, p + 2432)) : ((ulong?)null)),
					HistoryCapacity = (flag4 ? new uint?(U32(raw, p + 2440)) : ((uint?)null)),
					HistoryBegin = (flag4 ? new uint?(U32(raw, p + 2444)) : ((uint?)null)),
					HistoryEnd = (flag4 ? new uint?(U32(raw, p + 2448)) : ((uint?)null)),
					HistoryCount = (flag4 ? new uint?(num6) : ((uint?)null)),
					PlayerStateFlags = (flag6 ? new uint?(U32(raw, p + 2456)) : ((uint?)null)),
					EvadeValue = Number(raw, p + 2464, flag5 && U64(raw, p + 2432) != 0),
					GuardValue = Number(raw, p + 2468, flag5 && U64(raw, p + 2432) != 0),
					TagsObject = (flag8 ? new ulong?(U64(raw, p + 2472)) : ((ulong?)null)),
					TagsLeft = (flag8 ? new uint?(U32(raw, p + 2480)) : ((uint?)null)),
					TagsRight = (flag8 ? new uint?(U32(raw, p + 2484)) : ((uint?)null)),
					TagsXor = (flag8 ? new uint?(U32(raw, p + 2488)) : ((uint?)null)),
					ProgressReference = (flag9 ? new ulong?(U64(raw, p + 2496)) : ((ulong?)null)),
					ProgressRoot = (flag9 ? new ulong?(U64(raw, p + 2504)) : ((ulong?)null)),
					ProgressClip = (flag9 ? new ulong?(U64(raw, p + 2512)) : ((ulong?)null)),
					ProgressElapsed = Number(raw, p + 2520, flag9),
					ProgressDuration = Number(raw, p + 2524, flag9),
					ProgressNormalized = Number(raw, p + 2528, flag9),
					ProgressReverse = (flag9 ? new uint?(U32(raw, p + 2532)) : ((uint?)null)),
					ProgressRoute = (flag9 ? new uint?(U32(raw, p + 2536)) : ((uint?)null)),
					ActorInterface = (flag10 ? new ulong?(U64(raw, p + 2544)) : ((ulong?)null)),
					ActorObject = (flag10 ? new ulong?(U64(raw, p + 2552)) : ((ulong?)null)),
					ActorStickRaw = Number(raw, p + 2560, flag10),
					ActorStickDamped = Number(raw, p + 2564, flag10),
					ActorLock = (flag10 ? new uint?(U32(raw, p + 2568)) : ((uint?)null)),
					PlayerGameObjectKind = (flag10 ? new uint?(U32(raw, p + 2572)) : ((uint?)null)),
					ActorObjectFlag = (flag10 ? new uint?(U32(raw, p + 2576)) : ((uint?)null)),
					ActorSliceHex = (flag10 ? Convert.ToHexString(raw.AsSpan(p + 2580, 50)) : null),
					ActorObjectSliceHex = (flag10 ? Convert.ToHexString(raw.AsSpan(p + 2630, 16)) : null),
					ControlFlags = (flag11 ? new uint?(U32(raw, p + 2648)) : ((uint?)null)),
					BusyFlags = (flag11 ? new uint?(U32(raw, p + 2652)) : ((uint?)null)),
					SnapshotCount = (flag12 ? new uint?(U32(raw, p + 2656)) : ((uint?)null)),
					SnapshotFlagsKnown = (flag12 ? new uint?(U32(raw, p + 2660)) : ((uint?)null)),
					PlayerPending = (flag11 ? new ulong?(U64(raw, p + 2664)) : ((ulong?)null)),
					PlayerSubmitted = (flag11 ? new ulong?(U64(raw, p + 2672)) : ((ulong?)null)),
					GlobalPending = (flag11 ? new ulong?(U64(raw, p + 2680)) : ((ulong?)null)),
					QueuedTime = Number(raw, p + 2688, flag11),
					SnapshotPointers = (flag12 ? (from num7 in Enumerable.Range(0, (int)Math.Min(U32(raw, p + 2656), 8u))
						select U64(raw, p + 2696 + num7 * 8)).ToArray() : null),
					SnapshotFlags = (flag12 ? Enumerable.Range(0, (int)Math.Min(U32(raw, p + 2656), 8u)).Select((Func<int, uint>)((int num7) => raw[p + 2760 + num7])).ToArray() : null),
					BQuality = num5,
					SnapshotDetailMask = snapshotDetailMask,
					SnapshotDefinitions = (flag12 ? (from num7 in Enumerable.Range(0, count)
						select ((snapshotDetailMask & (uint)(1 << num7)) == 0) ? ((ulong?)null) : new ulong?(U64(raw, p + 2768 + num7 * 8))).ToArray() : null),
					SnapshotHashes = (flag12 ? (from num7 in Enumerable.Range(0, count)
						select ((snapshotDetailMask & (uint)(1 << num7)) == 0) ? ((ulong?)null) : new ulong?(U64(raw, p + 2832 + num7 * 8))).ToArray() : null),
					SnapshotClocksHex = (flag12 ? (from num7 in Enumerable.Range(0, count)
						select ((snapshotDetailMask & (uint)(1 << num7)) == 0) ? null : Convert.ToHexString(raw.AsSpan(p + 2896 + num7 * 12, 12))).ToArray() : null),
					InputRawHex = (((num5 & 2) != 0) ? Convert.ToHexString(raw.AsSpan(p + 3000, 512)) : null),
					ValuesRawHex = (((num5 & 4) != 0) ? Convert.ToHexString(raw.AsSpan(p + 3512, 64)) : null),
					ConfigPointer = (((num5 & 8) != 0) ? new ulong?(U64(raw, p + 3576)) : ((ulong?)null)),
					ConfigArray = (((num5 & 8) != 0) ? new ulong?(U64(raw, p + 3584)) : ((ulong?)null)),
					ConfigCount = (((num5 & 8) != 0) ? new uint?(U32(raw, p + 3592)) : ((uint?)null)),
					ConfigStored = (((num5 & 8) != 0) ? new uint?(U32(raw, p + 3596)) : ((uint?)null)),
					ConfigBranches = (((num5 & 0x18) == 24) ? (from num7 in Enumerable.Range(0, (int)count2)
						select U64(raw, p + 3600 + num7 * 8)).ToArray() : null),
					HoldSettingsPointer = (((num5 & 0x100) != 0) ? new ulong?(U64(raw, p + 4624)) : ((ulong?)null)),
					GlobalHold = Number(raw, p + 4632, (num5 & 0x100) != 0),
					NeutralRoll = (((num5 & 0x80) != 0) ? new uint?(raw[p + 4636]) : ((uint?)null))
				});
			}
		}
		return new NativeEarlyContactReceiptStatus(U32(raw, 0), U32(raw, 4), U64(raw, 8), U64(raw, 16), U64(raw, 24), U64(raw, 32), U64(raw, 40), list, 0uL, num);
		static NativeEarlyReceiptNumber Number(byte[] bytes, int offset, bool flag16)
		{
			uint num7 = U32(bytes, offset);
			float num8 = BitConverter.UInt32BitsToSingle(num7);
			return new NativeEarlyReceiptNumber(num7, (flag16 && float.IsFinite(num8)) ? new float?(num8) : ((float?)null));
		}
		static NativeNeutralMotionVector Vector(byte[] bytes, int offset, bool flag16)
		{
			uint[] array = new uint[4];
			float?[] array2 = new float?[4];
			for (int j = 0; j < 4; j++)
			{
				array[j] = U32(bytes, offset + j * 4);
				float num7 = BitConverter.UInt32BitsToSingle(array[j]);
				array2[j] = ((flag16 && float.IsFinite(num7)) ? new float?(num7) : ((float?)null));
			}
			return new NativeNeutralMotionVector(array2, array);
		}
	}

	private static NativeTimedWaveStatus ReadTimedWave(byte[] data)
	{
		List<NativeTimedWaveSourceStatus> list = new List<NativeTimedWaveSourceStatus>();
		for (int i = 0; i < 64; i++)
		{
			int num = 168 + 88 * i;
			if (U64(data, num) != 0L)
			{
				list.Add(new NativeTimedWaveSourceStatus(i, U64(data, num), U64(data, num + 8), U64(data, num + 16), U64(data, num + 24), U64(data, num + 32), U64(data, num + 40), U64(data, num + 48), U64(data, num + 56), Number(data, num + 64), Number(data, num + 68), Number(data, num + 72), Number(data, num + 76), U32(data, num + 80) != 0, U32(data, num + 84)));
			}
		}
		return new NativeTimedWaveStatus(Enumerable.Range(0, 12).All((int num2) => U64(data, 8 * num2) != 0), U64(data, 96), U64(data, 104), U64(data, 112), U64(data, 120), U64(data, 128), U64(data, 136), U64(data, 144), U64(data, 152), U64(data, 160), list);
		static float? Number(byte[] b, int at)
		{
			float num2 = BitConverter.ToSingle(b, at);
			if (!float.IsFinite(num2))
			{
				return null;
			}
			return num2;
		}
	}

	private static NativeBeamContextStatus ReadBeamContext(byte[] data)
	{
		List<NativeBeamContextSourceStatus> list = new List<NativeBeamContextSourceStatus>();
		for (int i = 0; i < 64; i++)
		{
			int num = 16 + 32 * i;
			ulong num2 = U64(data, num + 8);
			if (num2 != 0L)
			{
				float?[] array = new float?[4];
				for (int j = 0; j < 4; j++)
				{
					float num3 = BitConverter.ToSingle(data, num + 16 + 4 * j);
					array[j] = (float.IsFinite(num3) ? new float?(num3) : ((float?)null));
				}
				list.Add(new NativeBeamContextSourceStatus(i, U64(data, num), num2, array));
			}
		}
		return new NativeBeamContextStatus(U64(data, 0) != 0L && U64(data, 8) != 0, list);
	}

	private static NativeWaveAttributionStatus ReadWaveAttribution(byte[] data)
	{
		List<NativeWaveAttributionSourceStatus> list = new List<NativeWaveAttributionSourceStatus>();
		for (int i = 0; i < 64; i++)
		{
			int num = 32 + i * 48;
			if (U64(data, num) != 0L)
			{
				list.Add(new NativeWaveAttributionSourceStatus(i, U64(data, num), U64(data, num + 8), U64(data, num + 16), U64(data, num + 24), U64(data, num + 32), U64(data, num + 40)));
			}
		}
		return new NativeWaveAttributionStatus(U64(data, 0), U64(data, 8), U64(data, 16), U64(data, 24), list);
	}

	private static IReadOnlyList<NativeUnframedSourceStatus>? ReadUnframedSources(byte[] data)
	{
		List<NativeUnframedSourceStatus> list = null;
		for (int i = 0; i < 64; i++)
		{
			int num = 88 + 48 * i;
			uint num2 = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(num + 44));
			if (num2 != 0)
			{
				(list ?? (list = new List<NativeUnframedSourceStatus>())).Add(new NativeUnframedSourceStatus(i, num2, BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(num + 40)), U64(data, num), U64(data, num + 8), U64(data, num + 16), U64(data, num + 24), U64(data, num + 32)));
			}
		}
		return list;
	}

	private void Detach(bool allowPartial)
	{
		lock (_featureWriteSync)
		{
			DetachCore(allowPartial);
		}
	}

	private void DetachCore(bool allowPartial)
	{
		if (!_memory.IsAlive)
		{
			foreach (NativeCodePatch patch in _patches)
			{
				patch.Restore(allowPartial);
			}
			_patches.Clear();
			_module?.Unload();
			_module = null;
			_state = 0uL;
			ResetLateArrowReceiptReader();
			_arrowSamplerReadSequence = 0uL;
			_arrowSamplerMalformed = 0uL;
			_arrowSamplerOverwritten = 0uL;
			_shieldLeafReadSequence = 0uL;
			_shieldLeafReaderOverwritten = 0uL;
			_shieldLeafMalformed = 0uL;
			IsInstalled = false;
			RetainedMemory = false;
			_featureMask = 0u;
			_contextOwned = false;
			_decisionCleanupPending = false;
			_waveAppendFallbackOwned = false;
			_waveAppendFallback = 0uL;
			_shieldLeafFallbackOwned = false;
			_shieldLeafFallbackAddress = 0uL;
			_shieldLeafFallbackActiveAddress = 0uL;
			_shieldLeafFallbackValue = 0uL;
			_escapeControllerFallbackOwned = false;
			_escapeControllerFallbackAddress = 0uL;
			_escapeControllerActiveAddress = 0uL;
			_escapeControllerFallbackValue = 0uL;
			_motionResolveFallbackOwned = false;
			_motionResolveFallbackAddress = 0uL;
			_motionResolveActiveAddress = 0uL;
			_motionResolveFallbackValue = 0uL;
			_hitSelectorSiteValid = false;
			_hitSelectorHookReady = false;
			_hitSelectorFallbackOwned = false;
			_hitSelectorFallbackAddress = 0uL;
			_hitSelectorFallbackActiveAddress = 0uL;
			_hitSelectorFallbackValue = 0uL;
			_evadeIntentFallbackOwned = false;
			_evadeIntentSmootherOwned = false;
			_evadeIntentFallbackAddress = 0uL;
			_evadeIntentActiveAddress = 0uL;
			_evadeIntentSmootherAddress = 0uL;
			_evadeIntentFallbackValue = 0uL;
			_evadeIntentSmootherValue = 0uL;
			return;
		}
		if (_state != 0L)
		{
			_memory.WriteExact(_state + 4, new byte[4]);
			_featureMask = 0u;
		}
		IsInstalled = false;
		try
		{
			foreach (NativeCodePatch item in _patches.AsEnumerable().Reverse())
			{
				item.Restore(allowPartial, releaseAllocation: false);
			}
		}
		catch
		{
			RetainedMemory = true;
			throw;
		}
		if (_state != 0L)
		{
			bool flag = false;
			for (int i = 0; i < 10; i++)
			{
				bool flag2 = !_binding.IncludeArrowSampler || U32(_memory.ReadExact(_state + 440400 + 56, 4), 0) == 0;
				bool flag3 = !_binding.IncludeShieldLeafObserver || U64(_memory.ReadExact(_shieldLeafFallbackActiveAddress, 8), 0) == 0;
				bool flag4 = _escapeControllerActiveAddress == 0L || U64(_memory.ReadExact(_escapeControllerActiveAddress, 8), 0) == 0;
				bool flag5 = _motionResolveActiveAddress == 0L || U64(_memory.ReadExact(_motionResolveActiveAddress, 8), 0) == 0;
				bool flag6 = _hitSelectorFallbackActiveAddress == 0L || U64(_memory.ReadExact(_hitSelectorFallbackActiveAddress, 8), 0) == 0;
				bool flag7 = _evadeIntentActiveAddress == 0L || U64(_memory.ReadExact(_evadeIntentActiveAddress, 8), 0) == 0;
				if (TryReleaseInput() && flag2 && flag3 && flag4 && flag5 && flag6 && flag7)
				{
					flag = true;
					break;
				}
				Thread.Sleep(5);
			}
			if (!flag)
			{
				RetainedMemory = true;
				throw new IOException("原生调用仍在执行，保留组件；稍后再次停止连接可完成恢复");
			}
		}
		(ulong, ulong)[] array = CodeRanges().ToArray();
		using (IDisposable disposable = ((array.Length == 0) ? null : _memory.TryQuiesce(array, full: true)))
		{
			if (array.Length != 0 && disposable == null)
			{
				RetainedMemory = true;
				throw new IOException("原生返回路径尚未排空，保留组件；稍后再次停止连接可完成恢复");
			}
			if (_state != 0L && U32(_memory.ReadExact(_state + 12, 4), 0) != 0)
			{
				RetainedMemory = true;
				throw new IOException("原生回调仍在执行，保留组件所有权");
			}
			if (_state != 0L && _binding.IncludeArrowSampler && U32(_memory.ReadExact(_state + 440400 + 56, 4), 0) != 0)
			{
				RetainedMemory = true;
				throw new IOException("Arrow 采样回调仍在执行，保留组件所有权");
			}
			if (_shieldLeafFallbackActiveAddress != 0L && U64(_memory.ReadExact(_shieldLeafFallbackActiveAddress, 8), 0) != 0L)
			{
				RetainedMemory = true;
				throw new IOException("Shield-leaf回调仍在执行，保留原函数回退与组件所有权");
			}
			if (_escapeControllerActiveAddress != 0L && U64(_memory.ReadExact(_escapeControllerActiveAddress, 8), 0) != 0L)
			{
				RetainedMemory = true;
				throw new IOException("移动 profile 回调仍在执行，保留原函数回退与组件所有权");
			}
			if (_motionResolveActiveAddress != 0L && U64(_memory.ReadExact(_motionResolveActiveAddress, 8), 0) != 0L)
			{
				RetainedMemory = true;
				throw new IOException("Motion-resolve回调仍在执行，保留原函数回退与组件所有权");
			}
			if (_hitSelectorFallbackActiveAddress != 0L && U64(_memory.ReadExact(_hitSelectorFallbackActiveAddress, 8), 0) != 0L)
			{
				RetainedMemory = true;
				throw new IOException("D53800 selector回调仍在执行，保留D53500回退与组件所有权");
			}
			if (_evadeIntentActiveAddress != 0L && U64(_memory.ReadExact(_evadeIntentActiveAddress, 8), 0) != 0L)
			{
				RetainedMemory = true;
				throw new IOException("Evade-intent回调仍在执行，保留原函数和平滑器所有权");
			}
			foreach (NativeCodePatch item2 in _patches.AsEnumerable().Reverse())
			{
				item2.Restore(allowPartial);
			}
			if (_patches.Any((NativeCodePatch p) => p.RetainedMemory))
			{
				RetainedMemory = true;
				throw new IOException("原生调用桩仍被引用，保留连接以便再次恢复");
			}
			_patches.Clear();
			if (_state != 0L)
			{
				if (_contextOwned)
				{
					RemoteNativeModule module = _module;
					if (module != null && module.Address != 0L)
					{
						if (U64(_memory.ReadExact(_module.Export("NativeContext"), 8), 0) != _state)
						{
							RetainedMemory = true;
							throw new IOException("原生诊断上下文所有权已改变，保留当前连接状态");
						}
						_memory.WriteExact(_module.Export("NativeContext"), new byte[8]);
						_contextOwned = false;
					}
				}
				if (_waveAppendFallbackOwned)
				{
					RemoteNativeModule module = _module;
					if (module != null && module.Address != 0L)
					{
						ulong address = _module.Export("NativeWaveAppendFallback");
						if (U64(_memory.ReadExact(address, 8), 0) != _waveAppendFallback)
						{
							RetainedMemory = true;
							throw new IOException("9B8660 original fallback 所有权已改变，保留当前连接状态");
						}
						_memory.WriteExact(address, new byte[8]);
						_waveAppendFallbackOwned = false;
						_waveAppendFallback = 0uL;
					}
				}
				if (_hitSelectorFallbackOwned)
				{
					if (_hitSelectorFallbackAddress == 0L || _hitSelectorFallbackActiveAddress == 0L || U64(_memory.ReadExact(_hitSelectorFallbackAddress, 8), 0) != _hitSelectorFallbackValue || U64(_memory.ReadExact(_hitSelectorFallbackActiveAddress, 8), 0) != 0L)
					{
						RetainedMemory = true;
						throw new IOException("D53800 selector D53500回退槽所有权或在途计数已改变");
					}
					_memory.WriteExact(_hitSelectorFallbackAddress, new byte[8]);
					if (U64(_memory.ReadExact(_hitSelectorFallbackAddress, 8), 0) != 0L || U64(_memory.ReadExact(_hitSelectorFallbackActiveAddress, 8), 0) != 0L)
					{
						RetainedMemory = true;
						throw new IOException("D53800 selector回退槽清理后仍有在途引用");
					}
					_hitSelectorFallbackOwned = false;
				}
				if (_shieldLeafFallbackOwned)
				{
					if (!_binding.IncludeShieldLeafObserver || _shieldLeafFallbackAddress == 0L || U64(_memory.ReadExact(_shieldLeafFallbackAddress, 8), 0) != _shieldLeafFallbackValue || U64(_memory.ReadExact(_shieldLeafFallbackActiveAddress, 8), 0) != 0L)
					{
						RetainedMemory = true;
						throw new IOException("Shield-leaf原函数回退槽所有权或在途计数已改变，保留组件所有权");
					}
					_memory.WriteExact(_shieldLeafFallbackAddress, new byte[8]);
					if (U64(_memory.ReadExact(_shieldLeafFallbackAddress, 8), 0) != 0L || U64(_memory.ReadExact(_shieldLeafFallbackActiveAddress, 8), 0) != 0L)
					{
						RetainedMemory = true;
						throw new IOException("Shield-leaf回退槽清理后仍有在途引用，保留组件所有权");
					}
					_shieldLeafFallbackOwned = false;
				}
				if (_escapeControllerFallbackOwned)
				{
					if (_escapeControllerFallbackAddress == 0L || U64(_memory.ReadExact(_escapeControllerFallbackAddress, 8), 0) != _escapeControllerFallbackValue || U64(_memory.ReadExact(_escapeControllerActiveAddress, 8), 0) != 0L)
					{
						RetainedMemory = true;
						throw new IOException("移动 profile 原函数回退所有权或在途计数已改变");
					}
					_memory.WriteExact(_escapeControllerFallbackAddress, new byte[8]);
					if (U64(_memory.ReadExact(_escapeControllerFallbackAddress, 8), 0) != 0L || U64(_memory.ReadExact(_escapeControllerActiveAddress, 8), 0) != 0L)
					{
						RetainedMemory = true;
						throw new IOException("移动 profile 原函数回退仍有在途引用");
					}
					_escapeControllerFallbackOwned = false;
				}
				if (_motionResolveFallbackOwned)
				{
					if (_motionResolveFallbackAddress == 0L || U64(_memory.ReadExact(_motionResolveFallbackAddress, 8), 0) != _motionResolveFallbackValue || U64(_memory.ReadExact(_motionResolveActiveAddress, 8), 0) != 0L)
					{
						RetainedMemory = true;
						throw new IOException("Motion-resolve原函数回退所有权或在途计数已改变");
					}
					_memory.WriteExact(_motionResolveFallbackAddress, new byte[8]);
					if (U64(_memory.ReadExact(_motionResolveFallbackAddress, 8), 0) != 0L || U64(_memory.ReadExact(_motionResolveActiveAddress, 8), 0) != 0L)
					{
						RetainedMemory = true;
						throw new IOException("Motion-resolve回退槽清理后仍有在途引用");
					}
					_motionResolveFallbackOwned = false;
				}
				if (_evadeIntentFallbackOwned || _evadeIntentSmootherOwned)
				{
					if ((_evadeIntentFallbackOwned && (_evadeIntentFallbackAddress == 0L || U64(_memory.ReadExact(_evadeIntentFallbackAddress, 8), 0) != _evadeIntentFallbackValue)) || (_evadeIntentSmootherOwned && (_evadeIntentSmootherAddress == 0L || U64(_memory.ReadExact(_evadeIntentSmootherAddress, 8), 0) != _evadeIntentSmootherValue)) || _evadeIntentActiveAddress == 0L || U64(_memory.ReadExact(_evadeIntentActiveAddress, 8), 0) != 0L)
					{
						RetainedMemory = true;
						throw new IOException("Evade-intent原函数／平滑器所有权或在途计数已改变");
					}
					if (_evadeIntentSmootherOwned)
					{
						_memory.WriteExact(_evadeIntentSmootherAddress, new byte[8]);
						if (U64(_memory.ReadExact(_evadeIntentSmootherAddress, 8), 0) != 0L)
						{
							RetainedMemory = true;
							throw new IOException("Evade-intent平滑器槽清理后仍非空");
						}
						_evadeIntentSmootherOwned = false;
					}
					if (_evadeIntentFallbackOwned)
					{
						_memory.WriteExact(_evadeIntentFallbackAddress, new byte[8]);
						if (U64(_memory.ReadExact(_evadeIntentFallbackAddress, 8), 0) != 0L)
						{
							RetainedMemory = true;
							throw new IOException("Evade-intent原函数槽清理后仍非空");
						}
						_evadeIntentFallbackOwned = false;
					}
					if (U64(_memory.ReadExact(_evadeIntentActiveAddress, 8), 0) != 0L)
					{
						RetainedMemory = true;
						throw new IOException("Evade-intent槽清理后仍有在途引用");
					}
				}
				_memory.Free(_state);
				_state = 0uL;
				ResetLateArrowReceiptReader();
				_arrowSamplerReadSequence = 0uL;
				_arrowSamplerMalformed = 0uL;
				_arrowSamplerOverwritten = 0uL;
				_shieldLeafReadSequence = 0uL;
				_shieldLeafReaderOverwritten = 0uL;
				_shieldLeafMalformed = 0uL;
			}
		}
		_module?.Unload();
		_module = null;
		_shieldLeafFallbackAddress = 0uL;
		_shieldLeafFallbackActiveAddress = 0uL;
		_shieldLeafFallbackValue = 0uL;
		_escapeControllerFallbackAddress = 0uL;
		_escapeControllerActiveAddress = 0uL;
		_escapeControllerFallbackValue = 0uL;
		_motionResolveFallbackAddress = 0uL;
		_motionResolveActiveAddress = 0uL;
		_motionResolveFallbackValue = 0uL;
		_hitSelectorSiteValid = false;
		_hitSelectorHookReady = false;
		_hitSelectorFallbackOwned = false;
		_hitSelectorFallbackAddress = 0uL;
		_hitSelectorFallbackActiveAddress = 0uL;
		_hitSelectorFallbackValue = 0uL;
		_evadeIntentFallbackAddress = 0uL;
		_evadeIntentActiveAddress = 0uL;
		_evadeIntentSmootherAddress = 0uL;
		_evadeIntentFallbackValue = 0uL;
		_evadeIntentSmootherValue = 0uL;
		RetainedMemory = false;
		_lastStatus = NativeDefenseStatus.Empty;
		ResetLateArrowReceiptReader();
	}

	private bool TryReleaseInput()
	{
		if (_state == 0L)
		{
			return true;
		}
		if (!_memory.IsAlive)
		{
			return true;
		}
		if (IsInstalled && U32(_memory.ReadExact(_state + 264, 4), 0) == 0 && U32(_memory.ReadExact(_state + 276976 + 212, 4), 0) == 0 && U32(_memory.ReadExact(_state + 55136, 4), 0) == 0 && U32(_memory.ReadExact(_state + 8776 + 248, 4), 0) == 0 && ((_featureMask & 2) != 0 || U32(_memory.ReadExact(_state + 17688 + 76, 4), 0) == 0))
		{
			return true;
		}
		using IDisposable disposable = _memory.TryQuiesce(CodeRanges().ToArray());
		if (disposable == null || U32(_memory.ReadExact(_state + 12, 4), 0) != 0)
		{
			return false;
		}
		byte[] array = _memory.ReadExact(_state, 765776);
		bool flag = (_featureMask & 2) == 0 && U32(array, 17764) != 0;
		if (U32(array, 264) == 0 && U32(array, 55136) == 0 && U32(array, 277188) == 0 && U32(array, 9024) == 0 && !flag)
		{
			return true;
		}
		uint num = U32(array, 276);
		_memory.WriteExact(_state + 276, BitConverter.GetBytes(num + 1));
		try
		{
			if (flag)
			{
				_memory.WriteExact(_state + 17688 + 76, new byte[4]);
				_memory.WriteExact(_state + 17688 + 224, BitConverter.GetBytes(U64(array, 17912) + 1));
			}
			ulong num2 = U64(array, 232);
			if (U32(array, 264) != 0 && num2 != 0L && num2 == U64(array, 128) && TryCurrentPlayer(out var creature) && creature == U64(array, 120))
			{
				Span<byte> span = stackalloc byte[8];
				Span<byte> span2 = stackalloc byte[8];
				Span<byte> span3 = stackalloc byte[4];
				if (_memory.TryRead(num2 + 40, span) && BinaryPrimitives.ReadUInt64LittleEndian(span) == U64(array, 248) && _memory.TryRead(num2 + 32, span2))
				{
					ulong num3 = BinaryPrimitives.ReadUInt64LittleEndian(span2);
					ulong num4 = U64(array, 8952);
					if ((num4 != 2 && num4 != 5) || 1 == 0)
					{
						throw new IOException("原生按键所有权记录损坏，保留组件");
					}
					if (num3 != 0L && _memory.TryRead(num3 + 4 * num4, span3) && ((ReadOnlySpan<byte>)span3).SequenceEqual((ReadOnlySpan<byte>)array.AsSpan(260, 4)))
					{
						_memory.WriteExact(num2 + 40, array.AsSpan(240, 8));
						_memory.WriteExact(num3 + 4 * num4, array.AsSpan(256, 4));
					}
				}
			}
			ReleaseBlueInput(array);
			ReleaseAttackInput(array);
			ReleaseDirection(array);
			_memory.WriteExact(_state + 264, new byte[4]);
		}
		finally
		{
			_memory.WriteExact(_state + 276, BitConverter.GetBytes(num + 2));
		}
		return true;
	}

	private static NativeHoldInputStatus? ReadHoldInput(byte[] b)
	{
		if (U64(b, 55144) == 0L)
		{
			return null;
		}
		return new NativeHoldInputStatus(U64(b, 55144), U64(b, 55152), U64(b, 55160), U64(b, 55168), Number(b, 55176), Number(b, 55180), Number(b, 55184), BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(55188, 2)), b[55190], U32(b, 55192));
		static float? Number(byte[] data, int offset)
		{
			float num = BitConverter.ToSingle(data, offset);
			if (!float.IsFinite(num))
			{
				return null;
			}
			return num;
		}
	}

	private static NativeThreatPreparationStatus? ReadPreparation(byte[] b)
	{
		if (U64(b, 55200) == 0L && U64(b, 55216) == 0L && U64(b, 55224) == 0L)
		{
			return null;
		}
		ulong num = U64(b, 55232);
		return new NativeThreatPreparationStatus((U32(b, 4) & 2) != 0 && num != 0L && num == U64(b, 96) && num == U64(b, 104) && U64(b, 112) == 0L && U64(b, 55240) == U64(b, 120), U64(b, 55208), U64(b, 55216), U64(b, 55224), num, U64(b, 55240), U64(b, 55248), U64(b, 55256), U64(b, 55264), U64(b, 55272), U32(b, 55280), U32(b, 55284), Number(b, 55288), Number(b, 55292), U64(b, 55296), U64(b, 55304));
		static float? Number(byte[] data, int offset)
		{
			float num2 = BitConverter.ToSingle(data, offset);
			if (!float.IsFinite(num2))
			{
				return null;
			}
			return num2;
		}
	}

	private void ReleaseAttackInput(byte[] b)
	{
		ulong num = U64(b, 55088);
		if (U32(b, 55136) != 0 && num != 0L && num == U64(b, 128) && TryCurrentPlayer(out var creature) && creature == U64(b, 120))
		{
			Span<byte> span = stackalloc byte[8];
			Span<byte> span2 = stackalloc byte[8];
			Span<byte> span3 = stackalloc byte[4];
			if (_memory.TryRead(num + 32, span))
			{
				ulong num2 = BinaryPrimitives.ReadUInt64LittleEndian(span);
				if (num2 != 0L && num2 == U64(b, 55096) && _memory.TryRead(num + 40, span2))
				{
					ulong num3 = BinaryPrimitives.ReadUInt64LittleEndian(span2);
					bool flag = false;
					for (int i = 7; i <= 8; i++)
					{
						ulong num4 = (ulong)(1L << i);
						if ((U64(b, 55104) & num4) != 0L && (num3 & num4) == 0L && _memory.TryRead(num2 + (ulong)(4 * i), span3) && BitConverter.ToSingle(span3) == 0f)
						{
							_memory.WriteExact(num2 + (ulong)(4 * i), b.AsSpan(55112 + 4 * (i - 7), 4));
							num3 |= num4;
							flag = true;
						}
					}
					if (flag)
					{
						_memory.WriteExact(num + 40, BitConverter.GetBytes(num3));
					}
				}
			}
		}
		_memory.WriteExact(_state + 55088 + 48, new byte[4]);
	}

	private void ReleaseBlueInput(byte[] b)
	{
		ulong num = U64(b, 277088);
		if (U32(b, 277188) != 0 && num != 0L && num == U64(b, 128) && TryCurrentPlayer(out var creature) && creature == U64(b, 277120) && creature == U64(b, 120))
		{
			ulong num2 = U64(_memory.ReadExact(num + 32, 8), 0);
			if (num2 != 0L && num2 == U64(b, 277096))
			{
				ulong num3 = U64(_memory.ReadExact(num + 40, 8), 0);
				if ((num3 & 0x20) != 0L && ((ReadOnlySpan<byte>)_memory.ReadExact(num2 + 20, 4).AsSpan()).SequenceEqual((ReadOnlySpan<byte>)b.AsSpan(277180, 4)))
				{
					_memory.WriteExact(num + 40, BitConverter.GetBytes(num3 & 0xFFFFFFFFFFFFFFDFuL));
					_memory.WriteExact(num2 + 20, b.AsSpan(277176, 4));
				}
			}
		}
		_memory.WriteExact(_state + 276976 + 212, new byte[4]);
	}

	private void ReleaseDirection(byte[] b)
	{
		if (U32(b, 9024) == 0)
		{
			return;
		}
		ulong num = U64(b, 9000);
		if (num != 0L && num == U64(b, 128) && TryCurrentPlayer(out var creature) && creature == U64(b, 120))
		{
			Span<byte> span = stackalloc byte[8];
			Span<byte> destination = stackalloc byte[1];
			Span<byte> span2 = stackalloc byte[56];
			if (_memory.TryRead(num + 8, span))
			{
				ulong num2 = BinaryPrimitives.ReadUInt64LittleEndian(span);
				if (num2 != 0L && num2 == U64(b, 9008) && _memory.TryRead(num2 + 837, destination))
				{
					ulong num3 = num2 + (uint)((destination[0] != 0) ? 408 : 332);
					if (num3 == U64(b, 9016) && _memory.TryRead(num3 + 16, span2) && ((ReadOnlySpan<byte>)span2).SequenceEqual((ReadOnlySpan<byte>)b.AsSpan(9132, 56)))
					{
						_memory.WriteExact(num3 + 16, b.AsSpan(9056, 56));
					}
				}
			}
		}
		_memory.WriteExact(_state + 8776 + 248, new byte[4]);
	}

	private NativeDodgeStatus ReadDodge(byte[] b, NativePreparedWaveStatus? preparedWaves = null, byte[]? spatial = null, byte[]? explicitRaw = null)
	{
		byte[] array = ((_binding.ArrowPartFlags != 0L) ? _memory.ReadExact(_state + 259784, 2560) : null);
		List<NativeDodgeThreat> list = new List<NativeDodgeThreat>();
		int i;
		for (i = 0; i < 64; i++)
		{
			int num = 336 + 64 * i;
			ulong num2 = U64(b, num);
			if (num2 == 0L)
			{
				continue;
			}
			int num3 = 9208 + 48 * i;
			NativeMeleeTiming nativeMeleeTiming = null;
			int num4 = 39680 + 24 * i;
			if (U64(b, num4) != 0L)
			{
				nativeMeleeTiming = ReadMeleeTiming(b, num4);
			}
			ulong num5 = U64(b, 41312 + 40 * i);
			NativePreparedWaveEntry preparedWave = preparedWaves?.Entries.FirstOrDefault((NativePreparedWaveEntry x) => x.Slot == i);
			bool flag = array != null && U64(array, 40 * i) != 0L && U64(array, 40 * i + 8) != 0L && U64(b, num + 32) == 0L && U64(array, 40 * i + 16) == num2 && U64(array, 40 * i + 24) == U64(b, num + 24) && U32(array, 40 * i + 32) == U32(b, num + 40);
			NativeExplicitSourceStatus nativeExplicitSourceStatus = ((explicitRaw != null) ? ReadExplicitSource(explicitRaw, i) : null);
			if ((object)nativeExplicitSourceStatus == null || nativeExplicitSourceStatus.GameObject == 0 || nativeExplicitSourceStatus.Collision == 0 || num2 != ((nativeExplicitSourceStatus.DamageOwner != 0L) ? nativeExplicitSourceStatus.DamageOwner : nativeExplicitSourceStatus.GameObject) || U64(b, num + 8) != nativeExplicitSourceStatus.GameObject || U64(b, num + 24) != nativeExplicitSourceStatus.Collision || U32(b, num + 40) != nativeExplicitSourceStatus.ReceiptSequence)
			{
				nativeExplicitSourceStatus = null;
			}
			ulong collision = U64(b, num + 24);
			uint blockPhase = U32(b, num3 + 20);
			uint qualification = U32(b, num3 + 44);
			ulong exposedSide = U64(b, num3 + 8);
			uint sequence = U32(b, num + 40);
			uint consumed = U32(b, num + 44);
			ulong epoch = U64(b, num + 48);
			ulong moveHash = U64(b, num + 56);
			NativeDecisionAudit? decision = ReadDecisionAudit(b, i);
			NativeMeleeTiming timing = nativeMeleeTiming;
			ulong? concussionInstance = ((num5 == 0L) ? ((ulong?)null) : new ulong?(num5));
			NativeEvadeAttemptStatus evadeAttempt = new NativeEvadeAttemptStatus(U64(b, 48336 + 24 * i), U64(b, 48336 + 24 * i + 8), U32(b, 48336 + 24 * i + 16), U32(b, 48336 + 24 * i + 20));
			ulong hitFlags = U64(b, num3);
			uint collisionFlags = U32(b, num3 + 16);
			ulong sourceGameObject = U64(b, num + 8);
			ulong targetHandle = U64(b, num + 16);
			ulong? beamInstance;
			if (spatial != null)
			{
				ulong num6 = U64(spatial, 96 + 56 * i);
				if (num6 != 0L)
				{
					beamInstance = num6;
					goto IL_033d;
				}
			}
			beamInstance = null;
			goto IL_033d;
			IL_033d:
			list.Add(new NativeDodgeThreat(num2, collision, blockPhase, qualification, exposedSide, sequence, consumed, epoch, moveHash, decision, timing, concussionInstance, evadeAttempt, preparedWave, hitFlags, collisionFlags, sourceGameObject, targetHandle, beamInstance, spatial != null && spatial[3680 + i] != 0, flag ? new ulong?(U64(array, 40 * i)) : ((ulong?)null), flag ? new ulong?(U64(array, 40 * i + 8)) : ((ulong?)null), nativeExplicitSourceStatus, i));
		}
		float num7 = BitConverter.ToSingle(b, 9032);
		float num8 = BitConverter.ToSingle(b, 9036);
		return new NativeDodgeStatus(U64(b, 8888), U64(b, 8896), U64(b, 8904), U64(b, 8912), (uint)U64(b, 8920), U64(b, 8928), U64(b, 8936), U64(b, 8944), U32(b, 9024) != 0, float.IsFinite(num7) ? new float?(num7) : ((float?)null), float.IsFinite(num8) ? new float?(num8) : ((float?)null), U64(b, 9192), (uint)U64(b, 9200), list, ReadMotion(b), U64(b, 17920), new NativeActionUpdateStatus(U64(b, 28176), U64(b, 28184), U64(b, 28192)));
	}

	private static NativeMeleeTiming ReadMeleeTiming(byte[] b, int p)
	{
		return new NativeMeleeTiming(U64(b, p), Number(b, p + 8), Number(b, p + 12), Number(b, p + 16), Number(b, p + 20));
		static float? Number(byte[] bytes, int offset)
		{
			float num = BitConverter.ToSingle(bytes, offset);
			if (!float.IsFinite(num))
			{
				return null;
			}
			return num;
		}
	}

	private static NativeMeleeStatus? ReadMelee(byte[] b)
	{
		int num = 39584;
		bool num2 = U64(b, num) != 0L || U64(b, num + 8) != 0L || U64(b, num + 16) != 0L || U64(b, num + 24) != 0;
		NativeForecastWindowStatus nativeForecastWindowStatus = new NativeForecastWindowStatus(U64(b, num + 32), U64(b, num + 40), U64(b, num + 48), U64(b, num + 56), Number(b, num + 64), Number(b, num + 68), Number(b, num + 72), Number(b, num + 76), U32(b, num + 80), U32(b, num + 84), U32(b, num + 88), U32(b, num + 92));
		if (!num2 && nativeForecastWindowStatus.Epoch == 0L && nativeForecastWindowStatus.Player == 0L && nativeForecastWindowStatus.BlockMove == 0L && nativeForecastWindowStatus.DodgeMove == 0L && nativeForecastWindowStatus.BlockCount == 0 && nativeForecastWindowStatus.DodgeCount == 0 && nativeForecastWindowStatus.Status == 0 && nativeForecastWindowStatus.Visited == 0)
		{
			return null;
		}
		return new NativeMeleeStatus(U64(b, num + 8), U64(b, num + 16), U64(b, num + 24), nativeForecastWindowStatus);
		static float? Number(byte[] bytes, int offset)
		{
			float num3 = BitConverter.ToSingle(bytes, offset);
			if (!float.IsFinite(num3))
			{
				return null;
			}
			return num3;
		}
	}

	private static NativeRangedStatus? ReadRanged(byte[] b, byte[]? ownerlessArrowRaw = null)
	{
		if (U64(b, 28312) == 0L && U64(b, 28320) == 0L && U64(b, 28328) == 0L && U64(b, 28336) == 0L)
		{
			return null;
		}
		uint num = Math.Min(U32(b, 28440), 64u);
		List<NativeRangedThreat> list = new List<NativeRangedThreat>((int)num);
		for (int i = 0; i < num; i++)
		{
			int num2 = 28456 + i * 104;
			if (U64(b, num2) != 0L)
			{
				list.Add(new NativeRangedThreat(U64(b, num2), U64(b, num2 + 8), U64(b, num2 + 16), U64(b, num2 + 24), U64(b, num2 + 32), U64(b, num2 + 40), U64(b, num2 + 48), new float?[4]
				{
					Number(b, num2 + 56),
					Number(b, num2 + 60),
					Number(b, num2 + 64),
					Number(b, num2 + 68)
				}, U64(b, num2 + 72), U32(b, num2 + 80), U32(b, num2 + 84), U32(b, num2 + 88), U32(b, num2 + 92), U64(b, num2 + 96)));
			}
		}
		return new NativeRangedStatus(U64(b, 28344), U64(b, 28352), U64(b, 28360), U64(b, 28368), U64(b, 28376), U64(b, 28384), U64(b, 28392), U64(b, 28400), U64(b, 28408), U64(b, 28416), U64(b, 28424), U64(b, 28432), U32(b, 28440), U32(b, 28444) != 0, U32(b, 28448) != 0, U32(b, 28452), list, new NativeRangedDodgeStatus(U64(b, 35160), U64(b, 35168), U64(b, 35176), U64(b, 35184), U64(b, 35192), U64(b, 35200), U64(b, 35208), U64(b, 35216), new float?[4]
		{
			Number(b, 35224),
			Number(b, 35228),
			Number(b, 35232),
			Number(b, 35236)
		}, U32(b, 35240), U32(b, 35244)), ReadForecast(b), (ownerlessArrowRaw == null) ? null : ReadOwnerlessArrowStatus(ownerlessArrowRaw));
		static float? Number(byte[] bytes, int offset)
		{
			float num3 = BitConverter.ToSingle(bytes, offset);
			if (!float.IsFinite(num3))
			{
				return null;
			}
			return num3;
		}
	}

	private static NativeOwnerlessArrowStatus? ReadOwnerlessArrowStatus(byte[] b)
	{
		ulong num = U64(b, 0);
		ulong num2 = U64(b, 8);
		ulong num3 = U64(b, 16);
		ulong num4 = U64(b, 24);
		List<NativeOwnerlessArrowIdentityStatus> list = new List<NativeOwnerlessArrowIdentityStatus>();
		for (int i = 0; i < 64; i++)
		{
			int num5 = 32 + i * 96;
			uint num6 = U32(b, num5 + 92);
			if ((num6 & 1) != 0)
			{
				list.Add(new NativeOwnerlessArrowIdentityStatus(U64(b, num5), U64(b, num5 + 8), U64(b, num5 + 16), U64(b, num5 + 24), U64(b, num5 + 32), U64(b, num5 + 40), U64(b, num5 + 48), U64(b, num5 + 56), U64(b, num5 + 64), U64(b, num5 + 72), U64(b, num5 + 80), U32(b, num5 + 88), num6));
			}
		}
		if (num == 0L && num2 == 0L && num3 == 0L && num4 == 0L && list.Count == 0)
		{
			return null;
		}
		return new NativeOwnerlessArrowStatus(num, num2, num3, num4, list);
	}

	private static NativeForecastStatus? ReadForecast(byte[] b)
	{
		if (U64(b, 35248) == 0L && U64(b, 35256) == 0L && U64(b, 35264) == 0L && U64(b, 35272) == 0L)
		{
			return null;
		}
		NativeForecastWindowStatus window = new NativeForecastWindowStatus(U64(b, 35336), U64(b, 35344), U64(b, 35352), U64(b, 35360), Number(b, 35368), Number(b, 35372), Number(b, 35376), Number(b, 35380), U32(b, 35384), U32(b, 35388), U32(b, 35392), U32(b, 35396));
		uint num = Math.Min(U32(b, 28440), 64u);
		List<NativeForecastEntry> list = new List<NativeForecastEntry>((int)num);
		for (int i = 0; i < num; i++)
		{
			int num2 = 35416 + i * 64;
			if (U64(b, num2) != 0L)
			{
				list.Add(new NativeForecastEntry(U64(b, num2), U64(b, num2 + 8), U64(b, num2 + 16), U64(b, num2 + 24), U64(b, num2 + 32), Number(b, num2 + 40), Number(b, num2 + 44), Number(b, num2 + 48), Number(b, num2 + 52), U32(b, num2 + 56), U32(b, num2 + 60)));
			}
		}
		NativeForecastContactFilterStatus contactFilter = null;
		if (U64(b, 39512) != 0L)
		{
			float num3 = BitConverter.ToSingle(b, 39560);
			contactFilter = new NativeForecastContactFilterStatus(U64(b, 39520), U64(b, 39528), U64(b, 39536), U64(b, 39544), U64(b, 39552), float.IsFinite(num3) ? new float?(num3) : ((float?)null));
		}
		return new NativeForecastStatus(window, U64(b, 35400), U64(b, 35408), list, contactFilter);
		static float? Number(byte[] bytes, int offset)
		{
			float num4 = BitConverter.ToSingle(bytes, offset);
			if (!float.IsFinite(num4))
			{
				return null;
			}
			return num4;
		}
	}

	private static NativeInputAvailabilityStatus? ReadInputAvailability(byte[] b)
	{
		ulong num = U64(b, 35112);
		ulong num2 = U64(b, 35120);
		ulong num3 = U64(b, 35128);
		ulong num4 = U64(b, 35136);
		float num5 = BitConverter.ToSingle(b, 35144);
		float num6 = BitConverter.ToSingle(b, 35148);
		uint num7 = U32(b, 35152);
		uint num8 = U32(b, 35156);
		if (num == 0L && num2 == 0L && num3 == 0L && num4 == 0L && num7 == 0 && num8 == 0)
		{
			return null;
		}
		return new NativeInputAvailabilityStatus(num, num2, num3, num4, ((num8 & 2) != 0 && float.IsFinite(num5)) ? new float?(num5) : ((float?)null), ((num8 & 4) != 0 && float.IsFinite(num6)) ? new float?(num6) : ((float?)null), num7, num8);
	}

	private static NativeConcussionStatus? ReadConcussion(byte[] b)
	{
		bool flag = U64(b, 41216) != 0L || U64(b, 41224) != 0L || U64(b, 41232) != 0L || U64(b, 41240) != 0L || U64(b, 41248) != 0;
		ulong num = U64(b, 41256);
		ulong num2 = U64(b, 41264);
		ulong num3 = U64(b, 41272);
		ulong num4 = U64(b, 41280);
		ulong num5 = U64(b, 41288);
		ulong num6 = U64(b, 41296);
		ulong num7 = U64(b, 41304);
		List<NativeConcussionOrigin> list = new List<NativeConcussionOrigin>();
		for (int i = 0; i < 64; i++)
		{
			int num8 = 41312 + 40 * i;
			ulong num9 = U64(b, num8);
			if (num9 != 0L)
			{
				float num10 = BitConverter.ToSingle(b, num8 + 32);
				list.Add(new NativeConcussionOrigin(num9, U64(b, num8 + 8), U64(b, num8 + 16), U32(b, num8 + 24), U32(b, num8 + 28), float.IsFinite(num10) ? new float?(num10) : ((float?)null), U32(b, num8 + 36)));
			}
		}
		if (!flag && num == 0L && num2 == 0L && num3 == 0L && num4 == 0L && num5 == 0L && num6 == 0L && num7 == 0L && list.Count == 0)
		{
			return null;
		}
		return new NativeConcussionStatus(num, num2, num3, num4, num5, num6, num7, list);
	}

	private static NativeWaveTransitionStatus ReadWaveTransition(byte[] state)
	{
		List<NativeWaveTransitionEntry> list = new List<NativeWaveTransitionEntry>();
		for (int i = 0; i < 64; i++)
		{
			int num = 32 + i * 192;
			if (U64(state, num) != 0L)
			{
				list.Add(new NativeWaveTransitionEntry(i, U64(state, num), U64(state, num + 8), U64(state, num + 16), U64(state, num + 24), U64(state, num + 32), U64(state, num + 40), U64(state, num + 48), U64(state, num + 56), U64(state, num + 64), U64(state, num + 72), U64(state, num + 80), U64(state, num + 88), U64(state, num + 96), U64(state, num + 104), U64(state, num + 112), U64(state, num + 120), U64(state, num + 128), U64(state, num + 136), U64(state, num + 144), U64(state, num + 152), U32(state, num + 160), U32(state, num + 164), U32(state, num + 168), U32(state, num + 172), U32(state, num + 176), U32(state, num + 180)));
			}
		}
		return new NativeWaveTransitionStatus(U64(state, 0), U64(state, 8), U64(state, 16), U64(state, 24), list);
	}

	private NativeWaveAppendStatus ReadWaveAppendForCurrentImage(byte[] state, byte[] check)
	{
		NativeWaveAppendStatus nativeWaveAppendStatus = ReadWaveAppend(state, check);
		return nativeWaveAppendStatus with
		{
			Entries = nativeWaveAppendStatus.Entries.Select((NativeWaveAppendEntry entry) => entry with
			{
				CallerImageBase = _binding.ModuleBase
			}).ToArray()
		};
	}

	private static NativeWaveAppendStatus ReadWaveAppend(byte[] state, byte[] check)
	{
		List<NativeWaveAppendEntry> list = new List<NativeWaveAppendEntry>();
		for (int i = 0; i < 64; i++)
		{
			int num = 152 + i * 304;
			uint num2 = U32(state, num + 112);
			if ((num2 & 1) != 0 || num2 != U32(check, num + 112) || U64(state, num) != U64(check, num))
			{
				continue;
			}
			ulong num3 = U64(state, num);
			if (num3 != 0L)
			{
				byte[] copied = state.AsSpan(num + 120, 178).ToArray();
				ulong callerReturnAddress = U64(copied, 24);
				copied.AsSpan(24, 8).Clear();
				float?[] transform = (from num4 in Enumerable.Range(0, 16)
					select Number(copied, 32 + 4 * num4)).ToArray();
				float?[] sourceWorld = (from num4 in Enumerable.Range(0, 4)
					select Number(copied, 96 + 4 * num4)).ToArray();
				list.Add(new NativeWaveAppendEntry(num3, U64(state, num + 8), U64(state, num + 16), U64(state, num + 24), U64(state, num + 32), U64(state, num + 40), U64(state, num + 48), U64(state, num + 56), U64(state, num + 64), U32(state, num + 96), U32(state, num + 100), U32(state, num + 104), U32(state, num + 108) != 0, num2, U64(state, num + 72), U64(state, num + 80), U64(state, num + 88), transform, sourceWorld, copied, callerReturnAddress));
			}
		}
		return new NativeWaveAppendStatus(U64(state, 0) != 0, U64(state, 8), U64(state, 16), U64(state, 24), U64(state, 32), U64(state, 40), U64(state, 48), U64(state, 56), U64(state, 64), U64(state, 72), U64(state, 80), U64(state, 88), U64(state, 96), U64(state, 104), U64(state, 112), U64(state, 120), U64(state, 128), U64(state, 136), U64(state, 144), list.OrderBy((NativeWaveAppendEntry x) => x.Sequence).ToArray());
		static float? Number(byte[] b, int at)
		{
			float num4 = BitConverter.ToSingle(b, at);
			if (!float.IsFinite(num4))
			{
				return null;
			}
			return num4;
		}
	}

	private NativeWorldMotionStatus ReadWorldMotion(byte[] data)
	{
		return ParseWorldMotion(data, (int offset) => U32(_memory.ReadExact(_state + 399640 + (ulong)offset, 4), 0), _worldMotionVerifiedEpoch, _worldMotionVerifiedRevision, delegate(ulong epoch, uint revision)
		{
			_worldMotionVerifiedEpoch = epoch;
			_worldMotionVerifiedRevision = revision;
		});
	}

	internal static NativeWorldMotionStatus ParseWorldMotion(byte[] data, Func<int, uint>? readLiveRevision, ulong verifiedEpoch, uint verifiedRevision, Action<ulong, uint>? recordVerified)
	{
		List<NativeWorldMotionEntryStatus> list = new List<NativeWorldMotionEntryStatus>();
		ulong num = 0uL;
		ulong num2 = U64(data, 24);
		for (int i = 0; i < 256; i++)
		{
			int num3 = 48 + i * 112;
			uint num4 = U32(data, num3 + 80);
			if (num4 == 0 || U64(data, num3) == 0L)
			{
				continue;
			}
			uint num5 = U32(data, num3 + 108);
			bool flag = U64(data, num3 + 88) != 0L || num5 != 0;
			if ((num4 & 1) != 0)
			{
				if (flag)
				{
					num++;
				}
				continue;
			}
			if (flag)
			{
				ulong num6 = U64(data, num3);
				if (num6 > num2)
				{
					num++;
					continue;
				}
				if (num6 == num2 && (verifiedEpoch != num6 || verifiedRevision != num4))
				{
					uint? num7 = readLiveRevision?.Invoke(num3 + 80);
					if (!num7.HasValue)
					{
						num++;
						continue;
					}
					if (num7.Value != num4 || (num7.Value & 1) != 0)
					{
						num++;
						continue;
					}
					recordVerified?.Invoke(num6, num4);
				}
			}
			float? num8 = Number(data, num3 + 100);
			list.Add(new NativeWorldMotionEntryStatus(U64(data, num3), U64(data, num3 + 8), U64(data, num3 + 16), U64(data, num3 + 24), U64(data, num3 + 32), U64(data, num3 + 40), Number(data, num3 + 48), Number(data, num3 + 52), Number(data, num3 + 56), Number(data, num3 + 60), U32(data, num3 + 64), U32(data, num3 + 68), U32(data, num3 + 72), U32(data, num3 + 76), num4, U64(data, num3 + 88), Number(data, num3 + 96).GetValueOrDefault(), ((num5 & 4) != 0) ? num8 : ((float?)null), U32(data, num3 + 104), num5));
		}
		return new NativeWorldMotionStatus(U64(data, 0), U64(data, 8), U64(data, 16), U64(data, 24), U64(data, 32), U64(data, 40), list.OrderBy((NativeWorldMotionEntryStatus x) => x.Epoch).ToArray(), num);
		static float? Number(byte[] b, int at)
		{
			float num9 = BitConverter.ToSingle(b, at);
			if (!float.IsFinite(num9))
			{
				return null;
			}
			return num9;
		}
	}

	private static NativeContactStatus? ReadContacts(byte[] raw, byte[] early, byte[] prefix, ulong epoch)
	{
		List<NativeContactEntry> list = new List<NativeContactEntry>();
		for (int i = 0; i < 64; i++)
		{
			int p = 96 + i * 128;
			if (U64(raw, p) != epoch || U64(raw, p + 8) == 0L)
			{
				continue;
			}
			NativeEarlyGeometry earlyGeometry = null;
			int g = i * 144;
			int num = 336 + i * 64;
			if (U32(raw, p + 28) == 1 && (U32(early, g + 60) & 1) != 0 && U64(early, g) == epoch && U64(early, g + 8) == U64(raw, p + 8) && U64(early, g + 16) == U64(raw, p + 16) && U32(early, g + 56) == U32(raw, p + 24) && U64(early, g + 24) == U64(prefix, num + 16) && U64(early, g + 32) == U64(prefix, 120) && U64(prefix, num + 48) == epoch && U64(prefix, num) == U64(raw, p + 8) && U64(prefix, num + 24) == U64(raw, p + 16) && U32(prefix, num + 40) == U32(raw, p + 24))
			{
				earlyGeometry = new NativeEarlyGeometry(U64(early, g), U64(early, g + 8), U64(early, g + 16), U64(early, g + 24), U64(early, g + 32), U64(early, g + 40), U64(early, g + 48), U32(early, g + 56), U32(early, g + 60), U32(early, g + 64), U32(early, g + 68), (from j in Enumerable.Range(0, 4)
					select Number(early, g + 72 + j * 4)).ToArray(), (from j in Enumerable.Range(0, 4)
					select Number(early, g + 88 + j * 4)).ToArray(), (from j in Enumerable.Range(0, 4)
					select Number(early, g + 104 + j * 4)).ToArray(), (from j in Enumerable.Range(0, 4)
					select Number(early, g + 120 + j * 4)).ToArray(), Number(early, g + 136), BitConverter.ToUInt16(early, g + 140), BitConverter.ToUInt16(early, g + 142));
			}
			list.Add(new NativeContactEntry(i, U64(raw, p), U64(raw, p + 8), U64(raw, p + 16), U32(raw, p + 24), U32(raw, p + 28), Number(raw, p + 32), Number(raw, p + 36), Number(raw, p + 40), Number(raw, p + 44), U64(raw, p + 48), U64(raw, p + 56), U32(raw, p + 64), U32(raw, p + 68), U32(raw, p + 72), U32(raw, p + 76), (from j in Enumerable.Range(0, 4)
				select Number(raw, p + 80 + j * 4)).ToArray(), (from j in Enumerable.Range(0, 4)
				select Number(raw, p + 96 + j * 4)).ToArray(), U32(raw, p + 112), U64(raw, p + 120), U32(raw, p + 116), earlyGeometry));
		}
		ulong num2 = U64(raw, 72);
		ulong num3 = U64(raw, 80);
		ulong num4 = U64(raw, 88);
		if (num2 != 0L || num3 != 0L || num4 != 0L || list.Count != 0)
		{
			return new NativeContactStatus(num2, num3, num4, list);
		}
		return null;
		static float? Number(byte[] b, int startIndex)
		{
			float num5 = BitConverter.ToSingle(b, startIndex);
			if (!float.IsFinite(num5))
			{
				return null;
			}
			return num5;
		}
	}

	private static NativePreparedWaveStatus? ReadPreparedWaves(byte[] raw, byte[] sourceSequences)
	{
		ulong num = U64(raw, 0);
		ulong num2 = U64(raw, 8);
		ulong num3 = U64(raw, 16);
		ulong num4 = U64(raw, 24);
		ulong num5 = U64(raw, 32);
		ulong num6 = U64(raw, 40);
		ulong num7 = U64(raw, 48);
		ulong num8 = U64(raw, 56);
		ulong num9 = U64(raw, 64);
		List<NativePreparedWaveEntry> list = new List<NativePreparedWaveEntry>();
		for (int i = 0; i < 64; i++)
		{
			int num10 = 72 + i * 64;
			ulong num11 = U64(raw, num10);
			ulong num12 = U64(raw, num10 + 8);
			ulong num13 = U64(raw, num10 + 16);
			ulong num14 = U64(raw, num10 + 24);
			uint num15 = U32(raw, num10 + 40);
			uint num16 = U32(raw, num10 + 44);
			ulong num17 = U64(raw, num10 + 48);
			ulong num18 = U64(raw, num10 + 56);
			if (num11 != 0L || num12 != 0L || num13 != 0L || num14 != 0L || num15 != 0 || num16 != 0 || num17 != 0L || num18 != 0L)
			{
				list.Add(new NativePreparedWaveEntry(i, num11, U64(raw, num10 + 8), U64(raw, num10 + 16), U64(raw, num10 + 24), Number(raw, num10 + 32), Number(raw, num10 + 36), num15, num16, num17, num18, U32(sourceSequences, i * 4)));
			}
		}
		if (num == 0L && num2 == 0L && num3 == 0L && num4 == 0L && num5 == 0L && num6 == 0L && num7 == 0L && num8 == 0L && num9 == 0L && list.Count == 0)
		{
			return null;
		}
		return new NativePreparedWaveStatus(num, num2, num3, num4, num5, num6, num7, num8, num9, list);
		static float? Number(byte[] bytes, int offset)
		{
			float num19 = BitConverter.ToSingle(bytes, offset);
			if (!float.IsFinite(num19))
			{
				return null;
			}
			return num19;
		}
	}

	private static NativeEvadePreviewStatus? ReadEvadePreview(byte[] b)
	{
		ulong num = U64(b, 43872);
		ulong num2 = U64(b, 43880);
		ulong num3 = U64(b, 43888);
		ulong num4 = U64(b, 43896);
		ulong num5 = U64(b, 43904);
		uint num6 = U32(b, 43912);
		uint num7 = U32(b, 43916);
		ulong num8 = U64(b, 43920);
		ulong num9 = U64(b, 43928);
		uint[] array = new uint[64];
		bool flag = false;
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = U32(b, 43936 + 4 * i);
			flag |= array[i] != 0;
		}
		bool flag2 = U32(b, 44192) != 0;
		if (!flag2 && num == 0L && num2 == 0L && num3 == 0L && num4 == 0L && num5 == 0L && num6 == 0 && num7 == 0 && num8 == 0L && num9 == 0L && !flag)
		{
			return null;
		}
		return new NativeEvadePreviewStatus(num, num2, num3, num4, num5, num6, num7, num8, num9, array, flag2, U32(b, 44196));
	}

	private static NativeDecisionAudit? ReadDecisionAudit(byte[] b, int index)
	{
		int num = 17928 + index * 160;
		ulong num2 = U64(b, num);
		ulong num3 = U64(b, num + 8);
		uint num4 = U32(b, num + 16);
		uint num5 = U32(b, num + 20);
		uint num6 = U32(b, num + 24);
		uint num7 = U32(b, num + 28);
		uint num8 = U32(b, num + 32);
		uint num9 = U32(b, num + 36);
		uint num10 = U32(b, num + 40);
		uint num11 = U32(b, num + 44);
		ulong num12 = U64(b, num + 48);
		ulong num13 = U64(b, num + 56);
		ulong num14 = U64(b, num + 64);
		ulong num15 = U64(b, num + 72);
		ulong num16 = U64(b, num + 80);
		ulong num17 = U64(b, num + 88);
		ulong num18 = U64(b, num + 96);
		float num19 = BitConverter.ToSingle(b, num + 104);
		uint num20 = U32(b, num + 108);
		uint num21 = U32(b, num + 112);
		uint num22 = U32(b, num + 116);
		ulong num23 = U64(b, num + 120);
		ulong num24 = U64(b, num + 128);
		ulong num25 = U64(b, num + 136);
		ulong num26 = U64(b, num + 144);
		uint num27 = U32(b, num + 152);
		uint num28 = U32(b, num + 156);
		if (num2 == 0L && num3 == 0L && num4 == 0 && num5 == 0 && num6 == 0 && num7 == 0 && num8 == 0 && num9 == 0 && num10 == 0 && num11 == 0 && num12 == 0L && num13 == 0L && num14 == 0L && num15 == 0L && num16 == 0L && num17 == 0L && num18 == 0L && num19 == 0f && num20 == 0 && num21 == 0 && num22 == 0 && num23 == 0L && num24 == 0L && num25 == 0L && num26 == 0L && num27 == 0 && num28 == 0)
		{
			return null;
		}
		return new NativeDecisionAudit(num2, num3, num4, num5, num6, num7, num8, num9, num10, num11, num12, num13, num14, num15, num16, num17, num18, num19, num20, num21, num22, num23, num24, num25, num26, num27, num28);
	}

	private static NativeMotionStatus ReadMotion(byte[] b)
	{
		return new NativeMotionStatus(U64(b, 17696), U64(b, 17704), U64(b, 17712), U32(b, 17764), U64(b, 17728), U64(b, 17744), U64(b, 17768), U64(b, 17776), U64(b, 17784), U64(b, 17888), U64(b, 17896), U64(b, 17904), U64(b, 17912), Vector(b, 17856), Vector(b, 17872));
		static float? Number(byte[] bytes, int offset)
		{
			float num = BitConverter.ToSingle(bytes, offset);
			if (!float.IsFinite(num))
			{
				return null;
			}
			return num;
		}
		static float?[] Vector(byte[] bytes, int offset)
		{
			return new float?[4]
			{
				Number(bytes, offset),
				Number(bytes, offset + 4),
				Number(bytes, offset + 8),
				Number(bytes, offset + 12)
			};
		}
	}

	private static NativeEvadeDiagnostics ReadEvade(byte[] b)
	{
		List<NativeEvadeEvent> list = new List<NativeEvadeEvent>();
		for (int i = 0; i < 16; i++)
		{
			int num = 12312 + i * 336;
			if (U64(b, num) != 0L)
			{
				List<NativeEvadeAngle> list2 = new List<NativeEvadeAngle>();
				for (int j = 0; j < Math.Min(U32(b, num + 68), 8u); j++)
				{
					int num2 = num + 144 + j * 24;
					list2.Add(new NativeEvadeAngle(Number(b, num2), Number(b, num2 + 4), U32(b, num2 + 8), U64(b, num2 + 16)));
				}
				list.Add(new NativeEvadeEvent(U64(b, num), U64(b, num + 8), U64(b, num + 16), U64(b, num + 24), U64(b, num + 32), U64(b, num + 40), U64(b, num + 48), U32(b, num + 56), U32(b, num + 60), U32(b, num + 64), Number(b, num + 72), U32(b, num + 76) != 0, Vector(b, num + 80), Vector(b, num + 96), Vector(b, num + 112), Vector(b, num + 128), list2));
			}
		}
		return new NativeEvadeDiagnostics(U64(b, 12296), U64(b, 12304), list.OrderBy((NativeEvadeEvent x) => x.Sequence).ToArray());
		static float? Number(byte[] bytes, int offset)
		{
			float num3 = BitConverter.ToSingle(bytes, offset);
			if (!float.IsFinite(num3))
			{
				return null;
			}
			return num3;
		}
		static float?[] Vector(byte[] bytes, int offset)
		{
			return new float?[4]
			{
				Number(bytes, offset),
				Number(bytes, offset + 4),
				Number(bytes, offset + 8),
				Number(bytes, offset + 12)
			};
		}
	}

	private static NativeDefenseDiagnostics ReadDiagnostics(byte[] b)
	{
		List<NativeWindowAudit> list = new List<NativeWindowAudit>(16);
		for (int i = 0; i < 16; i++)
		{
			int num = 4472 + i * 80;
			if (U64(b, num) != 0L)
			{
				list.Add(new NativeWindowAudit(U64(b, num), U64(b, num + 8), U64(b, num + 16), U64(b, num + 24), U64(b, num + 32), U64(b, num + 40), U32(b, num + 48), U32(b, num + 52), U32(b, num + 56), U32(b, num + 60), U64(b, num + 64), U64(b, num + 72)));
			}
		}
		return new NativeDefenseDiagnostics(U64(b, 4448), U64(b, 4456), U64(b, 4464), list, U64(b, 5752), U32(b, 5760), U32(b, 5764), U64(b, 5768), U64(b, 5776));
	}

	private static NativeBlockEvidence? ReadBlockEvidence(byte[] b)
	{
		if (U64(b, 6592) == 0L)
		{
			return null;
		}
		List<ulong> list = new List<ulong>(8);
		for (int i = 0; i < Math.Min(U32(b, 6656), 8u); i++)
		{
			list.Add(U64(b, 6664 + i * 8));
		}
		List<NativeBlockRuleEvidence> list2 = new List<NativeBlockRuleEvidence>(32);
		for (int j = 0; j < Math.Min(U32(b, 6652), 32u); j++)
		{
			int num = 6728 + j * 64;
			list2.Add(new NativeBlockRuleEvidence(U64(b, num), U32(b, num + 8), U32(b, num + 12), U64(b, num + 16), U64(b, num + 24), U64(b, num + 32), U64(b, num + 40), U64(b, num + 48), U64(b, num + 56)));
		}
		return new NativeBlockEvidence(U64(b, 6592), U64(b, 6600), U64(b, 6608), U64(b, 6616), U64(b, 6624), U32(b, 6632) != 0, U32(b, 6636) != 0, U32(b, 6640), U32(b, 6644), U32(b, 6648), U32(b, 6660), list, list2);
	}

	private static NativeProtectionSnapshot ReadProtection(byte[] b)
	{
		List<NativeProtectionDecision> list = new List<NativeProtectionDecision>(16);
		for (int i = 0; i < 16; i++)
		{
			int num = 5816 + i * 48;
			if (U64(b, num) != 0L)
			{
				list.Add(new NativeProtectionDecision(U64(b, num), U64(b, num + 8), U64(b, num + 16), U64(b, num + 24), U64(b, num + 32), U32(b, num + 40) != 0));
			}
		}
		return new NativeProtectionSnapshot(U64(b, 5792), U64(b, 5800), U64(b, 5808), list);
	}

	private bool TryCurrentPlayer(out ulong creature)
	{
		creature = 0uL;
		Span<byte> span = stackalloc byte[8];
		if (!_memory.TryRead(_binding.PlayerGlobal, span))
		{
			return false;
		}
		ulong num = BinaryPrimitives.ReadUInt64LittleEndian(span);
		if (num == 0L || !_memory.TryRead(num + 8, span))
		{
			return false;
		}
		creature = BinaryPrimitives.ReadUInt64LittleEndian(span);
		return creature != 0;
	}

	private IEnumerable<(ulong Start, ulong End)> CodeRanges()
	{
		foreach (NativeCodePatch patch in _patches)
		{
			(ulong, ulong)? allocationRange = patch.AllocationRange;
			if (allocationRange.HasValue)
			{
				yield return allocationRange.GetValueOrDefault();
			}
		}
		RemoteNativeModule module = _module;
		if (module != null && module.Address != 0L)
		{
			yield return (Start: _module.Address, End: _module.Address + (ulong)_module.ImageSize);
		}
		if (_state != 0L)
		{
			yield return (Start: _state, End: _state + 765776);
		}
	}

	private bool MatchesReferencePair(NativeDefenseSite site, uint siteReference, uint targetReference)
	{
		if (_binding.GameAddresses != null)
		{
			if (site.SiteReferenceRva == siteReference)
			{
				return site.TargetReferenceRva == targetReference;
			}
			return false;
		}
		checked
		{
			if (_binding.AllowLegacyAddressMap && site.Address == _binding.ModuleBase + siteReference)
			{
				return site.Target == _binding.ModuleBase + targetReference;
			}
			return false;
		}
	}

	private void ValidateSites()
	{
		ResolvedGameAddresses gameAddresses = _binding.GameAddresses;
		if (gameAddresses == null && !_binding.AllowLegacyAddressMap)
		{
			throw new InvalidOperationException("生产原生Hook拒绝缺少ResolvedGameAddresses的绑定");
		}
		if (gameAddresses != null)
		{
			if (_binding.AllowLegacyAddressMap || gameAddresses.ModuleBase != _binding.ModuleBase || gameAddresses.ModuleSize == 0 || string.IsNullOrWhiteSpace(gameAddresses.BuildLabel))
			{
				throw new ArgumentException("ResolvedGameAddresses与Hook绑定的模块身份不一致");
			}
			foreach (NativeDefenseSite site in _binding.Sites)
			{
				if (site.Kind == NativeDefenseSiteKind.HitSelector)
				{
					continue;
				}
				uint? siteReferenceRva = site.SiteReferenceRva;
				if (siteReferenceRva.HasValue)
				{
					uint valueOrDefault = siteReferenceRva.GetValueOrDefault();
					if (gameAddresses.TryGet(valueOrDefault, out ResolvedAddress address) && address.Address == site.Address && address.CurrentRva < gameAddresses.ModuleSize)
					{
						siteReferenceRva = site.TargetReferenceRva;
						if (siteReferenceRva.HasValue)
						{
							uint valueOrDefault2 = siteReferenceRva.GetValueOrDefault();
							if (!gameAddresses.TryGet(valueOrDefault2, out ResolvedAddress address2) || address2.Address != site.Target || address2.CurrentRva >= gameAddresses.ModuleSize)
							{
								throw new ArgumentException($"Hook target缺少有效解析引用：{site.Kind}");
							}
						}
						else if (site.Target != 0L || site.Kind != NativeDefenseSiteKind.Bind)
						{
							throw new ArgumentException($"Hook target缺少独立解析引用：{site.Kind}");
						}
						if (site.Original.Length == 0)
						{
							throw new ArgumentException($"Hook site没有签名原始指令：{site.Kind}");
						}
						continue;
					}
				}
				throw new ArgumentException($"Hook site缺少有效解析引用：{site.Kind}");
			}
		}
		foreach (NativeDefenseSite site2 in _binding.Sites)
		{
			if (site2.Kind == NativeDefenseSiteKind.HitSelector)
			{
				if (ValidateHitSelectorSite(site2))
				{
					_hitSelectorSiteValid = true;
				}
				continue;
			}
			if (site2.Kind == NativeDefenseSiteKind.ShieldLeaf && (!MatchesReferencePair(site2, 11776865u, 11778528u) || site2.EntryPoint || site2.TailJump))
			{
				throw new ArgumentException("Shield-leaf observer must use the exact verified B3B361 CALLsite and B3B9E0 target");
			}
			if (site2.Kind == NativeDefenseSiteKind.EscapeController && (!MatchesReferencePair(site2, 14130050u, 14147600u) || site2.EntryPoint || site2.TailJump))
			{
				throw new ArgumentException("移动 profile 观察必须使用已核 D79B82→D7E010 三参自然 CALL");
			}
			if (site2.Kind == NativeDefenseSiteKind.MotionResolve && (!MatchesReferencePair(site2, 10404114u, 14061952u) || site2.EntryPoint || site2.TailJump))
			{
				throw new ArgumentException("Motion-resolve Hook 必须使用已核 9EC112→D69180 四参自然 CALL");
			}
			if (site2.Kind == NativeDefenseSiteKind.EvadeIntentContext && (!MatchesReferencePair(site2, 11741103u, 11739504u) || site2.EntryPoint || site2.TailJump))
			{
				throw new ArgumentException("Evade-intent Hook 必须使用已核 B327AF→B32170 三参自然 CALL");
			}
			NativeDefenseSiteKind kind = site2.Kind;
			bool flag;
			if ((uint)(kind - 36) <= 2u)
			{
				kind = site2.Kind;
				uint? siteReferenceRva = site2.SiteReferenceRva;
				uint? targetReferenceRva = site2.TargetReferenceRva;
				switch (kind)
				{
				case NativeDefenseSiteKind.ArrowContact:
					if (siteReferenceRva.HasValue)
					{
						uint valueOrDefault3 = siteReferenceRva.GetValueOrDefault();
						if (valueOrDefault3 != 12986776)
						{
							if (valueOrDefault3 != 12987209)
							{
								if (valueOrDefault3 == 12987497 && targetReferenceRva.HasValue && targetReferenceRva == 12987968)
								{
									flag = true;
									break;
								}
							}
							else if (targetReferenceRva.HasValue && targetReferenceRva == 12987968)
							{
								flag = true;
								break;
							}
						}
						else if (targetReferenceRva.HasValue && targetReferenceRva == 12987968)
						{
							flag = true;
							break;
						}
					}
					goto default;
				case NativeDefenseSiteKind.ArrowPredict:
					if (siteReferenceRva.HasValue)
					{
						uint valueOrDefault3 = siteReferenceRva.GetValueOrDefault();
						if (valueOrDefault3 == 12989541 && targetReferenceRva.HasValue && targetReferenceRva == 13714704)
						{
							flag = true;
							break;
						}
					}
					goto default;
				case NativeDefenseSiteKind.ArrowConsume:
					if (siteReferenceRva.HasValue)
					{
						uint valueOrDefault3 = siteReferenceRva.GetValueOrDefault();
						if (valueOrDefault3 == 13716322 && targetReferenceRva.HasValue && targetReferenceRva == 13732672)
						{
							flag = true;
							break;
						}
					}
					goto default;
				default:
					flag = false;
					break;
				}
				bool flag2 = flag;
				if (!flag2 && _binding.GameAddresses == null)
				{
					ulong num = site2.Address - _binding.ModuleBase;
					ulong num2 = site2.Target - _binding.ModuleBase;
					switch (site2.Kind)
					{
					case NativeDefenseSiteKind.ArrowContact:
						if (num != 12986776)
						{
							if (num != 12987209)
							{
								if (num == 12987497 && num2 == 12987968)
								{
									flag = true;
									break;
								}
							}
							else if (num2 == 12987968)
							{
								flag = true;
								break;
							}
						}
						else if (num2 == 12987968)
						{
							flag = true;
							break;
						}
						goto default;
					case NativeDefenseSiteKind.ArrowPredict:
						if (num != 12989541 || num2 != 13714704)
						{
							goto default;
						}
						flag = true;
						break;
					case NativeDefenseSiteKind.ArrowConsume:
						if (num != 13716322 || num2 != 13732672)
						{
							goto default;
						}
						flag = true;
						break;
					default:
						flag = false;
						break;
					}
					flag2 = flag;
				}
				if (!flag2)
				{
					throw new ArgumentException("Arrow sampler CALL site is outside the verified current-build ABI set");
				}
			}
			flag = !site2.EntryPoint;
			if (flag)
			{
				kind = site2.Kind;
				bool flag3 = (((uint)(kind - 17) <= 2u || (uint)(kind - 33) <= 2u) ? true : false);
				flag = flag3;
			}
			if (flag)
			{
				throw new ArgumentException("执行诊断必须使用已验证的函数入口");
			}
			if (!((ReadOnlySpan<byte>)_memory.ReadExact(site2.Address, site2.Original.Length).AsSpan()).SequenceEqual((ReadOnlySpan<byte>)site2.Original))
			{
				throw new IOException($"原生A调用点不匹配：0x{site2.Address:X}");
			}
			if (site2.EntryPoint)
			{
				string s = site2.Kind switch
				{
					NativeDefenseSiteKind.TracePrefilter => "48895C2408", 
					NativeDefenseSiteKind.TraceBinding => "0FB68150110000", 
					NativeDefenseSiteKind.TraceClock => "40534883EC60", 
					NativeDefenseSiteKind.Transition => "488BC448895810", 
					NativeDefenseSiteKind.ScriptStop => "48895C2408", 
					NativeDefenseSiteKind.WaveAppend => "83B95012000018", 
					_ => throw new ArgumentException("未经验证的原生函数入口"), 
				};
				if (site2.Target != site2.Address || (_binding.GameAddresses == null && !((ReadOnlySpan<byte>)site2.Original.AsSpan()).SequenceEqual((ReadOnlySpan<byte>)Convert.FromHexString(s))))
				{
					throw new ArgumentException("诊断入口必须保留已验证的完整无相对寻址指令");
				}
			}
			else if (site2.Kind == NativeDefenseSiteKind.Bind)
			{
				if (!((ReadOnlySpan<byte>)site2.Original.AsSpan()).SequenceEqual((ReadOnlySpan<byte>)Convert.FromHexString("FF9080000000")))
				{
					throw new ArgumentException("玩家输入绑定必须保持原vtable+80调用");
				}
			}
			else if ((site2.TailJump && site2.Kind != NativeDefenseSiteKind.BlueCueEnd) || site2.Original.Length != 5 || site2.Original[0] != (site2.TailJump ? 233 : 232) || checked((ulong)((long)site2.Address + 5 + BinaryPrimitives.ReadInt32LittleEndian(site2.Original.AsSpan(1)))) != site2.Target)
			{
				throw new ArgumentException("原生A调用目标不匹配");
			}
		}
	}

	private bool ValidateHitSelectorSite(NativeDefenseSite site)
	{
		ResolvedGameAddresses gameAddresses = _binding.GameAddresses;
		if (!_binding.IncludeHitSelectorHook || site.EntryPoint || site.TailJump || site.SiteReferenceRva != 13973504 || site.TargetReferenceRva.HasValue || site.Original.Length != 5 || site.Original[0] != 232)
		{
			return false;
		}
		checked
		{
			ulong num;
			if (gameAddresses != null)
			{
				if (!gameAddresses.TryGet(13973504u, out ResolvedAddress address))
				{
					return false;
				}
				num = address.Address;
			}
			else
			{
				if (!_binding.AllowLegacyAddressMap)
				{
					return false;
				}
				num = _binding.ModuleBase + 13973504;
			}
			if (site.Address != num + 24)
			{
				return false;
			}
			long num2 = (long)site.Address + 5 + BinaryPrimitives.ReadInt32LittleEndian(site.Original.AsSpan(1));
			if (num2 < 0 || num2 != unchecked((long)site.Target))
			{
				return false;
			}
			if (gameAddresses != null && (site.Target < gameAddresses.ModuleBase || site.Target >= gameAddresses.ModuleBase + gameAddresses.ModuleSize))
			{
				return false;
			}
			byte[] array = Convert.FromHexString("4883EC38488B4424684889442428488B4424604889442420");
			byte[] array2 = Convert.FromHexString("48895C241048896C24184889742420");
			try
			{
				byte[] array3 = _memory.ReadExact(num, array.Length);
				byte[] array4 = _memory.ReadExact(site.Address, site.Original.Length);
				byte[] array5 = _memory.ReadExact(site.Target, array2.Length);
				return ((ReadOnlySpan<byte>)array3.AsSpan()).SequenceEqual((ReadOnlySpan<byte>)array) && ((ReadOnlySpan<byte>)array4.AsSpan()).SequenceEqual((ReadOnlySpan<byte>)site.Original) && ((ReadOnlySpan<byte>)array5.AsSpan()).SequenceEqual((ReadOnlySpan<byte>)array2);
			}
			catch (IOException)
			{
				return false;
			}
		}
	}

	private byte[] BuildTraceEntry(NativeDefenseSite site, ulong function, ulong remote, ulong returnAddress)
	{
		byte[] array = Enumerable.Repeat((byte)144, 256 + site.Original.Length + 14).ToArray();
		AbsoluteJump(array, 0, function);
		site.Original.CopyTo(array, 256);
		AbsoluteJump(array, 256 + site.Original.Length, returnAddress);
		int num = site.Kind switch
		{
			NativeDefenseSiteKind.TracePrefilter => 55320, 
			NativeDefenseSiteKind.TraceBinding => 55328, 
			NativeDefenseSiteKind.TraceClock => 55336, 
			NativeDefenseSiteKind.Transition => 298512, 
			NativeDefenseSiteKind.ScriptStop => 299608, 
			NativeDefenseSiteKind.WaveAppend => 380032, 
			_ => throw new ArgumentOutOfRangeException("site"), 
		};
		_memory.WriteExact(_state + (uint)num, BitConverter.GetBytes(remote + 256));
		if (site.Kind == NativeDefenseSiteKind.WaveAppend)
		{
			RemoteNativeModule module = _module;
			if (module == null || module.Address == 0L)
			{
				throw new InvalidOperationException("9B8660 fallback module is unavailable");
			}
			ulong address = _module.Export("NativeWaveAppendFallback");
			if (U64(_memory.ReadExact(address, 8), 0) != 0L)
			{
				throw new IOException("9B8660 fallback slot is already owned");
			}
			_waveAppendFallback = remote + 256;
			_memory.WriteExact(address, BitConverter.GetBytes(_waveAppendFallback));
			_waveAppendFallbackOwned = true;
		}
		return array;
		static void AbsoluteJump(byte[] target, int offset, ulong destination)
		{
			target[offset] = byte.MaxValue;
			target[offset + 1] = 37;
			Array.Clear(target, offset + 2, 4);
			BinaryPrimitives.WriteUInt64LittleEndian(target.AsSpan(offset + 6), destination);
		}
	}

	private static NativeEvadeExecutionStatus? ReadEvadeExecution(byte[] b)
	{
		ulong num = U64(b, 50128);
		if (num == 0L)
		{
			return null;
		}
		List<NativeEvadeExecutionEvent> list = new List<NativeEvadeExecutionEvent>();
		for (int i = 0; i < 32; i++)
		{
			int num2 = 50136 + 152 * i;
			if (U64(b, num2) != 0L)
			{
				float num3 = BitConverter.ToSingle(b, num2 + 112);
				list.Add(new NativeEvadeExecutionEvent(U64(b, num2), U64(b, num2 + 8), U64(b, num2 + 16), U64(b, num2 + 24), U64(b, num2 + 32), U64(b, num2 + 40), U64(b, num2 + 48), U64(b, num2 + 56), U64(b, num2 + 64), U64(b, num2 + 72), U64(b, num2 + 80), U64(b, num2 + 88), U32(b, num2 + 96), U32(b, num2 + 100), U32(b, num2 + 104), U32(b, num2 + 108), float.IsFinite(num3) ? new float?(num3) : ((float?)null), new ulong[4]
				{
					U64(b, num2 + 120),
					U64(b, num2 + 128),
					U64(b, num2 + 136),
					U64(b, num2 + 144)
				}));
			}
		}
		return new NativeEvadeExecutionStatus(num, list.OrderBy((NativeEvadeExecutionEvent e) => e.Sequence).ToArray());
	}

	private static NativeCandidateAuditStatus? ReadCandidateAudit(byte[] b)
	{
		if (U64(b, 44200) == 0L)
		{
			return null;
		}
		List<NativeCandidateAuditEvent> list = new List<NativeCandidateAuditEvent>();
		for (int i = 0; i < 32; i++)
		{
			int num = 44240 + 128 * i;
			if (U64(b, num) != 0L)
			{
				list.Add(new NativeCandidateAuditEvent(U64(b, num), U64(b, num + 8), U64(b, num + 16), U64(b, num + 24), U64(b, num + 32), U64(b, num + 40), U64(b, num + 48), U64(b, num + 56), U64(b, num + 64), U64(b, num + 72), U64(b, num + 80), U64(b, num + 88), U32(b, num + 96), U32(b, num + 100), U32(b, num + 104), U32(b, num + 108), U32(b, num + 112), BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(num + 116)), BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(num + 118)), BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(num + 120)), b[num + 122], b[num + 123], U32(b, num + 124)));
			}
		}
		return new NativeCandidateAuditStatus(U64(b, 44208), U64(b, 44216), U64(b, 44224), list.OrderBy((NativeCandidateAuditEvent e) => e.Sequence).ToArray());
	}

	private static byte[] BuildThunk(NativeDefenseSiteKind kind, ulong state, ulong function)
	{
		if (((uint)(kind - 39) <= 1u || (uint)(kind - 43) <= 1u) ? true : false)
		{
			List<byte> list = new List<byte>();
			list.Add(byte.MaxValue);
			list.Add(37);
			list.Add(0);
			list.Add(0);
			list.Add(0);
			list.Add(0);
			list.AddRange(BitConverter.GetBytes(function));
			return list.ToArray();
		}
		List<byte> list2 = new List<byte>();
		bool flag;
		switch (kind)
		{
		case NativeDefenseSiteKind.TimedWaveEnqueue:
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[5] { 73, 137, 216, 72, 184 }));
			list2.AddRange(BitConverter.GetBytes(function));
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[2] { 255, 224 }));
			return list2.ToArray();
		case NativeDefenseSiteKind.MotionCommit:
		case NativeDefenseSiteKind.MotionProduce:
		case NativeDefenseSiteKind.MotionResolve:
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[3] { 73, 137, 249 }));
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[2] { 72, 184 }));
			list2.AddRange(BitConverter.GetBytes(function));
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[2] { 255, 224 }));
			return list2.ToArray();
		}
		switch (kind)
		{
		case NativeDefenseSiteKind.CandidateGate:
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[9] { 101, 76, 139, 12, 37, 72, 0, 0, 0 }));
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[2] { 72, 184 }));
			list2.AddRange(BitConverter.GetBytes(function));
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[2] { 255, 224 }));
			return list2.ToArray();
		case NativeDefenseSiteKind.BlueCueBegin:
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[5] { 73, 137, 241, 72, 184 }));
			list2.AddRange(BitConverter.GetBytes(function));
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[2] { 255, 224 }));
			return list2.ToArray();
		case NativeDefenseSiteKind.Evade:
		case NativeDefenseSiteKind.EvadeConcussion:
		case NativeDefenseSiteKind.EvadeArrow:
		case NativeDefenseSiteKind.EvadeBeam:
		case NativeDefenseSiteKind.ContactPass:
		case NativeDefenseSiteKind.DefenseCommit:
		case NativeDefenseSiteKind.DefenseCollect:
		case NativeDefenseSiteKind.DefenseWindow:
		case NativeDefenseSiteKind.WaveBirth:
		case NativeDefenseSiteKind.BlueCueEnd:
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[2] { 72, 184 }));
			list2.AddRange(BitConverter.GetBytes(function));
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[2] { 255, 224 }));
			return list2.ToArray();
		}
		if (kind == NativeDefenseSiteKind.CollisionTiming)
		{
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[4] { 72, 131, 236, 72 }));
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[8] { 72, 139, 132, 36, 112, 0, 0, 0 }));
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[5] { 72, 137, 68, 36, 32 }));
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[5] { 72, 137, 124, 36, 40 }));
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[5] { 72, 137, 116, 36, 48 }));
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[6] { 243, 15, 17, 116, 36, 56 }));
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[2] { 72, 184 }));
			list2.AddRange(BitConverter.GetBytes(function));
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[7] { 255, 208, 72, 131, 196, 72, 195 }));
			return list2.ToArray();
		}
		if (kind == NativeDefenseSiteKind.Bind)
		{
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[7] { 76, 139, 128, 128, 0, 0, 0 }));
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[9] { 101, 76, 139, 12, 37, 72, 0, 0, 0 }));
		}
		else if ((kind == NativeDefenseSiteKind.ActionUpdate || kind == NativeDefenseSiteKind.GlobalInput) ? true : false)
		{
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[9] { 101, 76, 139, 4, 37, 72, 0, 0, 0 }));
		}
		else if (kind == NativeDefenseSiteKind.Window)
		{
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[6] { 73, 137, 241, 73, 137, 208 }));
		}
		else if (kind == NativeDefenseSiteKind.Report)
		{
			list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[6] { 77, 137, 193, 73, 137, 208 }));
		}
		else
		{
			switch (kind)
			{
			case NativeDefenseSiteKind.Result:
			case NativeDefenseSiteKind.Protection:
			case NativeDefenseSiteKind.PrepareThreats:
			case NativeDefenseSiteKind.ParryReaction:
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[3] { 73, 137, 208 }));
			}
			else if ((uint)(kind - 8) <= 1u)
			{
				list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[6] { 15, 40, 218, 15, 40, 209 }));
			}
			else if (kind == NativeDefenseSiteKind.MotionUpdate)
			{
				list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[6] { 77, 137, 193, 15, 40, 209 }));
			}
		}
		list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[5] { 72, 137, 202, 72, 185 }));
		list2.AddRange(BitConverter.GetBytes(state));
		list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[2] { 72, 184 }));
		list2.AddRange(BitConverter.GetBytes(function));
		list2.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[2] { 255, 224 }));
		return list2.ToArray();
	}

	private static uint ArrowSamplerSiteReference(NativeDefenseSite site, NativeDefenseBinding binding)
	{
		ResolvedGameAddresses gameAddresses = binding.GameAddresses;
		if (gameAddresses != null)
		{
			uint? siteReferenceRva = site.SiteReferenceRva;
			if (siteReferenceRva.HasValue)
			{
				uint valueOrDefault = siteReferenceRva.GetValueOrDefault();
				if (gameAddresses.TryGet(valueOrDefault, out ResolvedAddress address) && address.Address == site.Address)
				{
					return valueOrDefault;
				}
			}
			throw new InvalidOperationException("Arrow sampler site lost its resolved reference-RVA identity");
		}
		if (!binding.AllowLegacyAddressMap)
		{
			throw new InvalidOperationException("生产Arrow sampler site缺少resolved reference-RVA身份");
		}
		return site.SiteReferenceRva ?? checked((uint)(site.Address - binding.ModuleBase));
	}

	private static byte[] BuildArrowSamplerThunk(NativeDefenseSiteKind kind, ulong state, ulong function, uint siteRva)
	{
		if ((uint)(kind - 36) > 2u)
		{
			throw new ArgumentOutOfRangeException("kind");
		}
		List<byte> list = new List<byte>();
		if ((kind == NativeDefenseSiteKind.ArrowContact || kind == NativeDefenseSiteKind.ArrowConsume) ? true : false)
		{
			list.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[3] { 73, 137, 209 }));
		}
		list.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[3] { 73, 137, 200 }));
		list.Add(186);
		list.AddRange(BitConverter.GetBytes(siteRva));
		list.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[2] { 72, 185 }));
		list.AddRange(BitConverter.GetBytes(state));
		list.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[2] { 72, 184 }));
		list.AddRange(BitConverter.GetBytes(function));
		list.AddRange(new _003C_003Ez__ReadOnlyArray<byte>(new byte[2] { 255, 224 }));
		return list.ToArray();
	}

	private static ulong U64(byte[] b, int offset)
	{
		return BinaryPrimitives.ReadUInt64LittleEndian(b.AsSpan(offset));
	}

	private static uint U32(byte[] b, int offset)
	{
		return BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(offset));
	}

	private static float F32(byte[] b, int offset)
	{
		return BitConverter.UInt32BitsToSingle(U32(b, offset));
	}

	private static void Write64(byte[] b, int offset, ulong value)
	{
		BinaryPrimitives.WriteUInt64LittleEndian(b.AsSpan(offset), value);
	}

	private static void Write32(byte[] b, int offset, uint value)
	{
		BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(offset), value);
	}

	public void Dispose()
	{
		if (!_disposed)
		{
			if (IsInstalled || _state != 0L || _patches.Count != 0)
			{
				Detach();
			}
			_disposed = true;
		}
	}

	private void ResetExecutionTraceReader()
	{
		_executionTraceCursor = 0uL;
		_executionTraceLost = 0uL;
		_executionTraceReadErrors = 0uL;
		_executionTraceCaptured = 0uL;
		_executionTraceDropped = 0uL;
	}

	private NativeDefenseCommitStatus ReadDefenseCommit()
	{
		byte[] b = _memory.ReadExact(_state + 258136, 32);
		byte[] b2 = _memory.ReadExact(_state + 262344, 40);
		byte[] b3 = _memory.ReadExact(_state + 259744, 40);
		byte[] b4 = _memory.ReadExact(_state + 262384, 112);
		return new NativeDefenseCommitStatus(U64(b, 0) != 0, U64(b, 8), U64(b, 16), U64(b, 24), U64(b2, 0) != 0, U64(b2, 24), U64(b2, 32), U64(b3, 16), U64(b3, 24), U64(b3, 32), new NativeDefenseWindowStatus(U64(b4, 0) != 0, U64(b4, 80), U64(b4, 88)));
	}

	private NativeQueuedWaveStatus ReadQueuedWave()
	{
		byte[] array = _memory.ReadExact(_state + 262512, 96);
		float num = BitConverter.ToSingle(array, 88);
		return new NativeQueuedWaveStatus(U64(array, 0) != 0, U64(array, 48), U64(array, 56), U64(array, 64), U64(array, 72), U64(array, 80), float.IsFinite(num) ? new float?(num) : ((float?)null));
	}

	private NativeExecutionTraceStatus? ReadExecutionTrace()
	{
		if (!_binding.TraceNativeExecution || _state == 0L || !_memory.IsAlive)
		{
			return null;
		}
		List<NativeExecutionTraceEvent> list = new List<NativeExecutionTraceEvent>();
		try
		{
			byte[] b = _memory.ReadExact(_state + 55320, 64);
			ulong num = U64(b, 24);
			ulong num2 = U64(b, 32);
			_executionTraceCaptured = num;
			_executionTraceDropped = num2;
			if (num < _executionTraceCursor)
			{
				_executionTraceCursor = 0uL;
				_executionTraceLost = 0uL;
			}
			ulong num3 = ((num > _executionTraceCursor) ? (num - _executionTraceCursor) : 0);
			if (num3 > 512)
			{
				_executionTraceLost += num3 - 512;
				_executionTraceCursor = num - 512;
				num3 = 512uL;
			}
			list.Capacity = (int)num3;
			for (int i = 0; i < (int)num3; i++)
			{
				ulong num4 = _executionTraceCursor + 1;
				ulong num5 = (num4 - 1) % 512;
				ulong address = _state + 55320 + 168 + num5 * 336;
				byte[] b2 = _memory.ReadExact(address, 336);
				if (U64(b2, 0) != num4 || U64(_memory.ReadExact(address, 8), 0) != num4)
				{
					break;
				}
				list.Add(DecodeExecutionTraceEvent(b2));
				_executionTraceCursor = num4;
			}
			return new NativeExecutionTraceStatus(num, _executionTraceCursor, num2, _executionTraceLost, _executionTraceReadErrors, list);
		}
		catch (Exception ex) when (((ex is IOException || ex is Win32Exception) ? 1 : 0) != 0)
		{
			_executionTraceReadErrors++;
			return new NativeExecutionTraceStatus(_executionTraceCaptured, _executionTraceCursor, _executionTraceDropped, _executionTraceLost, _executionTraceReadErrors, list);
		}
	}

	private static NativeExecutionTraceEvent DecodeExecutionTraceEvent(byte[] b)
	{
		NativeExecutionTraceEventHeader nativeExecutionTraceEventHeader = new NativeExecutionTraceEventHeader(U64(b, 0), U64(b, 8), U64(b, 16), U64(b, 24), U64(b, 32), U64(b, 40), U64(b, 48), U64(b, 56), U64(b, 64), U32(b, 72), U32(b, 76), U32(b, 80));
		int num = 88;
		object obj;
		switch (nativeExecutionTraceEventHeader.Kind)
		{
		case 1u:
		case 2u:
			obj = Scope(b, num);
			break;
		case 3u:
		case 4u:
			obj = Branch(b, num);
			break;
		case 5u:
			obj = Binding(b, num);
			break;
		case 6u:
			obj = Clock(b, num);
			break;
		case 7u:
			obj = Motion(b, num);
			break;
		case 8u:
			obj = EvadeTiming(b, num);
			break;
		case 9u:
			obj = HitResult(b, num);
			break;
		case 10u:
			obj = new NativeExecutionTraceDefenseCommitData(U64(b, num), U64(b, num + 8), U64(b, num + 16), U64(b, num + 24), F(b, num + 32), F(b, num + 36), F(b, num + 40), F(b, num + 44), U32(b, num + 48), U32(b, num + 52), U32(b, num + 56), U32(b, num + 60));
			break;
		case 11u:
			obj = new NativeExecutionTraceDefenseWindowData(U64(b, num), U64(b, num + 8), U64(b, num + 16), U64(b, num + 24), F(b, num + 32), F(b, num + 36), F(b, num + 40), F(b, num + 44), F(b, num + 48), F(b, num + 52), F(b, num + 56), F(b, num + 60), U32(b, num + 64), U32(b, num + 68), nativeExecutionTraceEventHeader.Flags);
			break;
		case 12u:
			obj = BlueCounter(b, num);
			break;
		case 13u:
			obj = ContactState(b, num, nativeExecutionTraceEventHeader.Token);
			break;
		case 14u:
			obj = EvadeIntentCandidate(b, num, nativeExecutionTraceEventHeader.Flags);
			break;
		case 15u:
			obj = HitSelectionReceipt(b, num);
			break;
		case 16u:
			obj = HitSourceSnapshot(b, num);
			break;
		default:
			obj = new
			{
				Bytes = Convert.ToHexString(b.AsSpan(num, 248))
			};
			break;
		}
		object data = obj;
		return new NativeExecutionTraceEvent(nativeExecutionTraceEventHeader, data);
	}

	private static NativeExecutionTraceBlueCounterData BlueCounter(byte[] b, int p)
	{
		uint num = U32(b, p + 160);
		uint quality = U32(b, p + 164);
		return new NativeExecutionTraceBlueCounterData(num, quality, Value(0, 32768u), Value(8, 65536u), Value(16, 16u), Value(24, 32u), Value(32, 64u), Value(40, 128u), Value(48, 256u), Value(56, 512u), Value(64, 512u), Value(72, 1024u), Value(80, 2048u), Value(88, 4096u), Vector(96, 1u), Vector(112, 2u), Vector(128, 4u), Vector(144, 8u), (num == 2 && (quality & 0x40) != 0) ? new uint?(U32(b, p + 168)) : ((uint?)null), (num == 2 && (quality & 0x40) != 0) ? new uint?(U32(b, p + 172)) : ((uint?)null), (num == 2) ? new uint?(U32(b, p + 176)) : ((uint?)null), ((quality & 0x2000) != 0) ? new bool?(U32(b, p + 180) != 0) : ((bool?)null), (num == 1 && (quality & 0x4000) != 0 && U32(b, p + 184) <= 1) ? new bool?(U32(b, p + 184) != 0) : ((bool?)null), ((quality & 0x200) != 0) ? new uint?(U32(b, p + 188)) : ((uint?)null), ((quality & 0x20000) != 0) ? new uint?(U32(b, p + 192)) : ((uint?)null));
		ulong? Value(int offset, uint bit)
		{
			if ((quality & bit) == 0)
			{
				return null;
			}
			return U64(b, p + offset);
		}
		float?[] Vector(int offset, uint bit)
		{
			if ((quality & bit) == 0)
			{
				return new float?[4];
			}
			return V(b, p + offset);
		}
	}

	private static NativeExecutionTraceContactStateData ContactState(byte[] b, int p, ulong headerToken)
	{
		uint quality = U32(b, p + 216);
		ulong[] pending = (((quality & 0x40) == 0) ? null : new ulong[3]
		{
			U64(b, p + 64),
			U64(b, p + 72),
			U64(b, p + 80)
		});
		IReadOnlyList<ulong?> moveClockRaw = (((quality & 0x80) != 0) ? (from i in Enumerable.Range(0, 4)
			select ((U32(b, p + 224) & (uint)(1 << i)) == 0) ? ((ulong?)null) : new ulong?(U64(b, p + 88 + i * 8))).ToArray() : null);
		IReadOnlyList<ulong?> registeredSlotPointers = (((quality & 0x100) != 0) ? Enumerable.Range(0, 8).Select((Func<int, ulong?>)((int i) => U64(b, p + 120 + i * 8))).ToArray() : null);
		IReadOnlyList<byte?> registeredSlotTypes = (((quality & 0x100) != 0) ? (from i in Enumerable.Range(0, 8)
			select ((U32(b, p + 220) & (uint)(1 << i)) == 0 || U64(b, p + 120 + i * 8) == 0L) ? ((byte?)null) : new byte?(b[p + 184 + i])).ToArray() : null);
		uint num = 31744u;
		bool arrowLinkKnown = (quality & 0x8000) != 0 && (quality & num) == num && headerToken != 0L && U64(b, p + 232) != 0L && U64(b, p + 240) != 0;
		return new NativeExecutionTraceContactStateData(quality, Value(0, 1u), Value(8, 2u), Value(16, 4u), Value(24, 8u), Value(32, 1024u), Value(40, 2048u), Value(48, 4096u), Value(56, 8192u), ((quality & 0x4000) != 0) ? new ulong?(U64(b, p + 232)) : ((ulong?)null), ((quality & 0x8000) != 0) ? new ulong?(U64(b, p + 240)) : ((ulong?)null), pending, moveClockRaw, registeredSlotPointers, registeredSlotTypes, ((quality & 0x200) != 0) ? V(b, p + 192) : new float?[4], ((quality & 0x10) != 0) ? new uint?(U32(b, p + 208)) : ((uint?)null), ((quality & 0x20) != 0) ? new uint?(U32(b, p + 212)) : ((uint?)null), U32(b, p + 220), U32(b, p + 224), U32(b, p + 228), arrowLinkKnown);
		ulong? Value(int offset, uint bit)
		{
			if ((quality & bit) == 0)
			{
				return null;
			}
			return U64(b, p + offset);
		}
	}

	private static NativeExecutionTraceEvadeIntentCandidateData EvadeIntentCandidate(byte[] b, int p, uint headerFlags)
	{
		uint num = U32(b, p + 72);
		bool flag = (num & 1) != 0;
		ulong num2 = U64(b, p + 80);
		uint num3 = U32(b, p + 120);
		return new NativeExecutionTraceEvadeIntentCandidateData(U64(b, p), U64(b, p + 8), U64(b, p + 16), U64(b, p + 24), U64(b, p + 32), F(b, p + 40), F(b, p + 44), flag ? F(b, p + 48) : ((float?)null), flag ? F(b, p + 52) : ((float?)null), F(b, p + 56), F(b, p + 60), U32(b, p + 64), U32(b, p + 68), num, U32(b, p + 76), (num2 != 0L) ? new ulong?(num2) : ((ulong?)null), ((headerFlags & 0x100) != 0) ? "product_execution" : "action_query", ((num3 & 1) != 0) ? new ulong?(U64(b, p + 88)) : ((ulong?)null), ((num3 & 1) != 0) ? new ulong?(U64(b, p + 96)) : ((ulong?)null), ((num3 & 2) != 0) ? new ulong?(U64(b, p + 104)) : ((ulong?)null), ((num3 & 2) != 0) ? new uint?(U32(b, p + 112)) : ((uint?)null), ((num3 & 2) != 0) ? new uint?(U32(b, p + 116)) : ((uint?)null));
	}

	private static NativeExecutionTraceScopeData Scope(byte[] b, int p)
	{
		return new NativeExecutionTraceScopeData(U64(b, p), U64(b, p + 8), U64(b, p + 16), U64(b, p + 24), U64(b, p + 32), U64(b, p + 40), U64(b, p + 48), U32(b, p + 56), U32(b, p + 60), F(b, p + 64), F(b, p + 68), U32(b, p + 72));
	}

	private static NativeExecutionTraceBranchData Branch(byte[] b, int p)
	{
		return new NativeExecutionTraceBranchData(U64(b, p), U64(b, p + 8), U64(b, p + 16), U64(b, p + 24), U64(b, p + 32), U64(b, p + 40), U64(b, p + 48), U64(b, p + 56), U64(b, p + 64), U64(b, p + 72), U64(b, p + 80), U64(b, p + 88), U32(b, p + 96), U32(b, p + 100), U32(b, p + 104), U32(b, p + 108), U32(b, p + 112), U32(b, p + 116), U32(b, p + 120), U32(b, p + 124), U16(b, p + 128), U16(b, p + 130), U16(b, p + 132), b[p + 134], b[p + 135], F(b, p + 136), F(b, p + 140), F(b, p + 144), F(b, p + 148), F(b, p + 152), F(b, p + 156), U64(b, p + 160), U64(b, p + 168), F(b, p + 176), U32(b, p + 180));
	}

	private static NativeExecutionTraceBindingData Binding(byte[] b, int p)
	{
		return new NativeExecutionTraceBindingData(U64(b, p), U64(b, p + 8), U64(b, p + 16), U64(b, p + 24), U64(b, p + 32), U64(b, p + 40), U16(b, p + 48), b[p + 50], b[p + 51]);
	}

	private static NativeExecutionTraceClockData Clock(byte[] b, int p)
	{
		return new NativeExecutionTraceClockData(U64(b, p), F(b, p + 8), F(b, p + 12), F(b, p + 16), U32(b, p + 20), U64(b, p + 24), U64(b, p + 32), new _003C_003Ez__ReadOnlyArray<ulong>(new ulong[4]
		{
			U64(b, p + 40),
			U64(b, p + 48),
			U64(b, p + 56),
			U64(b, p + 64)
		}));
	}

	private static NativeExecutionTraceMotionData Motion(byte[] b, int p)
	{
		return new NativeExecutionTraceMotionData(U64(b, p), U64(b, p + 8), U64(b, p + 16), U64(b, p + 24), U64(b, p + 32), U64(b, p + 40), U32(b, p + 48), U32(b, p + 52), V(b, p + 56), V(b, p + 72), V(b, p + 88), V(b, p + 104), V(b, p + 120), V(b, p + 136), V(b, p + 152), V(b, p + 168), V(b, p + 184), V(b, p + 200), U64(b, p + 216), U64(b, p + 224), U64(b, p + 232), U64(b, p + 240));
	}

	private static NativeExecutionTraceEvadeTimingData EvadeTiming(byte[] b, int p)
	{
		return new NativeExecutionTraceEvadeTimingData(U64(b, p), U64(b, p + 8), U64(b, p + 16), U64(b, p + 24), F(b, p + 32), F(b, p + 36), F(b, p + 40), F(b, p + 44), F(b, p + 48), F(b, p + 52), F(b, p + 56), F(b, p + 60), F(b, p + 64), U32(b, p + 68), U32(b, p + 72), U32(b, p + 76), U32(b, p + 80), F(b, p + 84));
	}

	private static NativeExecutionTraceHitSelectionReceiptData HitSelectionReceipt(byte[] b, int p)
	{
		uint num = U32(b, p + 64);
		uint num2 = U32(b, p + 68);
		bool flag = (num & 0x100) != 0 && num2 < 8;
		bool flag2 = (num & 0x400) != 0;
		string association = (((num & 0x1000) != 0) ? "unknown_unstable_arguments_slots_or_player_binding" : (((num & 0x80) == 0) ? "current_filter_rejected_all_registered_rules" : (((num & 0x200) != 0) ? "saved_primary_not_registered_type1_current_selector_selected_type1" : "current_selector_selected_non_type1_or_type_unknown")));
		return new NativeExecutionTraceHitSelectionReceiptData(U64(b, p), U64(b, p + 8), U64(b, p + 16), U64(b, p + 24), U64(b, p + 32), U64(b, p + 40), U64(b, p + 48), U64(b, p + 56), num, flag ? new uint?(num2) : ((uint?)null), (b[p + 72] == byte.MaxValue) ? ((byte?)null) : new byte?(b[p + 72]), (b[p + 73] == byte.MaxValue) ? ((byte?)null) : new byte?(b[p + 73]), b[p + 74], ((num & 0x800) != 0) ? F(b, p + 76) : ((float?)null), association, flag2 ? b.AsSpan(p + 80, 160).ToArray() : null, U32(b, p + 240) != 0, U32(b, p + 244))
		{
			RejectedType1Filter = (((num & 0x2000) != 0) ? b.AsSpan(p + 80, 160).ToArray() : null),
			RejectedType1Slot = (((num & 0x2000) != 0 && b[p + 74] != 0 && (b[p + 74] & (b[p + 74] - 1)) == 0) ? new byte?((byte)BitOperations.TrailingZeroCount((uint)b[p + 74])) : ((byte?)null)),
			RejectedType1DamageMultiplier = (((num & 0x2000) != 0) ? F(b, p + 76) : ((float?)null))
		};
	}

	private static NativeExecutionTraceHitSourceSnapshotData HitSourceSnapshot(byte[] b, int p)
	{
		uint num = U32(b, p + 240);
		uint num2 = U32(b, p + 168);
		uint sharedMatchCount = U32(b, p + 188);
		string association = (((num & 8) != 0 || (num & 0x10) != 0) ? "ambiguous_same_owner_collision_candidate" : (((num & 2) != 0) ? "unique_same_owner_collision_candidate_not_actual_arrow_link" : ((num2 == 0) ? "no_same_owner_collision_ranged_candidate" : "unknown_ranged_candidate_identity")));
		return new NativeExecutionTraceHitSourceSnapshotData(U64(b, p), U64(b, p + 8), U64(b, p + 16), U64(b, p + 24), U64(b, p + 32), U64(b, p + 40), U64(b, p + 48), U64(b, p + 56), U64(b, p + 64), U64(b, p + 72), U64(b, p + 80), U64(b, p + 88), U64(b, p + 96), U64(b, p + 104), U64(b, p + 112), U64(b, p + 120), U64(b, p + 128), U64(b, p + 136), U64(b, p + 144), U64(b, p + 152), U64(b, p + 160), num2, ((num & 2) != 0 && U32(b, p + 172) < 64) ? new uint?(U32(b, p + 172)) : ((uint?)null), U32(b, p + 176), U32(b, p + 180), U32(b, p + 184), sharedMatchCount, ((num & 4) != 0 && U32(b, p + 192) < 64) ? new uint?(U32(b, p + 192)) : ((uint?)null), U32(b, p + 196), ((num & 0x200) != 0) ? new uint?(U32(b, p + 196)) : ((uint?)null), U32(b, p + 200), U32(b, p + 204), U32(b, p + 208), U32(b, p + 212), U32(b, p + 216), U32(b, p + 220), U32(b, p + 224), U32(b, p + 228), U32(b, p + 232), U32(b, p + 236), num, U32(b, p + 244), association);
	}

	private static NativeExecutionTraceHitResultData HitResult(byte[] b, int p)
	{
		uint num = U32(b, p + 68);
		bool flag = (num & 0x8000000) != 0;
		uint? num2 = (flag ? new uint?(U32(b, p + 164)) : ((uint?)null));
		uint? primaryModifierSlotIndex = ((flag && num2 == 1 && U32(b, p + 160) < 8) ? new uint?(U32(b, p + 160)) : ((uint?)null));
		uint num3 = U32(b, p + 180);
		NativeStatusPayload statusPayload = null;
		if ((num3 & 1) != 0)
		{
			uint num4 = Math.Min(U32(b, p + 176), 4u);
			List<NativeStatusPayloadEntry> list = new List<NativeStatusPayloadEntry>((int)num4);
			for (int i = 0; i < num4; i++)
			{
				int num5 = p + 184 + i * 16;
				byte b2 = b[num5 + 15];
				list.Add(new NativeStatusPayloadEntry(U64(b, num5), ((b2 & 1) != 0) ? F(b, num5 + 8) : ((float?)null), b[num5 + 12], b[num5 + 13], b[num5 + 14], b2));
			}
			statusPayload = new NativeStatusPayload(U32(b, p + 168), U32(b, p + 172), U32(b, p + 176), num3, list);
		}
		return new NativeExecutionTraceHitResultData(U64(b, p), U64(b, p + 8), U64(b, p + 16), U64(b, p + 24), U64(b, p + 32), U32(b, p + 40), U32(b, p + 44), U32(b, p + 48), U32(b, p + 52), U32(b, p + 56), U32(b, p + 60), F(b, p + 64), (from num6 in Enumerable.Range(0, (int)Math.Min(U32(b, p + 60), 8u))
			select U64(b, p + 72 + 8 * num6)).ToArray(), HitModifier(num), ((num & 0x20000000) != 0) ? new ulong?(U64(b, p + 136)) : ((ulong?)null), ((num & 0x10000000) != 0) ? new ulong?(U64(b, p + 144)) : ((ulong?)null), flag ? new ulong?(U64(b, p + 152)) : ((ulong?)null), primaryModifierSlotIndex, num2, statusPayload);
	}

	private static NativeHitModifierSnapshot? HitModifier(uint word)
	{
		if ((word & 0x80000000u) != 0)
		{
			return new NativeHitModifierSnapshot((word & 0x1000000) != 0, ((word & 0x40000000) != 0) ? new byte?((byte)word) : ((byte?)null), (word >> 8) & 0xFF, (word >> 16) & 0xFF);
		}
		return null;
	}

	private static ushort U16(byte[] b, int p)
	{
		return BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(p, 2));
	}

	private static float? F(byte[] b, int p)
	{
		float num = BitConverter.Int32BitsToSingle((int)U32(b, p));
		if (!float.IsFinite(num))
		{
			return null;
		}
		return num;
	}

	private static float?[] V(byte[] b, int p)
	{
		return new float?[4]
		{
			F(b, p),
			F(b, p + 4),
			F(b, p + 8),
			F(b, p + 12)
		};
	}
}
