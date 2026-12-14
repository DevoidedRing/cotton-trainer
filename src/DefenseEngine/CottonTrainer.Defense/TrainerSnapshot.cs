using System.Runtime.CompilerServices;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense;

public sealed record TrainerSnapshot(bool Connected, bool Ready, int ProcessId, string Status, string GameVersion, string Player, string ActiveMove, string LastAction, bool AutomaticDefense, bool HooksInstalled = false, bool AutomaticBlock = false, bool AutomaticDodge = false, bool AutomaticShieldStrike = false, bool EarlyNoEvadeRollExperiment = false, bool ForceNoEvadeCoverage = false, bool EarlyNoEvadeRollStateUnknown = false, long NativeEvents = 0L, ConvenienceSettings? Convenience = null, bool Faulted = false, NativeDefenseStatus? NativeDefense = null, DefenseActivationStatus? DefenseActivation = null, bool ForceParryCoverage = false)
{
	public bool CanEnableFeatures
	{
		get
		{
			if (Connected && HooksInstalled)
			{
				return !Faulted;
			}
			return false;
		}
	}

	public string ConnectionLabel
	{
		get
		{
			if (!Faulted)
			{
				if (!Connected)
				{
					return "未连接";
				}
				return "已连接";
			}
			return "连接异常";
		}
	}

	public static TrainerSnapshot Disconnected { get; } = new TrainerSnapshot(Connected: false, Ready: false, 0, "未连接游戏", "等待 God of War Ragnarok", "—", "—", "尚未请求动作", AutomaticDefense: false, HooksInstalled: false, AutomaticBlock: false, AutomaticDodge: false, AutomaticShieldStrike: false, EarlyNoEvadeRollExperiment: false, ForceNoEvadeCoverage: false, EarlyNoEvadeRollStateUnknown: false, 0L);

	public TrainerSnapshot AsFaulted(string status)
	{
		return this with
		{
			Faulted = true,
			Ready = false,
			AutomaticDefense = false,
			AutomaticBlock = false,
			AutomaticDodge = false,
			AutomaticShieldStrike = false,
			EarlyNoEvadeRollExperiment = false,
			ForceNoEvadeCoverage = false,
			ForceParryCoverage = false,
			Status = status
		};
	}

	[CompilerGenerated]
	private TrainerSnapshot(TrainerSnapshot original)
	{
		Connected = original.Connected;
		Ready = original.Ready;
		ProcessId = original.ProcessId;
		Status = original.Status;
		GameVersion = original.GameVersion;
		Player = original.Player;
		ActiveMove = original.ActiveMove;
		LastAction = original.LastAction;
		AutomaticDefense = original.AutomaticDefense;
		HooksInstalled = original.HooksInstalled;
		AutomaticBlock = original.AutomaticBlock;
		AutomaticDodge = original.AutomaticDodge;
		AutomaticShieldStrike = original.AutomaticShieldStrike;
		EarlyNoEvadeRollExperiment = original.EarlyNoEvadeRollExperiment;
		ForceNoEvadeCoverage = original.ForceNoEvadeCoverage;
		EarlyNoEvadeRollStateUnknown = original.EarlyNoEvadeRollStateUnknown;
		NativeEvents = original.NativeEvents;
		Convenience = original.Convenience;
		Faulted = original.Faulted;
		NativeDefense = original.NativeDefense;
		DefenseActivation = original.DefenseActivation;
		ForceParryCoverage = original.ForceParryCoverage;
	}
}
