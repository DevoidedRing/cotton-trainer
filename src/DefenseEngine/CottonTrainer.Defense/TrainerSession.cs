using System;
using System.Threading;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense;

internal sealed class TrainerSession : IDisposable, ITrainerDiagnosticSource
{
	internal int ProcessId { get; }

	internal DateTime StartTime { get; }

	internal string ExecutablePath { get; }

	internal ulong ModuleBase { get; }

	internal ResolvedGameAddresses Addresses { get; }

	internal NativeDefenseBinding Binding { get; }

	internal WindowsHookMemory Memory { get; }

	internal GameStateReader Reader { get; }

	internal NativeDefenseHook Hooks { get; }

	internal ConvenienceFeatures Features { get; }

	internal CancellationTokenSource Cancellation { get; } = new CancellationTokenSource();

	internal TrainerSession(int processId, DateTime start, string path, ResolvedGameAddresses addresses, WindowsHookMemory memory)
	{
		ProcessId = processId;
		StartTime = start;
		ExecutablePath = path;
		Addresses = addresses;
		ModuleBase = addresses.ModuleBase;
		Memory = memory;
		Reader = new GameStateReader(memory, addresses);
		Binding = GameBuildProfile.NativeDefenseBinding(addresses, memory, includeArrowSampler: true, includeShieldLeafObserver: true, includeHitSelectorHook: true);
		Hooks = new NativeDefenseHook(memory, Binding);
		Features = new ConvenienceFeatures(memory, addresses, Hooks.QteFunction);
	}

	NativeScanPerformanceStatus? ITrainerDiagnosticSource.ReadScanPerformance()
	{
		return Hooks.ReadScanPerformance();
	}

	NativeForceParryCoverageStatus? ITrainerDiagnosticSource.ReadForceParryCoverage()
	{
		return Hooks.ReadForceParryCoverage();
	}

	NativeFinalMotionStatus? ITrainerDiagnosticSource.ReadFinalMotion()
	{
		return Hooks.ReadFinalMotion();
	}

	NativeLocomotionHeadingStatus? ITrainerDiagnosticSource.ReadLocomotionHeading()
	{
		return Hooks.ReadLocomotionHeading();
	}

	NativeEvadeIntentStatus? ITrainerDiagnosticSource.ReadEvadeIntentStatus()
	{
		return Hooks.ReadEvadeIntentStatus();
	}

	internal void Restore()
	{
		Features.RestoreAll();
		Hooks.Detach();
	}

	public void Dispose()
	{
		Hooks.Dispose();
		Memory.Dispose();
		Cancellation.Dispose();
	}
}
