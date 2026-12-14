using System;
using System.Collections.Generic;
using System.Linq;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense.Features;

internal sealed class PatchFeature
{
	private readonly string _003Cname_003EP;

	private readonly NativeCodePatch[] _003Cpatches_003EP;

	public float Value { get; private set; }

	public bool Available => _003Cpatches_003EP.Length != 0;

	public bool Enabled
	{
		get
		{
			if (Available)
			{
				return _003Cpatches_003EP.All((NativeCodePatch p) => p.Installed);
			}
			return false;
		}
	}

	public bool RetainedMemory => _003Cpatches_003EP.Any((NativeCodePatch p) => p.RetainedMemory);

	public PatchFeature(string name, float initialValue, params NativeCodePatch[] patches)
	{
		_003Cname_003EP = name;
		_003Cpatches_003EP = patches;
		Value = initialValue;
	}

	public void Apply(bool enabled, float value = 1f)
	{
		if (enabled && !Available)
		{
			throw new InvalidOperationException("当前游戏" + _003Cname_003EP + "签名不可用");
		}
		if (!enabled)
		{
			Restore();
			Value = value;
			return;
		}
		try
		{
			NativeCodePatch[] array = _003Cpatches_003EP;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].Install(value);
			}
			Value = value;
		}
		catch (Exception ex)
		{
			try
			{
				Restore();
			}
			catch (Exception ex2)
			{
				throw new AggregateException(_003Cname_003EP + "安装失败且恢复未完成", ex, ex2);
			}
			throw;
		}
	}

	public void Restore()
	{
		List<Exception> list = new List<Exception>();
		foreach (NativeCodePatch item2 in _003Cpatches_003EP.Reverse())
		{
			try
			{
				item2.Restore();
			}
			catch (Exception item)
			{
				list.Add(item);
			}
		}
		if (list.Count != 0)
		{
			throw new AggregateException(_003Cname_003EP + "恢复未完成，请再次停止重试", list);
		}
	}
}
