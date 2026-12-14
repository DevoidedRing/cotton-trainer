using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense.Features;

internal sealed class NativeInputFeatures
{
	private readonly WindowsHookMemory _memory;

	private readonly NativeCodePatch _qte;

	private readonly NativeCodePatch _qtePredicate;

	private readonly NativeCodePatch _qteMash;

	private readonly NativeCodePatch _qteRepeat;

	private readonly NativeCodePatch _qteRepeatMode;

	private readonly NativeCodePatch _qteBranchMash;

	private readonly NativeCodePatch _qteObserve;

	private readonly NativeCodePatch _qteMatch;

	private readonly NativeCodePatch _qteReset;

	private readonly NativeCodePatch[] _qtePatches;

	private readonly ulong _executeDirection;

	private readonly ulong _executeBlockedInput;

	private readonly ulong _executeTargetFilter;

	private ulong _qteScopeState;

	private bool _autoQte;

	private bool _autoExecute;

	public bool AutoQte
	{
		get
		{
			if (_autoQte)
			{
				return _qtePatches.All((NativeCodePatch p) => p.Installed);
			}
			return false;
		}
	}

	public bool AutoExecute
	{
		get
		{
			if (_autoExecute)
			{
				return _qtePatches.Take(3).All((NativeCodePatch p) => p.Installed);
			}
			return false;
		}
	}

	public bool AutoExecuteAvailable
	{
		get
		{
			if (_executeDirection != 0L && _executeBlockedInput != 0L)
			{
				return _executeTargetFilter != 0;
			}
			return false;
		}
	}

	public bool RetainedMemory => _qtePatches.Any((NativeCodePatch p) => p.RetainedMemory);

	public NativeInputFeatures(WindowsHookMemory memory, ulong moduleBase, ResolvedGameAddresses? addresses, Func<string, ulong>? nativeFunction)
	{
		NativeInputFeatures nativeInputFeatures = this;
		_memory = memory;
		_executeDirection = ((addresses == null) ? (moduleBase + 11750112) : (addresses.TryGet(11750112u, out ResolvedAddress address) ? address.Address : 0));
		_executeBlockedInput = ((addresses == null) ? (moduleBase + 60554791) : (addresses.TryGet(60554791u, out ResolvedAddress address2) ? address2.Address : 0));
		_executeTargetFilter = ((addresses == null) ? (moduleBase + 14082080) : (addresses.TryGet(14082080u, out ResolvedAddress address3) ? address3.Address : 0));
		_qte = new NativeCodePatch(memory, A(3688432uL), Original(3688432uL, ConvenienceFeatures.QteOriginal), Convert.FromHexString("B8020000009090"));
		_qtePredicate = new NativeCodePatch(memory, A(3688448uL), Original(3688448uL, ConvenienceFeatures.QtePredicateOriginal), Convert.FromHexString("B8010000009090909090"));
		_qteMash = new NativeCodePatch(memory, A(14951453uL), Original(14951453uL, NativeQtePatches.MashCallOriginal), (ulong code, ulong data, ulong _) => NativeQtePatches.BuildInput(code, data, A(96019504uL), A(15216368uL)), callSite: true);
		_qteRepeat = new NativeCodePatch(memory, A(14952319uL), Original(14952319uL, NativeQtePatches.RepeatCallOriginal), (ulong code, ulong data, ulong _) => NativeQtePatches.BuildInput(code, data, A(96019504uL), A(15216368uL)), callSite: true);
		_qteRepeatMode = new NativeCodePatch(memory, A(14952457uL), Original(14952457uL, NativeQtePatches.RepeatModeOriginal), (ulong code, ulong data, ulong resume) => NativeQtePatches.BuildRepeatMode(code, data, resume, A(96019504uL), A(60555536uL)));
		ulong num = A(11755507uL);
		byte[] array = Original(11755507uL, NativeQtePatches.BranchMashCallOriginal);
		ulong qteBranchMashTarget = NativeQtePatches.ResolveCallTarget(moduleBase, num, array);
		_qteBranchMash = new NativeCodePatch(memory, num, array, (ulong code, ulong data, ulong _) => NativeQtePatches.BuildBranchMash(code, data, A(96019504uL), qteBranchMashTarget), callSite: true);
		ulong num2 = A(11753233uL);
		byte[] array2 = Original(11753233uL, NativeQteScopePatches.MatchCallOriginal);
		ulong qteMatchTarget = NativeQtePatches.ResolveCallTarget(moduleBase, num2, array2);
		_qteObserve = new NativeCodePatch(memory, A(11696848uL), Original(11696848uL, NativeQteScopePatches.ObserveOriginal), delegate(ulong code, ulong data, ulong resume)
		{
			ulong observer = (nativeFunction ?? throw new InvalidOperationException("原生 QTE 组件尚未加载"))("NativeQteObserve");
			nativeInputFeatures._qteScopeState = data;
			memory.WriteExact(data, (addresses == null) ? NativeQteScopePatches.InitialState(moduleBase) : NativeQteScopePatches.InitialState(addresses));
			return NativeQteScopePatches.BuildObserve(code, data, resume, observer);
		});
		_qteMatch = new NativeCodePatch(memory, num2, array2, (ulong code, ulong _, ulong _) => NativeQteScopePatches.BuildMatch(code, nativeInputFeatures._qteScopeState, qteMatchTarget, (nativeFunction ?? throw new InvalidOperationException("原生 QTE 组件尚未加载"))("NativeQteMatch")), callSite: true);
		_qteReset = new NativeCodePatch(memory, A(11693456uL), Original(11693456uL, NativeQteScopePatches.ResetOriginal), (ulong code, ulong _, ulong resume) => NativeQteScopePatches.BuildReset(code, nativeInputFeatures._qteScopeState, resume));
		_qtePatches = new NativeCodePatch[9] { _qteObserve, _qteReset, _qteMatch, _qte, _qtePredicate, _qteMash, _qteRepeat, _qteRepeatMode, _qteBranchMash };
		ulong A(ulong rva)
		{
			checked
			{
				if (addresses != null)
				{
					return addresses.ResolveAddress((uint)rva);
				}
				return moduleBase + rva;
			}
		}
		byte[] Original(ulong rva, byte[] template)
		{
			if (addresses != null)
			{
				return memory.ReadExact(A(rva), template.Length);
			}
			return template;
		}
	}

	public void Apply(bool autoQte, bool autoExecute)
	{
		if (autoExecute && !AutoExecuteAvailable)
		{
			throw new InvalidOperationException("当前游戏自动处决签名不可用");
		}
		if (autoQte == _autoQte && autoExecute == _autoExecute)
		{
			return;
		}
		Restore();
		if (!autoQte && !autoExecute)
		{
			return;
		}
		if (RetainedMemory)
		{
			throw new InvalidOperationException("上次输入调用尚未排空，请先完成停止连接再启用");
		}
		try
		{
			_qteObserve.Install();
			_memory.WriteExact(_qteScopeState + 288, BitConverter.GetBytes((ulong)(int)((autoQte ? 1u : 0u) | (uint)(autoExecute ? 2 : 0))));
			_memory.WriteExact(_qteScopeState + 296, BitConverter.GetBytes(_executeDirection));
			_memory.WriteExact(_qteScopeState + 304, BitConverter.GetBytes(_executeBlockedInput));
			_memory.WriteExact(_qteScopeState + 312, BitConverter.GetBytes(38212uL));
			_qteReset.Install();
			_qteMatch.Install();
			if (autoQte)
			{
				foreach (NativeCodePatch item in _qtePatches.Skip(3))
				{
					item.Install();
				}
			}
			_autoQte = autoQte;
			_autoExecute = autoExecute;
		}
		catch (Exception ex)
		{
			try
			{
				Restore();
			}
			catch (Exception ex2)
			{
				throw new AggregateException("输入安装失败且恢复未完成", ex, ex2);
			}
			throw;
		}
	}

	public void Restore()
	{
		List<Exception> list = new List<Exception>();
		if (_memory.IsAlive)
		{
			_qteObserve.SetParameter(0f);
		}
		foreach (NativeCodePatch item3 in _qtePatches.Reverse())
		{
			try
			{
				item3.Restore(allowPartialOwnWrite: false, releaseAllocation: false);
			}
			catch (Exception item)
			{
				list.Add(item);
			}
		}
		if (list.Count != 0)
		{
			throw new AggregateException("QTE恢复未完成，请再次停止重试", list);
		}
		foreach (NativeCodePatch item4 in from p in _qtePatches.Reverse()
			where p != _qteObserve
			select p)
		{
			try
			{
				item4.Restore();
			}
			catch (Exception item2)
			{
				list.Add(item2);
			}
		}
		if (list.Count != 0 || _qtePatches.Where((NativeCodePatch p) => p != _qteObserve).Any((NativeCodePatch p) => p.RetainedMemory))
		{
			throw new AggregateException("QTE调用仍在执行，保留提示状态；请再次停止重试", list);
		}
		_qteObserve.Restore();
		if (_qteObserve.RetainedMemory)
		{
			throw new IOException("QTE提示观察仍在执行，请再次停止重试");
		}
		_qteScopeState = 0uL;
		_autoQte = (_autoExecute = false);
	}

	public NativeQteStatus ReadQteStatus()
	{
		return new NativeQteStatus(AutoQte, NativeQtePatches.DecodeStatus(_qteMash.ReadDiagnosticData(8, 48)), NativeQtePatches.DecodeStatus(_qteRepeat.ReadDiagnosticData(8, 48)), NativeQtePatches.DecodeStatus(_qteRepeatMode.ReadDiagnosticData(8, 48)), NativeQtePatches.DecodeStatus(_qteBranchMash.ReadDiagnosticData(8, 48)), NativeQteScopePatches.DecodeStatus(_qteObserve.ReadDiagnosticData(48, 288)), AutoExecute);
	}
}
