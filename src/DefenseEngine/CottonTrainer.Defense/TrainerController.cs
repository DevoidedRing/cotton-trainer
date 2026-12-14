using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CottonTrainer.Defense.Features;
using CottonTrainer.Defense.Hooking;
using CottonTrainer.Defense.Logging;

namespace CottonTrainer.Defense;

public sealed class TrainerController : IDisposable
{
	private readonly object _sync = new object();

	private readonly SemaphoreSlim _lifecycle = new SemaphoreSlim(1, 1);

	private readonly TrainerControllerOptions _options;

	private readonly TrainerSessionLog? _log;

	private readonly ProductLogQuota? _productQuota;

	private TrainerSettings _settings;

	private TrainerSnapshot _snapshot = TrainerSnapshot.Disconnected;

	private TrainerSession? _session;

	private Task _pollTask = Task.CompletedTask;

	private int _featureMask;

	private bool _disposed;

	public TrainerSnapshot Snapshot
	{
		get
		{
			lock (_sync)
			{
				return _snapshot;
			}
		}
	}

	public TrainerSettings Settings
	{
		get
		{
			lock (_sync)
			{
				return _settings.Clone();
			}
		}
	}

	public ConvenienceSettings Convenience => Snapshot.Convenience ?? new ConvenienceSettings();

	public bool ForceNoEvadeCoverage => (Volatile.Read(in _featureMask) & 0x10) != 0;

	public bool ForceParryCoverage => (Volatile.Read(in _featureMask) & 0x20) != 0;

	public TrainerLogInfo LogInfo => new TrainerLogInfo(_log?.UserLogPath, _log?.ResearchLogPath, _log?.LastError);

	public event EventHandler<TrainerSnapshot>? SnapshotChanged;

	public event EventHandler<string>? Log;

	public NativeEscapeControllerStatus? ReadEscapeControllerDiagnostic()
	{
		_lifecycle.Wait();
		try
		{
			TrainerSession session;
			lock (_sync)
			{
				session = _session;
			}
			return (session == null || session.Cancellation.IsCancellationRequested) ? null : session.Hooks.ReadEscapeControllerStatus();
		}
		finally
		{
			_lifecycle.Release();
		}
	}

	public NativeScanPerformanceStatus? ReadScanPerformanceDiagnostic()
	{
		_lifecycle.Wait();
		try
		{
			TrainerSession session;
			lock (_sync)
			{
				session = _session;
			}
			return (session == null || session.Cancellation.IsCancellationRequested) ? null : session.Hooks.ReadScanPerformance();
		}
		finally
		{
			_lifecycle.Release();
		}
	}

	public NativeForceParryCoverageStatus? ReadForceParryCoverageDiagnostic()
	{
		_lifecycle.Wait();
		try
		{
			TrainerSession session;
			lock (_sync)
			{
				session = _session;
			}
			return (session == null || session.Cancellation.IsCancellationRequested) ? null : session.Hooks.ReadForceParryCoverage();
		}
		finally
		{
			_lifecycle.Release();
		}
	}

	public TrainerController(TrainerControllerOptions? options = null)
	{
		_options = options ?? new TrainerControllerOptions();
		if (_options.LoggingPolicy == TrainerLoggingPolicy.Product)
		{
			_options = _options with
			{
				UserLogDirectory = (_options.UserLogDirectory ?? TrainerLogPaths.ProductUserLogDirectory),
				ResearchLogDirectory = (_options.ResearchLogDirectory ?? TrainerLogPaths.ProductResearchLogDirectory)
			};
			_productQuota = ProductLogQuota.ForRoots(_options.ResearchLogDirectory, _options.UserLogDirectory);
		}
		_log = (_options.EnableLogging ? new TrainerSessionLog(_productQuota, _options.ClientName, _options.UserLogDirectory, _options.ResearchLogDirectory, 8388608, 8, _options.LoggingPolicy) : null);
		_settings = (_options.PersistSettings ? TrainerStorage.Load(_options.SettingsPath) : new TrainerSettings());
		RecordEvent("controller_started", new
		{
			settings = _settings,
			persistSettings = _options.PersistSettings
		});
	}

	public void RecordEvent(string kind, object payload)
	{
		_log?.Event(kind, payload);
	}

	internal static bool ShouldLogDefenseDecision(NativeDefenseStatus current, NativeDefenseStatus previous, long nowMilliseconds, long lastEmissionMilliseconds)
	{
		NativeDodgeStatus dodge = current.Dodge;
		if ((object)dodge == null)
		{
			return false;
		}
		NativeDodgeStatus dodge2 = previous.Dodge;
		if ((object)dodge2 == null || !dodge.Threats.SequenceEqual(dodge2.Threats) || current.FeatureMask != previous.FeatureMask || current.Requests != previous.Requests || dodge.BlockRequests != dodge2.BlockRequests || dodge.DodgeRequests != dodge2.DodgeRequests || current.ResultCalls != previous.ResultCalls || current.ParryReports != previous.ParryReports || current.LastResultEpoch != previous.LastResultEpoch || current.LastReportEpoch != previous.LastReportEpoch)
		{
			return true;
		}
		if (dodge.DecisionChanges != dodge2.DecisionChanges)
		{
			if (lastEmissionMilliseconds != 0L)
			{
				return nowMilliseconds - lastEmissionMilliseconds >= 2000;
			}
			return true;
		}
		return false;
	}

	public async Task SetFeatureAsync(TrainerFeatureCommand command)
	{
		ArgumentNullException.ThrowIfNull(command, "command");
		float? value = command.Value;
		if (value.HasValue)
		{
			float valueOrDefault = value.GetValueOrDefault();
			FeatureValueRules.Validate(command.Id, valueOrDefault);
		}
		switch (command.Id)
		{
		case TrainerFeatureId.AutoBlock:
			SetFeatureEnabled(DefenseAction.Block, command.Enabled);
			return;
		case TrainerFeatureId.AutoDodge:
			SetFeatureEnabled(DefenseAction.Dodge, command.Enabled);
			return;
		case TrainerFeatureId.ShieldStrike:
			SetFeatureEnabled(DefenseAction.ShieldStrike, command.Enabled);
			return;
		case TrainerFeatureId.ForceParry:
			SetForceParryCoverage(command.Enabled);
			return;
		case TrainerFeatureId.ForceEvade:
			SetForceNoEvadeCoverage(command.Enabled);
			return;
		case TrainerFeatureId.EarlyRoll:
			SetEarlyNoEvadeRollExperimentEnabled(command.Enabled);
			return;
		}
		await _lifecycle.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			ObjectDisposedException.ThrowIf(_disposed, this);
			TrainerSession session;
			lock (_sync)
			{
				session = _session;
			}
			if (session == null || session.Cancellation.IsCancellationRequested || !session.Memory.IsAlive)
			{
				throw new InvalidOperationException("游戏未连接");
			}
			ConvenienceSettings state = session.Features.State;
			ConvenienceSettings next = command.Id switch
			{
				TrainerFeatureId.FreezeHealth => state with
				{
					FreezeHealth = command.Enabled
				}, 
				TrainerFeatureId.Speed => state with
				{
					SpeedEnabled = command.Enabled,
					SpeedMultiplier = (command.Value ?? state.SpeedMultiplier)
				}, 
				TrainerFeatureId.CameraDistance => state with
				{
					CameraDistanceEnabled = command.Enabled,
					CameraDistanceMultiplier = (command.Value ?? state.CameraDistanceMultiplier)
				}, 
				TrainerFeatureId.Fov => state with
				{
					FovEnabled = command.Enabled,
					FovOffsetDegrees = (command.Value ?? state.FovOffsetDegrees)
				}, 
				TrainerFeatureId.AutoQte => state with
				{
					AutoQte = command.Enabled
				}, 
				TrainerFeatureId.AutoExecute => state with
				{
					AutoExecute = command.Enabled
				}, 
				_ => throw new ArgumentOutOfRangeException("command"), 
			};
			try
			{
				await Task.Run(delegate
				{
					session.Features.ApplyFeature(command.Id, next);
				}).ConfigureAwait(continueOnCapturedContext: false);
				RecordEvent("convenience_applied", session.Features.State);
				try
				{
					PersistConvenienceValues(session.Features.State);
				}
				catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
				{
					RecordEvent("convenience_persist_failed", new
					{
						error = ex.ToString(),
						state = session.Features.State
					});
					throw new ConveniencePersistenceException("便利功能已应用，但设置保存失败", ex);
				}
			}
			catch (ConveniencePersistenceException)
			{
				throw;
			}
			catch (Exception ex3)
			{
				RecordEvent("convenience_failed", new
				{
					error = ex3.ToString(),
					state = session.Features.State
				});
				throw;
			}
			finally
			{
				UpdateCurrent((TrainerSnapshot snapshot) => snapshot with
				{
					Convenience = session.Features.State
				});
			}
		}
		finally
		{
			_lifecycle.Release();
		}
	}

	public async Task SetConvenienceAsync(ConvenienceSettings settings)
	{
		ArgumentNullException.ThrowIfNull(settings, "settings");
		settings.Validate();
		await _lifecycle.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			ObjectDisposedException.ThrowIf(_disposed, this);
			TrainerSession session;
			lock (_sync)
			{
				session = _session;
			}
			if (session == null || session.Cancellation.IsCancellationRequested || !session.Memory.IsAlive)
			{
				throw new InvalidOperationException("游戏未连接");
			}
			try
			{
				await Task.Run(delegate
				{
					session.Features.Apply(settings);
				}).ConfigureAwait(continueOnCapturedContext: false);
				WriteLog("锁血 / 变速 / QTE / 自动处决 / FOV / 相机距离设置已应用");
				RecordEvent("convenience_applied", session.Features.State);
				try
				{
					PersistConvenienceValues(settings);
				}
				catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
				{
					RecordEvent("convenience_persist_failed", new
					{
						error = ex.ToString(),
						state = session.Features.State
					});
					WriteLog("便利功能已应用，但设置保存失败：" + ex.Message);
					throw new ConveniencePersistenceException("便利功能已应用，但设置保存失败", ex);
				}
			}
			catch (ConveniencePersistenceException)
			{
				throw;
			}
			catch (Exception ex3)
			{
				RecordEvent("convenience_failed", new
				{
					error = ex3.ToString(),
					state = session.Features.State
				});
				throw;
			}
			finally
			{
				UpdateCurrent((TrainerSnapshot current) => current with
				{
					Convenience = session.Features.State
				});
			}
		}
		finally
		{
			_lifecycle.Release();
		}
	}

	public void PersistConvenienceValues(ConvenienceSettings applied)
	{
		ArgumentNullException.ThrowIfNull(applied, "applied");
		applied.Validate();
		TrainerSettings trainerSettings;
		lock (_sync)
		{
			trainerSettings = _settings.Clone();
			trainerSettings.SpeedMultiplier = applied.SpeedMultiplier;
			trainerSettings.FovOffsetDegrees = applied.FovOffsetDegrees;
			trainerSettings.CameraDistanceMultiplier = applied.CameraDistanceMultiplier;
			trainerSettings.Validate();
			_settings = trainerSettings;
		}
		if (_options.PersistSettings)
		{
			TrainerStorage.Save(trainerSettings, _options.SettingsPath);
		}
	}

	public void ApplySettings(TrainerSettings settings)
	{
		TrainerSettings trainerSettings = settings.Clone();
		trainerSettings.Validate();
		if (_options.PersistSettings)
		{
			TrainerStorage.Save(trainerSettings, _options.SettingsPath);
		}
		lock (_sync)
		{
			_settings = trainerSettings;
		}
		RecordEvent("settings_applied", trainerSettings);
		WriteLog("旧键盘参数已保存；原生 A 路线不读取延迟、保持或冷却参数");
	}

	public async Task ConnectAsync()
	{
		await _lifecycle.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			ObjectDisposedException.ThrowIf(_disposed, this);
			if (_session != null)
			{
				await StopSessionAsync().ConfigureAwait(continueOnCapturedContext: false);
			}
			ulong interruptTime100ns = NativeInterruptClock.Read();
			RecordEvent("clock_preflight", new
			{
				interruptTime100ns = interruptTime100ns,
				provider = "KernelBase.QueryInterruptTime"
			});
			Update(TrainerSnapshot.Disconnected with
			{
				Status = "正在核对构建并安装持续 Hook…"
			});
			TrainerSession session = await Task.Run((Func<TrainerSession>)OpenSession).ConfigureAwait(continueOnCapturedContext: false);
			lock (_sync)
			{
				_session = session;
			}
			await Task.Run((Action)session.Hooks.Install).ConfigureAwait(continueOnCapturedContext: false);
			Volatile.Write(ref _featureMask, 0);
			int count = session.Binding.Sites.Count;
			WriteLog($"已连接 PID {session.ProcessId}，{count} 个原生调用点已挂载");
			RecordEvent("hook_connected", new
			{
				ProcessId = session.ProcessId,
				StartTime = session.StartTime,
				ModuleBase = session.ModuleBase,
				ExecutablePath = session.ExecutablePath,
				build = session.Addresses.BuildLabel
			});
			Update(new TrainerSnapshot(Connected: true, Ready: false, session.ProcessId, "原生 A 已连接，等待玩家输入绑定后可开启普通防御", session.Addresses.BuildLabel, "—", "—", "尚未响应攻击", AutomaticDefense: false, HooksInstalled: true, AutomaticBlock: false, AutomaticDodge: false, AutomaticShieldStrike: false, EarlyNoEvadeRollExperiment: false, ForceNoEvadeCoverage: false, EarlyNoEvadeRollStateUnknown: false, 0L, session.Features.State));
			_pollTask = Task.Run(() => PollAsync(session));
		}
		catch (Exception ex)
		{
			TrainerSession session2;
			lock (_sync)
			{
				session2 = _session;
			}
			Update(TrainerSnapshot.Disconnected with
			{
				Connected = (session2 != null),
				ProcessId = (session2?.ProcessId ?? 0),
				Faulted = true,
				Status = "连接未完成：" + ex.Message + ((session2 == null) ? "" : "；可点击停止再次恢复")
			});
			WriteLog("连接未完成：" + ex.Message);
			RecordEvent("connect_failed", new
			{
				error = ex.ToString(),
				retainedSession = (session2 != null)
			});
			throw;
		}
		finally
		{
			_lifecycle.Release();
		}
	}

	public async Task DisconnectAsync()
	{
		(string, Exception) tuple;
		lock (_sync)
		{
			tuple = RevokeEarlyRollLocked();
		}
		if (tuple.Item2 != null)
		{
			ReportEarlyRollRevokeFailure(tuple.Item2);
		}
		Volatile.Write(ref _featureMask, 0);
		await _lifecycle.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			await StopSessionAsync().ConfigureAwait(continueOnCapturedContext: false);
		}
		finally
		{
			_lifecycle.Release();
		}
	}

	public void SetAutomaticDefense(bool enabled)
	{
		SetFeatureEnabled(DefenseAction.Block, enabled);
	}

	public void SetForceParryCoverage(bool enabled)
	{
		lock (_sync)
		{
			if (enabled && (_session == null || !_snapshot.CanEnableFeatures || _session.Cancellation.IsCancellationRequested || (_featureMask & 1) == 0))
			{
				throw new InvalidOperationException("强制弹反需要已连接且自动格挡／弹反已开启");
			}
			_featureMask = (enabled ? (_featureMask | 0x20) : (_featureMask & -33));
		}
		PublishFeatureState();
		WriteLog("强制弹反：" + (enabled ? "开启" : "关闭"));
		RecordEvent("force_parry_coverage", new { enabled });
	}

	public void SetForceNoEvadeCoverage(bool enabled)
	{
		string text = null;
		lock (_sync)
		{
			if (enabled && (_session == null || !_snapshot.CanEnableFeatures || _session.Cancellation.IsCancellationRequested || (_featureMask & 2) == 0))
			{
				throw new InvalidOperationException("NO_EVADE 强制覆盖闪避需要已连接且自动闪避已开启");
			}
			if (enabled && !_session.Hooks.CanForceNoEvadeCoverage)
			{
				_featureMask &= -17;
				text = _session.Hooks.ForceNoEvadeCoverageCapability;
			}
			else
			{
				_featureMask = (enabled ? (_featureMask | 0x10) : (_featureMask & -17));
			}
		}
		PublishFeatureState();
		if (text != null)
		{
			WriteLog("NO_EVADE 强制覆盖闪避未启用：" + text + "；自动闪避保持可用");
			RecordEvent("force_noevade_coverage", new
			{
				requested = true,
				enabled = false,
				capability = text
			});
		}
		else
		{
			WriteLog("NO_EVADE 强制覆盖闪避：" + (enabled ? "开启" : "关闭"));
			RecordEvent("force_noevade_coverage", new { enabled });
		}
	}

	public void SetFeatureEnabled(DefenseAction action, bool enabled)
	{
		int num = FeatureBit(action);
		(string, Exception) tuple = ("not_needed", null);
		bool flag;
		lock (_sync)
		{
			if (enabled && (_session == null || !_snapshot.CanEnableFeatures || _session.Cancellation.IsCancellationRequested))
			{
				enabled = false;
			}
			flag = action == DefenseAction.Dodge && !enabled && (_featureMask & 8) != 0;
			_featureMask = (enabled ? (_featureMask | num) : (_featureMask & ~num));
			if (action == DefenseAction.Block && !enabled)
			{
				_featureMask &= -33;
			}
			if (action == DefenseAction.Dodge && !enabled)
			{
				_featureMask &= -25;
			}
			if (action == DefenseAction.Dodge && !enabled)
			{
				tuple = RevokeEarlyRollLocked();
			}
		}
		if (tuple.Item2 != null)
		{
			ReportEarlyRollRevokeFailure(tuple.Item2);
			throw new InvalidOperationException("NO_EVADE 提前翻滚实验撤销失败，原生状态未知；请断开连接恢复", tuple.Item2);
		}
		PublishFeatureState();
		WriteLog(ActionName(action) + "原生防御：" + (enabled ? "开启" : "关闭"));
		RecordEvent("feature_state", new
		{
			action = action.ToString(),
			enabled = enabled,
			featureMask = Volatile.Read(in _featureMask)
		});
		if (flag)
		{
			WriteLog("NO_EVADE 提前翻滚（实验）：自动闪避关闭，实验同步关闭");
			RecordEvent("early_noevade_roll_experiment", new
			{
				enabled = false,
				reason = "dodge_disabled",
				Result = tuple.Item1
			});
		}
	}

	public void SetEarlyNoEvadeRollExperimentEnabled(bool enabled)
	{
		(string, Exception) tuple = ("not_needed", null);
		lock (_sync)
		{
			if (enabled && (_session == null || !_snapshot.CanEnableFeatures || _session.Cancellation.IsCancellationRequested || (_featureMask & 2) == 0))
			{
				throw new InvalidOperationException("NO_EVADE 提前翻滚实验需要已连接且自动闪避已开启");
			}
			if (enabled)
			{
				_session.Hooks.SetEarlyRollExperimentAllowed(allowed: true);
			}
			_featureMask = (enabled ? (_featureMask | 8) : (_featureMask & -9));
			if (!enabled)
			{
				tuple = RevokeEarlyRollLocked();
			}
		}
		if (tuple.Item2 != null)
		{
			ReportEarlyRollRevokeFailure(tuple.Item2);
			throw new InvalidOperationException("NO_EVADE 提前翻滚实验撤销失败，原生状态未知；请断开连接恢复", tuple.Item2);
		}
		PublishFeatureState();
		WriteLog("NO_EVADE 提前翻滚（实验）：" + (enabled ? "开启" : "关闭"));
		if (tuple.Item1 == "emergency_all_off")
		{
			WriteLog("实验位单独撤销失败，紧急关闭全部自动防御已成功");
		}
		RecordEvent("early_noevade_roll_experiment", new
		{
			enabled = enabled,
			Result = tuple.Item1
		});
	}

	private (string Result, Exception? Error) RevokeEarlyRollLocked()
	{
		if (_session == null)
		{
			return (Result: "no_session", Error: null);
		}
		try
		{
			return (Result: _session.Hooks.SetEarlyRollExperimentAllowed(allowed: false), Error: null);
		}
		catch (Exception ex)
		{
			_featureMask = 0;
			try
			{
				string text = _session.Hooks.SetFeatures(0u);
				if ((text == "disabled" || text == "target_unavailable") ? true : false)
				{
					return (Result: "emergency_all_off", Error: null);
				}
				throw new IOException("原生全部关闭未给出确定回执：" + text);
			}
			catch (Exception ex2)
			{
				_session.Cancellation.Cancel();
				return (Result: "failed_state_unknown", Error: new AggregateException("实验位与紧急全部关闭均失败", ex, ex2));
			}
		}
	}

	private void ReportEarlyRollRevokeFailure(Exception? error)
	{
		if (error != null)
		{
			UpdateCurrent((TrainerSnapshot current) => current.AsFaulted("NO_EVADE 提前翻滚实验撤销失败；原生状态未知，需断开连接恢复")with
			{
				EarlyNoEvadeRollStateUnknown = true
			});
			RecordEvent("early_noevade_roll_revoke_failed", new
			{
				error = error.ToString()
			});
			WriteLog("NO_EVADE 提前翻滚实验撤销失败；原生状态未知，连接已暂停，需断开连接恢复");
		}
	}

	public Task RequestActionAsync(DefenseAction action)
	{
		return Task.FromException(new NotSupportedException("原生 A 只随已识别窗口触发；旧单次定时键盘命令已停用"));
	}

	private async Task PollAsync(TrainerSession session)
	{
		GameObservation observation = GameObservation.NotReady("等待角色");
		NativeDefenseStatus previous = NativeDefenseStatus.Empty;
		long lastSample = 0L;
		long lastHealthSample = 0L;
		long lastMeterSample = 0L;
		long lastUi = 0L;
		long lastHeartbeat = 0L;
		long lastQteSample = 0L;
		long lastDecisionEmission = 0L;
		NativeQteStatus previousQte = null;
		bool enableLogging = _options.EnableLogging;
		NativeInjuryJournal injuryJournal = (enableLogging ? new NativeInjuryJournal(_options.ResearchLogDirectory, session.ProcessId, 256, _productQuota) : null);
		bool diagnosticsAvailable = true;
		PlayerMeterReader meterReader = new PlayerMeterReader(session.Memory, session.Reader);
		TrainerReceiptCollector receiptCollector = new TrainerReceiptCollector(RecordEvent, WriteLog, _options, _productQuota, session.ProcessId, injuryJournal);
		bool receiptsAvailable = true;
		NativeArrowSampleJournal arrowSampleJournal = (enableLogging ? new NativeArrowSampleJournal(_options.ResearchLogDirectory, session.ProcessId, _productQuota) : null);
		TrainerDiagnosticCollector diagnosticCollector = new TrainerDiagnosticCollector(RecordEvent, _lifecycle, injuryJournal, arrowSampleJournal);
		ulong lastBound = 0uL;
		DefenseActivationStatus previousActivation = null;
		using PeriodicTimer timer = new PeriodicTimer(TimeSpan.FromMilliseconds(8L));
		try
		{
			do
			{
				if (!session.Memory.IsAlive)
				{
					session.Cancellation.Cancel();
					Volatile.Write(ref _featureMask, 0);
					Update(TrainerSnapshot.Disconnected with
					{
						Status = "游戏已退出，可重新连接"
					});
					WriteLog("游戏进程已退出，原生响应停止");
					break;
				}
				long tickCount = Environment.TickCount64;
				if (tickCount - lastQteSample >= 1000)
				{
					NativeQteStatus nativeQteStatus = session.Features.ReadQteStatus();
					if (nativeQteStatus != previousQte && (nativeQteStatus.Enabled || nativeQteStatus.AutoExecuteEnabled || (previousQte?.Enabled ?? false) || (previousQte?.AutoExecuteEnabled ?? false)))
					{
						RecordEvent("native_qte_state", nativeQteStatus);
					}
					previousQte = nativeQteStatus;
					lastQteSample = tickCount;
				}
				if (tickCount - lastSample >= 50)
				{
					GameObservation gameObservation = session.Reader.Read();
					if (gameObservation != observation || tickCount - lastHeartbeat >= 2000)
					{
						RecordEvent("observation", gameObservation);
						lastHeartbeat = tickCount;
					}
					observation = gameObservation;
					lastSample = tickCount;
				}
				GameBindingObservation binding = session.Reader.ReadBinding();
				NativeDefenseStatus native = session.Hooks.ReadStatus();
				if (diagnosticsAvailable)
				{
					try
					{
						diagnosticCollector.Observe(session, session.Cancellation.Token, native, tickCount);
					}
					catch (Exception ex)
					{
						diagnosticsAvailable = false;
						try
						{
							WriteLog("诊断采集已停止：" + ex.Message);
						}
						catch (Exception)
						{
						}
					}
				}
				if (tickCount - lastHealthSample >= 50)
				{
					ulong player = 0uL;
					float? current = null;
					if (binding.Ready && binding.Creature != 0L && binding.Creature == native.BoundCreature)
					{
						try
						{
							float num = BitConverter.ToSingle(session.Memory.ReadExact(binding.Creature + 11152, 4));
							if (float.IsFinite(num) && num >= 0f)
							{
								GameBindingObservation gameBindingObservation = session.Reader.ReadBinding();
								if ((object)gameBindingObservation != null && gameBindingObservation.Ready && gameBindingObservation.Player == binding.Player && gameBindingObservation.Creature == binding.Creature)
								{
									player = binding.Creature;
									current = num;
								}
							}
						}
						catch (Win32Exception)
						{
						}
					}
					injuryJournal?.ObserveHealth(player, current, native.ResultCalls, tickCount);
					lastHealthSample = tickCount;
				}
				if (tickCount - lastMeterSample >= 250)
				{
					PlayerMeterSnapshot snapshot = ((binding.Ready && binding.Creature == native.BoundCreature) ? meterReader.ReadAllSafe(binding) : new PlayerMeterSnapshot(binding.Player, binding.Creature, "binding_unavailable", 0, Array.Empty<PlayerMeterValue>()));
					injuryJournal?.ObserveMeters(snapshot, tickCount);
					lastMeterSample = tickCount;
				}
				int mask = Volatile.Read(in _featureMask);
				bool flag = lastBound != native.BoundCreature;
				uint foregroundProcessId = ForegroundProcess.ReadId();
				string text = ((mask == 0) ? "requested_off" : (flag ? "binding_changed" : ((!binding.Ready) ? "player_not_ready" : ((!native.InputBound) ? "input_not_bound" : ((binding.Creature != native.BoundCreature) ? "player_changed" : "ready")))));
				uint num2 = ((text == "ready") ? ((uint)mask) : 0u);
				string text2 = session.Hooks.SetFeatures(num2);
				if (flag)
				{
					lastBound = native.BoundCreature;
					RecordEvent("native_input_binding", new { native.BoundCreature, native.BoundInput });
				}
				DefenseActivationStatus activation = new DefenseActivationStatus((uint)mask, num2, native.FeatureMask, foregroundProcessId, text, text2, (text2 == "quiescence_deferred") ? session.Memory.LastQuiescenceFailure : null);
				bool num3 = native.ResultCalls != previous.ResultCalls;
				int num4;
				if (num3 && native.ResultSource == 0L && previous.ResultSource == 0L)
				{
					NativeDefenseDiagnostics diagnostics = native.Diagnostics;
					if ((object)diagnostics != null && diagnostics.HitAttackerMoveHash == 0L)
					{
						NativeDefenseDiagnostics diagnostics2 = previous.Diagnostics;
						if ((object)diagnostics2 != null && diagnostics2.HitAttackerMoveHash == 0L && native.ResultMoveHash == previous.ResultMoveHash && native.LastBlocked == previous.LastBlocked && diagnostics.HitFlags == diagnostics2.HitFlags && diagnostics.HitContext == diagnostics2.HitContext)
						{
							num4 = ((diagnostics.HitCollisionFlags == diagnostics2.HitCollisionFlags) ? 1 : 0);
							goto IL_0790;
						}
					}
				}
				num4 = 0;
				goto IL_0790;
				IL_0790:
				bool flag2 = (byte)num4 != 0;
				bool flag3 = num3 && !flag2;
				if (flag2)
				{
					RecordEvent("native_unattributed_result", new
					{
						native.Epoch,
						native.ResultCalls,
						native.LastResultEpoch,
						native.LastDamage,
						native.LastBlocked,
						native.ResultSource,
						native.ResultMoveHash,
						native.Diagnostics.HitFlags,
						native.Diagnostics.HitContext,
						native.Diagnostics.HitAttackerMoveHash,
						native.Diagnostics.HitAttackerSequence,
						native.Diagnostics.HitCollisionFlags
					});
				}
				if (native.EligibleWindows != previous.EligibleWindows)
				{
					RecordEvent("native_eligible_windows", new { native.Epoch, native.EligibleWindows, native.PublishedEpoch });
				}
				if ((object)previousActivation == null || activation with
				{
					QuiescenceFailure = null
				} != previousActivation with
				{
					QuiescenceFailure = null
				} || flag3)
				{
					RecordEvent("native_defense_activation", new
					{
						Epoch = native.Epoch,
						ResultCalls = native.ResultCalls,
						ActiveCalls = native.ActiveCalls,
						ProcessId = session.ProcessId,
						Ready = observation.Ready,
						Status = observation.Status,
						Creature = observation.Creature,
						Binding = binding,
						Action = observation,
						BindingReady = binding.Ready,
						BindingStatus = binding.Status,
						BoundCreature = native.BoundCreature,
						BoundInput = native.BoundInput,
						ObservedBeforeApply = true,
						Activation = activation
					});
					previousActivation = activation;
				}
				if (native.Requests != previous.Requests || flag3 || native.ParryReports != previous.ParryReports || native.UserSkips != previous.UserSkips || native.Dropped != previous.Dropped || native.SinglePressDeferrals != previous.SinglePressDeferrals || native.Protection?.InputSkips != previous.Protection?.InputSkips || native.FeatureMask != previous.FeatureMask)
				{
					RecordEvent("native_defense_state", native);
					if (native.Requests != previous.Requests)
					{
						NativeDodgeStatus? dodge = native.Dodge;
						string value = (((object)dodge != null && dodge.LastAction == 2) ? "闪避待执行" : "格挡单按");
						UpdateCurrent(delegate(TrainerSnapshot trainerSnapshot2)
						{
							NativeDodgeStatus? dodge5 = native.Dodge; return trainerSnapshot2 with { LastAction = (((object)dodge5 != null && dodge5.LastAction == 2) ? "已准备闪避，等待游戏候选选择" : "已提交格挡单按，等待游戏动作和结果") };
						});
						WriteLog($"原生{value}请求 #{native.Requests} · 游戏帧 {native.LastRequestEpoch}");
					}
					if (flag3)
					{
						NativeBlockEvidence blockEvidence = native.BlockEvidence;
						if ((object)blockEvidence != null && blockEvidence.Epoch == native.LastResultEpoch)
						{
							RecordEvent("native_block_evidence", new
							{
								ResultCalls = native.ResultCalls,
								evidence = blockEvidence
							});
						}
						string message = "原生命中结算：" + (native.LastBlocked ? "格挡成立 · " : "") + "伤害 " + (native.LastDamage?.ToString("0.###") ?? "未知");
						UpdateCurrent((TrainerSnapshot trainerSnapshot) => trainerSnapshot with
						{
							LastAction = message
						});
						WriteLog(message);
					}
					if (native.ParryReports != previous.ParryReports)
					{
						WriteLog("捕获玩家原生弹反报告；需与同次命中和实际效果关联");
					}
				}
				NativeDefensePriorityStatus inputPriority = native.InputPriority;
				if ((object)inputPriority != null && inputPriority != previous.InputPriority)
				{
					RecordEvent("native_input_priority", new
					{
						Epoch = native.Epoch,
						Priority = inputPriority
					});
				}
				NativeBlueStatus blueCounter = native.BlueCounter;
				if ((object)blueCounter != null && (blueCounter.Cues != previous.BlueCounter?.Cues || blueCounter.Ends != previous.BlueCounter?.Ends || blueCounter.Attempts != previous.BlueCounter?.Attempts || blueCounter.DoubleTaps != previous.BlueCounter?.DoubleTaps || blueCounter.Commits != previous.BlueCounter?.Commits || blueCounter.Started != previous.BlueCounter?.Started || blueCounter.Yielded != previous.BlueCounter?.Yielded || blueCounter.Phase != previous.BlueCounter?.Phase || blueCounter.Target?.Calls != previous.BlueCounter?.Target?.Calls || blueCounter.Target?.Rejected != previous.BlueCounter?.Target?.Rejected || blueCounter.Target?.Actual != previous.BlueCounter?.Target?.Actual))
				{
					RecordEvent("native_blue_counter", new
					{
						Epoch = native.Epoch,
						FeatureMask = native.FeatureMask,
						Counter = blueCounter,
						Spatial = native.BlueSpatial
					});
					if (blueCounter.Commits > (previous.BlueCounter?.Commits ?? 0))
					{
						UpdateCurrent((TrainerSnapshot trainerSnapshot) => trainerSnapshot with
						{
							LastAction = "已提交盾击，等待游戏执行"
						});
					}
					if (blueCounter.Started > (previous.BlueCounter?.Started ?? 0))
					{
						UpdateCurrent((TrainerSnapshot trainerSnapshot) => trainerSnapshot with
						{
							LastAction = "已发动盾击"
						});
					}
				}
				NativeSpatialStatus spatial = native.Spatial;
				if ((object)spatial != null && (spatial.BeamQueries != (previous.Spatial?.BeamQueries ?? 0) || spatial.BeamUnavailable != (previous.Spatial?.BeamUnavailable ?? 0) || spatial.BeamOrigins != (previous.Spatial?.BeamOrigins ?? 0)))
				{
					RecordEvent("native_spatial_state", new
					{
						Epoch = native.Epoch,
						Spatial = spatial,
						Threats = native.Dodge?.Threats.Where((NativeDodgeThreat t) => t.BeamInstance.HasValue).ToArray()
					});
				}
				NativeHoldInputStatus holdInput = native.HoldInput;
				if ((object)holdInput != null && holdInput.Samples != previous.HoldInput?.Samples)
				{
					RecordEvent("native_evade_hold_input", new
					{
						Epoch = native.Epoch,
						HoldInput = holdInput
					});
				}
				NativeThreatPreparationStatus preparation = native.Preparation;
				if ((object)preparation != null && (preparation.Active != previous.Preparation?.Active || preparation.Source != previous.Preparation?.Source || preparation.Collision != previous.Preparation?.Collision || preparation.Sequence != previous.Preparation?.Sequence || preparation.Kinds != previous.Preparation?.Kinds || (preparation.HoldEpoch == native.Epoch && previous.Preparation?.HoldEpoch != previous.Epoch)))
				{
					RecordEvent("native_threat_preparation", new
					{
						Epoch = native.Epoch,
						Preparation = preparation
					});
				}
				NativeEvadeExecutionStatus evadeExecution = native.EvadeExecution;
				if ((object)evadeExecution != null && evadeExecution.Captured != previous.EvadeExecution?.Captured)
				{
					ulong after = previous.EvadeExecution?.Captured ?? 0;
					if (after > evadeExecution.Captured)
					{
						after = 0uL;
					}
					RecordEvent("native_evade_execution", new
					{
						Epoch = native.Epoch,
						Captured = evadeExecution.Captured,
						Events = evadeExecution.Events.Where((NativeEvadeExecutionEvent e) => e.Sequence > after).ToArray()
					});
				}
				NativeDefenseDiagnostics diagnostics3 = native.Diagnostics;
				if ((object)diagnostics3 != null && diagnostics3.WindowAuditChanges != previous.Diagnostics?.WindowAuditChanges)
				{
					RecordEvent("native_window_audit", new
					{
						Epoch = native.Epoch,
						BoundCreature = native.BoundCreature,
						diagnostics = diagnostics3
					});
				}
				NativeProtectionSnapshot protection = native.Protection;
				if ((object)protection != null && protection.Changes != previous.Protection?.Changes)
				{
					RecordEvent("native_protection_state", new { native.Epoch, native.BoundCreature, protection });
				}
				NativeInputAvailabilityStatus inputAvailability = native.InputAvailability;
				if ((object)inputAvailability != null && inputAvailability.Epoch != 0L && inputAvailability != previous.InputAvailability)
				{
					RecordEvent("native_input_availability", new
					{
						Epoch = native.Epoch,
						BoundCreature = native.BoundCreature,
						Availability = inputAvailability
					});
				}
				NativeDodgeStatus dodge2 = native.Dodge;
				if ((object)dodge2 != null && ((mask & 2) != 0 || (previous.FeatureMask & 2) != 0) && (dodge2.DodgeRequests != previous.Dodge?.DodgeRequests || dodge2.DirectionDeferrals != previous.Dodge?.DirectionDeferrals || dodge2.DirectionRestores != previous.Dodge?.DirectionRestores || dodge2.Motion?.Phase != previous.Dodge?.Motion?.Phase || dodge2.Motion?.Ready != previous.Dodge?.Motion?.Ready || dodge2.ActiveMoveHash != previous.Dodge?.ActiveMoveHash || native.FeatureMask != previous.FeatureMask))
				{
					RecordEvent("native_dodge_state", new
					{
						Epoch = native.Epoch,
						FeatureMask = native.FeatureMask,
						dodge = dodge2
					});
				}
				NativeDodgeStatus dodge3 = native.Dodge;
				if ((object)dodge3 != null && ((native.FeatureMask & 2) != 0 || (previous.FeatureMask & 2) != 0) && ShouldLogDefenseDecision(native, previous, tickCount, lastDecisionEmission))
				{
					lastDecisionEmission = tickCount;
					RecordEvent("native_defense_decision", new { native.Epoch, native.FeatureMask, dodge3.DecisionChanges, dodge3.Threats });
				}
				NativeRangedStatus ranged = native.Ranged;
				if ((object)ranged != null && (ranged.Requests != previous.Ranged?.Requests || ranged.Dodge?.Requests != previous.Ranged?.Dodge?.Requests || ranged.Dodge?.Phase != previous.Ranged?.Dodge?.Phase || ranged.Dodge?.Reason != previous.Ranged?.Dodge?.Reason || ranged.Dropped != previous.Ranged?.Dropped || ranged.Holding != previous.Ranged?.Holding || ranged.Count != previous.Ranged?.Count || ranged.LastReason != previous.Ranged?.LastReason || ranged.Forecast?.Window.Status != previous.Ranged?.Forecast?.Window.Status || ranged.Forecast?.Window.BlockMove != previous.Ranged?.Forecast?.Window.BlockMove || ranged.Forecast?.Window.DodgeMove != previous.Ranged?.Forecast?.Window.DodgeMove || ranged.Forecast?.ContactFilter?.Calls != previous.Ranged?.Forecast?.ContactFilter?.Calls || ranged.Forecast?.ContactFilter?.Rejected != previous.Ranged?.Forecast?.ContactFilter?.Rejected || ranged.Forecast?.ContactFilter?.LastRejectedHandle != previous.Ranged?.Forecast?.ContactFilter?.LastRejectedHandle || flag3))
				{
					RecordEvent("native_ranged_state", new
					{
						Epoch = native.Epoch,
						BoundCreature = native.BoundCreature,
						ResultCalls = native.ResultCalls,
						Ranged = ranged
					});
					if (ranged.Requests > (previous.Ranged?.Requests ?? 0))
					{
						UpdateCurrent((TrainerSnapshot trainerSnapshot) => trainerSnapshot with
						{
							LastAction = $"已提交投射物格挡请求 #{ranged.Requests}，等待游戏动作和结果"
						});
						WriteLog($"原生投射物格挡请求 #{ranged.Requests} · 游戏帧 {ranged.RequestEpoch}");
					}
					NativeRangedDodgeStatus dodge4 = ranged.Dodge;
					if ((object)dodge4 != null && dodge4.Requests > (previous.Ranged?.Dodge?.Requests).GetValueOrDefault())
					{
						WriteLog($"原生投射物闪避请求 #{dodge4.Requests} · 游戏帧 {dodge4.RequestEpoch}");
					}
				}
				NativeEvadeDiagnostics evade = native.Evade;
				if ((object)evade != null && (evade.Calls != previous.Evade?.Calls || evade.Dropped != previous.Evade?.Dropped))
				{
					RecordEvent("native_evade_evidence", new
					{
						Epoch = native.Epoch,
						Calls = evade.Calls,
						Dropped = evade.Dropped,
						events = evade.Events.Where((NativeEvadeEvent x) => x.Sequence > (previous.Evade?.Calls ?? 0)).ToArray()
					});
				}
				NativeEvadePreviewStatus evadePreview = native.EvadePreview;
				if ((object)evadePreview != null && (evadePreview.Queries != previous.EvadePreview?.Queries || evadePreview.Reseeds != previous.EvadePreview?.Reseeds))
				{
					RecordEvent("native_evade_preview", new
					{
						Epoch = native.Epoch,
						Preview = evadePreview
					});
				}
				NativeCandidateAuditStatus candidateAudit = native.CandidateAudit;
				if ((object)candidateAudit != null && (candidateAudit.Captured != previous.CandidateAudit?.Captured || candidateAudit.Dropped != previous.CandidateAudit?.Dropped))
				{
					RecordEvent("native_block_candidates", new
					{
						Epoch = native.Epoch,
						Captured = candidateAudit.Captured,
						Dropped = candidateAudit.Dropped,
						Events = candidateAudit.Events.Where((NativeCandidateAuditEvent e) => e.Sequence > (previous.CandidateAudit?.Captured ?? 0)).ToArray()
					});
				}
				NativeConcussionStatus concussion = native.Concussion;
				if ((object)concussion != null && (concussion.Candidates != previous.Concussion?.Candidates || concussion.Unsupported != previous.Concussion?.Unsupported || concussion.Dropped != previous.Concussion?.Dropped))
				{
					RecordEvent("native_concussion_state", new
					{
						Epoch = native.Epoch,
						Concussion = concussion,
						Threats = native.Dodge?.Threats.Where((NativeDodgeThreat t) => t.ConcussionInstance.HasValue).ToArray()
					});
				}
				NativePreparedWaveStatus preparedWaves = native.PreparedWaves;
				if ((object)preparedWaves != null && PreparedWaveChanged(preparedWaves, previous.PreparedWaves))
				{
					RecordEvent("native_prepared_wave_state", new
					{
						Epoch = native.Epoch,
						PreparedWaves = preparedWaves
					});
				}
				if (receiptsAvailable)
				{
					try
					{
						receiptCollector.Observe(native, tickCount);
					}
					catch (Exception ex4)
					{
						receiptsAvailable = false;
						try
						{
							WriteLog("收据诊断已停止：" + ex4.Message);
						}
						catch (Exception)
						{
						}
					}
				}
				previous = native;
				if (tickCount - lastUi >= 200)
				{
					long eventCount = checked((long)(native.FrameCalls + native.WindowCalls + native.InputCalls + native.BindingCalls + native.ResultCalls + native.ParryReports + (native.Protection?.Calls ?? 0)));
					UpdateCurrent((TrainerSnapshot trainerSnapshot) => trainerSnapshot with
					{
						Ready = (binding.Ready && native.InputBound),
						HooksInstalled = true,
						NativeEvents = eventCount,
						NativeDefense = native,
						DefenseActivation = activation,
						AutomaticDefense = (mask != 0),
						AutomaticBlock = ((mask & 1) != 0),
						AutomaticDodge = ((mask & 2) != 0),
						AutomaticShieldStrike = ((mask & 4) != 0),
						EarlyNoEvadeRollExperiment = ((mask & 8) != 0),
						ForceNoEvadeCoverage = ((mask & 0x10) != 0),
						ForceParryCoverage = ((mask & 0x20) != 0),
						Status = ((!binding.Ready) ? ("原生 A 已挂载 · 等待玩家绑定（" + binding.Status + "）") : ((!native.InputBound) ? "原生 A 等待当前玩家输入绑定" : $"{activation.StatusLabel} · 输入 {native.Requests} · 结果 {native.ResultCalls} · F9 停止")),
						Player = (binding.Ready ? $"Creature 0x{binding.Creature:X}" : "等待角色"),
						ActiveMove = (observation.Ready ? $"0x{observation.MoveHash:X16}\n序列 {observation.Sequence} · 规则 {observation.RuleCount} · 标志 0x{observation.CombatFlags:X}" : (binding.Ready ? ("动作采样暂不可用 · " + observation.Status) : "—"))
					});
					lastUi = tickCount;
				}
			}
			while (await timer.WaitForNextTickAsync(session.Cancellation.Token).ConfigureAwait(continueOnCapturedContext: false));
		}
		catch (OperationCanceledException) when (session.Cancellation.IsCancellationRequested)
		{
		}
		catch (Exception ex7)
		{
			Exception ex8 = ex7;
			Exception ex9 = ex8;
			Volatile.Write(ref _featureMask, 0);
			session.Cancellation.Cancel();
			try
			{
				session.Hooks.SetEnabled(enabled: false);
			}
			catch (Exception ex10)
			{
				WriteLog("原生输入禁用失败：" + ex10.Message);
			}
			RecordEvent("poll_failed", new
			{
				error = ex9.ToString(),
				ProcessId = session.ProcessId
			});
			UpdateCurrent((TrainerSnapshot trainerSnapshot) => trainerSnapshot.AsFaulted("原生响应已停止：" + ex9.Message + "；请点击停止连接恢复"));
			WriteLog("原生响应停止：" + ex9.Message);
		}
		finally
		{
			try
			{
				receiptCollector.Dispose();
			}
			catch (Exception)
			{
			}
			try
			{
				arrowSampleJournal?.Dispose();
			}
			catch (Exception error)
			{
				try
				{
					arrowSampleJournal?.Disable(error);
				}
				catch (Exception)
				{
				}
			}
			if (arrowSampleJournal?.LastError != null)
			{
				try
				{
					RecordEvent("native_arrow_sampler_quality", new
					{
						error = arrowSampleJournal?.LastError
					});
				}
				catch (Exception)
				{
				}
			}
			try
			{
				injuryJournal?.Dispose();
			}
			catch (Exception)
			{
			}
			try
			{
				if (injuryJournal?.LastError != null)
				{
					goto IL_2aec;
				}
				if (injuryJournal == null || injuryJournal.ReceiptsSummarized != 0)
				{
					goto IL_2aec;
				}
				goto end_IL_2ac0;
				IL_2aec:
				RecordEvent("native_injury_journal_quality", new
				{
					error = injuryJournal?.LastError,
					receiptsSummarized = injuryJournal?.ReceiptsSummarized
				});
				end_IL_2ac0:;
			}
			catch (Exception)
			{
			}
		}
	}

	internal static async Task AwaitPollAndRestoreAsync(Task poll, Action restore, Action<Exception> reportPollFailure)
	{
		try
		{
			await poll.ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception obj)
		{
			try
			{
				reportPollFailure(obj);
			}
			catch (Exception)
			{
			}
		}
		await Task.Run(restore).ConfigureAwait(continueOnCapturedContext: false);
	}

	private async Task StopSessionAsync()
	{
		TrainerSession session;
		lock (_sync)
		{
			session = _session;
		}
		if (session == null)
		{
			return;
		}
		Volatile.Write(ref _featureMask, 0);
		session.Cancellation.Cancel();
		try
		{
			await AwaitPollAndRestoreAsync(_pollTask, session.Restore, delegate(Exception ex6)
			{
				RecordEvent("poll_cleanup_failed", new
				{
					error = ex6.ToString(),
					ProcessId = session.ProcessId
				});
				WriteLog("诊断收尾失败，仍将恢复 Hook：" + ex6.Message);
			}).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex)
		{
			Exception ex2 = ex;
			Exception ex3 = ex2;
			try
			{
				RecordEvent("restore_failed", new
				{
					error = ex3.ToString(),
					state = session.Features.State
				});
			}
			catch (Exception)
			{
			}
			try
			{
				UpdateCurrent((TrainerSnapshot current) => current.AsFaulted("Hook 恢复未完成：" + ex3.Message + "；再次点击停止可重试")with
				{
					Convenience = session.Features.State
				});
			}
			catch (Exception)
			{
			}
			throw;
		}
		bool flag = session.Hooks.RetainedMemory || session.Features.RetainedMemory;
		RecordEvent("hook_detached", new
		{
			retained = flag
		});
		session.Dispose();
		lock (_sync)
		{
			_session = null;
		}
		Update(TrainerSnapshot.Disconnected with
		{
			Status = "原生输入与 Hook 已撤销，可保持游戏运行并重连"
		});
		WriteLog(flag ? "原调用点已恢复；仍被引用的观察内存保留到游戏退出" : "持续 Hook 已撤销，观察内存已回收");
	}

	private static TrainerSession OpenSession()
	{
		Process[] processes = Process.GetProcesses();
		try
		{
			List<Process> list = new List<Process>();
			Process[] array = processes;
			foreach (Process process in array)
			{
				try
				{
					if (GameBuildProfile.IsCandidateProcessName(process.ProcessName, process.Id))
					{
						list.Add(process);
					}
				}
				catch (InvalidOperationException)
				{
				}
			}
			List<Process> obj = ((list.Count != 0) ? list : processes.Where(GameBuildProfile.IsCandidateProcess).ToList());
			List<(Process, DateTime, ProcessModule, ResolvedGameAddresses)> list2 = new List<(Process, DateTime, ProcessModule, ResolvedGameAddresses)>();
			List<string> list3 = new List<string>();
			List<Exception> list4 = new List<Exception>();
			foreach (Process item in obj)
			{
				string stage = "读取进程启动时间";
				try
				{
					DateTime dateTime = item.StartTime.ToUniversalTime();
					stage = "读取进程主模块";
					ProcessModule mainModule = item.MainModule;
					if (mainModule == null)
					{
						continue;
					}
					ulong moduleBase = (ulong)mainModule.BaseAddress;
					stage = "打开只读进程句柄";
					using WindowsProcessMemory windowsProcessMemory = new WindowsProcessMemory(item.Id);
					stage = "校验只读句柄的进程创建时间";
					if (windowsProcessMemory.HasCreationTime(dateTime))
					{
						stage = "解析和校验运行中代码";
						ResolvedGameAddresses resolvedGameAddresses = GameBuildProfile.ResolveMemory(windowsProcessMemory, moduleBase, checked((uint)mainModule.ModuleMemorySize), ReadDiagnosticBuildLabel(mainModule.FileName));
						GameBuildProfile.ValidateMemory(windowsProcessMemory, resolvedGameAddresses);
						if (windowsProcessMemory.HasCreationTime(dateTime) && !item.HasExited)
						{
							list2.Add((item, dateTime, mainModule, resolvedGameAddresses));
						}
					}
				}
				catch (Exception ex2) when (((ex2 is InvalidOperationException || ex2 is Win32Exception || ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
				{
					list3.Add(FormatCandidateFailure(item.Id, stage, ex2));
					list4.Add(ex2);
				}
			}
			if (list2.Count == 0)
			{
				throw CreateCandidateFailure((list3.Count == 0) ? "未找到 GoWR / God of War Ragnarok 进程；请先启动游戏" : ("无法连接候选进程：" + string.Join("；", list3.Take(4))), list4);
			}
			if (list2.Count != 1)
			{
				throw new InvalidOperationException("发现多个代码特征匹配的游戏进程（PID: " + string.Join(", ", list2.Select<(Process, DateTime, ProcessModule, ResolvedGameAddresses), int>(((Process Process, DateTime Start, ProcessModule Module, ResolvedGameAddresses Addresses) m) => m.Process.Id)) + "），请关闭多余实例后连接");
			}
			(Process, DateTime, ProcessModule, ResolvedGameAddresses) tuple = list2[0];
			WindowsHookMemory windowsHookMemory = new WindowsHookMemory(tuple.Item1.Id, tuple.Item2);
			try
			{
				GameBuildProfile.ValidateMemory(windowsHookMemory, tuple.Item4);
				return new TrainerSession(tuple.Item1.Id, tuple.Item2, tuple.Item3.FileName, tuple.Item4, windowsHookMemory);
			}
			catch
			{
				windowsHookMemory.Dispose();
				throw;
			}
		}
		finally
		{
			Process[] array = processes;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].Dispose();
			}
		}
	}

	internal static string FormatCandidateFailure(int processId, string stage, Exception ex)
	{
		string value = ((ex is Win32Exception ex2) ? $"，Win32 {ex2.NativeErrorCode}" : "");
		if (ex is Win32Exception ex3)
		{
			if (ex3.NativeErrorCode == 5)
			{
				goto IL_005b;
			}
		}
		else if (ex is UnauthorizedAccessException)
		{
			goto IL_005b;
		}
		bool flag = false;
		goto IL_0063;
		IL_0063:
		string value2 = (flag ? "；访问被拒绝，请检查游戏与修改器的运行权限，可尝试以管理员身份运行修改器" : "");
		return $"PID {processId}，阶段：{stage}{value}: {ex.Message}{value2}";
		IL_005b:
		flag = true;
		goto IL_0063;
	}

	internal static InvalidOperationException CreateCandidateFailure(string detail, List<Exception> exceptions)
	{
		if (exceptions.Count != 0)
		{
			return new InvalidOperationException(detail, new AggregateException(exceptions));
		}
		return new InvalidOperationException(detail);
	}

	private static string ReadDiagnosticBuildLabel(string path)
	{
		try
		{
			FileVersionInfo versionInfo = FileVersionInfo.GetVersionInfo(path);
			string text = string.Join(" · ", new string[2] { versionInfo.ProductVersion, versionInfo.ProductName }.Where((string value) => !string.IsNullOrWhiteSpace(value)));
			return string.IsNullOrWhiteSpace(text) ? "God of War Ragnarok (runtime profile)" : text;
		}
		catch
		{
			return "God of War Ragnarok (runtime profile)";
		}
	}

	private void PublishFeatureState()
	{
		int mask = Volatile.Read(in _featureMask);
		UpdateCurrent((TrainerSnapshot current) => current with
		{
			AutomaticDefense = (mask != 0),
			AutomaticBlock = ((mask & 1) != 0),
			AutomaticDodge = ((mask & 2) != 0),
			AutomaticShieldStrike = ((mask & 4) != 0),
			EarlyNoEvadeRollExperiment = ((mask & 8) != 0),
			ForceNoEvadeCoverage = ((mask & 0x10) != 0),
			ForceParryCoverage = ((mask & 0x20) != 0)
		});
	}

	private static int FeatureBit(DefenseAction action)
	{
		return action switch
		{
			DefenseAction.Block => 1, 
			DefenseAction.Dodge => 2, 
			DefenseAction.ShieldStrike => 4, 
			_ => throw new ArgumentOutOfRangeException("action"), 
		};
	}

	private void Update(TrainerSnapshot snapshot)
	{
		lock (_sync)
		{
			_snapshot = snapshot;
		}
		this.SnapshotChanged?.Invoke(this, snapshot);
	}

	private void UpdateCurrent(Func<TrainerSnapshot, TrainerSnapshot> change)
	{
		TrainerSnapshot e;
		lock (_sync)
		{
			e = (_snapshot = change(_snapshot));
		}
		this.SnapshotChanged?.Invoke(this, e);
	}

	private void WriteLog(string message)
	{
		_log?.Message($"[{DateTimeOffset.Now:HH:mm:ss.fff}] {message}");
		this.Log?.Invoke(this, message);
	}

	private static bool PreparedWaveChanged(NativePreparedWaveStatus current, NativePreparedWaveStatus? previous)
	{
		if ((object)previous == null || current.Candidates != previous.Candidates || current.Promoted != previous.Promoted || current.Retired != previous.Retired || current.Overflows != previous.Overflows || current.Entries.Count != previous.Entries.Count)
		{
			return true;
		}
		return current.Entries.Zip(previous.Entries).Any(((NativePreparedWaveEntry First, NativePreparedWaveEntry Second) pair) => pair.First.Slot != pair.Second.Slot || pair.First.Config != pair.Second.Config || pair.First.Action != pair.Second.Action || pair.First.PlayerGo != pair.Second.PlayerGo || pair.First.Phase != pair.Second.Phase || pair.First.Status != pair.Second.Status || pair.First.PreparedEpoch != pair.Second.PreparedEpoch || pair.First.EmittedInstance != pair.Second.EmittedInstance);
	}

	private static string ActionName(DefenseAction action)
	{
		return action switch
		{
			DefenseAction.Block => "格挡", 
			DefenseAction.Dodge => "闪避", 
			_ => "盾击", 
		};
	}

	public void Dispose()
	{
		if (!_disposed)
		{
			DisconnectAsync().GetAwaiter().GetResult();
			_disposed = true;
			_log?.Close("controller_disposed");
		}
	}

	internal static bool ParryWindowResourceChanged(NativeParryWindowReceipt previous, NativeParryWindowReceipt current)
	{
		if (previous.Branch == current.Branch && previous.Resolved == current.Resolved && previous.Move == current.Move && previous.Animation == current.Animation && previous.EventBranch == current.EventBranch && previous.When == current.When && previous.LimitingStack == current.LimitingStack && previous.Selection == current.Selection && previous.CandidateAccepted == current.CandidateAccepted && previous.TraceReason == current.TraceReason && previous.TraceQuality == current.TraceQuality && previous.TraceFlags == current.TraceFlags && previous.TraceVisited == current.TraceVisited && previous.Event66Count == current.Event66Count && previous.WhenMatchCount == current.WhenMatchCount && previous.IntervalCount == current.IntervalCount && previous.ZeroOnCount == current.ZeroOnCount && previous.RawOn == current.RawOn && previous.RawOff == current.RawOff && previous.StackRawOn == current.StackRawOn && previous.StackRawOff == current.StackRawOff && previous.RawSpeed == current.RawSpeed && previous.SpeedKnown == current.SpeedKnown && previous.BlockOn == current.BlockOn && previous.BlockOff == current.BlockOff && previous.Duration == current.Duration && previous.DurationUpper == current.DurationUpper && previous.Rate == current.Rate && previous.NormalizedOn == current.NormalizedOn && previous.NormalizedOff == current.NormalizedOff && previous.ConvertedOn == current.ConvertedOn && previous.ConvertedOff == current.ConvertedOff && previous.EffectiveOff == current.EffectiveOff && previous.StackConvertedOn == current.StackConvertedOn)
		{
			return previous.StackConvertedOff != current.StackConvertedOff;
		}
		return true;
	}

	internal static string ParryRuntimeChangeKey(NativeParryRuntimeStatus status)
	{
		NativeParryRuntimeBudget guardOwner = status.GuardOwner;
		NativeParryRuntimeLease lease = status.Lease;
		string value = string.Join(';', status.Budgets.Select((NativeParryRuntimeBudget b) => $"{Source(b.Source)}:{b.Generation}:{b.PlayerGameObject}:{b.Flags}:{b.Lifetime}"));
		string value2 = string.Join(';', status.Receipts.Select((NativeParryRuntimeReceipt r) => $"{r.Stage}:{r.Reason}:{r.Source}:{r.GameObject}:{r.Collision}:{r.Branch}:{r.Definition}:{r.SourceSequence}:{r.PlayerSequence}:{r.BudgetSlot}:{r.Generation}:{r.Player}:{r.Input}:{r.Flags}:{r.FirstStartup}:{r.ActualGuard}:{r.WindowReset}:{r.ReferenceOn}:{r.ReferenceOff}:{r.SourceFamily}").Distinct<string>(StringComparer.Ordinal).OrderBy<string, string>((string result) => result, StringComparer.Ordinal));
		return $"{status.Readable}|{status.Unknown}|{status.UnknownReason}|{status.Stage}|{status.Reason}|{status.Flags.GetValueOrDefault() & 0x3FF}|{Source(guardOwner?.Source)}|{guardOwner?.Generation}:{guardOwner?.PlayerGameObject}:{guardOwner?.Flags}:{guardOwner?.Lifetime}|{value}|{Source(lease?.Source)}|{Source(lease?.PriorGuard)}|{lease?.Stage}:{lease?.Reason}:{lease?.Player}:{lease?.Input}:{lease?.ResourceReferenceStamp}:{lease?.ResourceReferenceLeaf}:{lease?.Branch}:{lease?.Generation}:{lease?.BudgetSlot}:{lease?.PlayerSequence}:{lease?.Slot}:{(lease?.Flags ?? 0) & 0x13FF}:{lease?.ReleaseObserved}:{lease?.WindowReset}:{lease?.ReferenceOn}:{lease?.ReferenceOff}:{value2}";
		static string Source(NativeParryRuntimeSource? source)
		{
			if ((object)source != null)
			{
				return $"{source.Owner}:{source.GameObject}:{source.Target}:{source.Collision}:{source.Snapshot}:{source.Sequence}:{source.MoveHash}:{source.SourceFamily}:{string.Join(',', source.Facts)}";
			}
			return "-";
		}
	}
}
