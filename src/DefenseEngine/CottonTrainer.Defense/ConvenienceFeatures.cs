using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using CottonTrainer.Defense.Features;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense;

public sealed class ConvenienceFeatures
{
	public const uint HealthRva = 3946417u;

	public const uint SpeedRva = 3636672u;

	public const uint QteRva = 3688432u;

	public const uint QtePredicateRva = 3688448u;

	public const uint FovRva = 6890372u;

	public const uint CameraDistanceRva = 8533625u;

	public const uint CameraDistanceFrameTargetsRva = 8533563u;

	public const uint FovAlternatePatchOffset = 16u;

	private readonly PatchFeature _health;

	private readonly PatchFeature _speed;

	private readonly PatchFeature _fov;

	private readonly PatchFeature _cameraDistance;

	private readonly NativeInputFeatures _input;

	public static uint FovAlternateRva => 6890388u;

	public static byte[] HealthOriginal => Convert.FromHexString("F30F1097902B0000");

	public static byte[] SpeedOriginal => Convert.FromHexString("F30F11849EC0FF7703");

	public static byte[] QteOriginal => Convert.FromHexString("0FB60589B86303");

	public static byte[] QtePredicateOriginal => Convert.FromHexString("803D79B86303000F97C0");

	public static byte[] FovOriginal => Convert.FromHexString("F30F1081A0010000");

	public static byte[] FovAlternateOriginal => Convert.FromHexString("F30F1080EC000000");

	public static byte[] CameraDistanceOriginal => Convert.FromHexString("F30F104590");

	public static byte[] CameraDistanceFrameTargetsOriginal => Convert.FromHexString("F30F104D90");

	public ConvenienceSettings State => new ConvenienceSettings
	{
		FreezeHealth = _health.Enabled,
		SpeedAvailable = _speed.Available,
		SpeedEnabled = _speed.Enabled,
		SpeedMultiplier = _speed.Value,
		FovEnabled = _fov.Enabled,
		FovOffsetDegrees = _fov.Value,
		CameraDistanceEnabled = _cameraDistance.Enabled,
		CameraDistanceMultiplier = _cameraDistance.Value,
		AutoQte = _input.AutoQte,
		AutoExecute = _input.AutoExecute,
		AutoExecuteAvailable = _input.AutoExecuteAvailable
	};

	public bool RetainedMemory
	{
		get
		{
			if (!_health.RetainedMemory && !_speed.RetainedMemory && !_fov.RetainedMemory && !_cameraDistance.RetainedMemory)
			{
				return _input.RetainedMemory;
			}
			return true;
		}
	}

	public ConvenienceFeatures(WindowsHookMemory memory, ulong moduleBase, Func<string, ulong>? nativeFunction = null)
		: this(memory, moduleBase, null, nativeFunction)
	{
	}

	public ConvenienceFeatures(WindowsHookMemory memory, ResolvedGameAddresses addresses, Func<string, ulong>? nativeFunction = null)
		: this(memory, (addresses ?? throw new ArgumentNullException("addresses")).ModuleBase, addresses, nativeFunction)
	{
	}

	private ConvenienceFeatures(WindowsHookMemory memory, ulong moduleBase, ResolvedGameAddresses? addresses, Func<string, ulong>? nativeFunction)
	{
		_health = new PatchFeature("锁定生命", 1f, new NativeCodePatch(memory, A(3946417uL), Original(3946417uL, HealthOriginal), BuildHealth));
		_speed = new PatchFeature("变速", 1f, (addresses != null) ? ((!addresses.TryGet(3636672u, out ResolvedAddress address)) ? Array.Empty<NativeCodePatch>() : new NativeCodePatch[1]
		{
			new NativeCodePatch(memory, address.Address, memory.ReadExact(address.Address, SpeedOriginal.Length), BuildSpeed)
		}) : new NativeCodePatch[1]
		{
			new NativeCodePatch(memory, A(3636672uL), SpeedOriginal, BuildSpeed)
		});
		ulong num = A(6890372uL);
		ulong address2 = checked(num + 16);
		_fov = new PatchFeature("FOV", 0f, new NativeCodePatch(memory, num, Original(6890372uL, FovOriginal), BuildFov), new NativeCodePatch(memory, address2, (addresses == null) ? FovAlternateOriginal : memory.ReadExact(address2, FovAlternateOriginal.Length), BuildFovAlternate));
		_cameraDistance = new PatchFeature("相机距离", 1.5f, new NativeCodePatch(memory, A(8533625uL), Original(8533625uL, CameraDistanceOriginal), BuildCameraDistance), new NativeCodePatch(memory, A(8533563uL), Original(8533563uL, CameraDistanceFrameTargetsOriginal), BuildCameraDistanceFrameTargets));
		_input = new NativeInputFeatures(memory, moduleBase, addresses, nativeFunction);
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

	public void Apply(ConvenienceSettings settings)
	{
		settings.Validate();
		if (settings.SpeedEnabled && !_speed.Available)
		{
			throw new InvalidOperationException("当前游戏变速签名不可用；连接和其他便利功能仍可使用");
		}
		if (settings.AutoExecute && !_input.AutoExecuteAvailable)
		{
			throw new InvalidOperationException("当前游戏自动处决签名不可用");
		}
		if (_health.Enabled != settings.FreezeHealth)
		{
			_health.Apply(settings.FreezeHealth);
		}
		if (_speed.Enabled != settings.SpeedEnabled || _speed.Value != settings.SpeedMultiplier)
		{
			_speed.Apply(settings.SpeedEnabled, settings.SpeedMultiplier);
		}
		_input.Apply(settings.AutoQte, settings.AutoExecute);
		if (_fov.Enabled != settings.FovEnabled || _fov.Value != settings.FovOffsetDegrees)
		{
			_fov.Apply(settings.FovEnabled, settings.FovOffsetDegrees);
		}
		if (_cameraDistance.Enabled != settings.CameraDistanceEnabled || _cameraDistance.Value != settings.CameraDistanceMultiplier)
		{
			_cameraDistance.Apply(settings.CameraDistanceEnabled, settings.CameraDistanceMultiplier);
		}
	}

	public void ApplyFeature(TrainerFeatureId id, ConvenienceSettings settings)
	{
		ArgumentNullException.ThrowIfNull(settings, "settings");
		switch (id)
		{
		case TrainerFeatureId.FreezeHealth:
			_health.Apply(settings.FreezeHealth);
			break;
		case TrainerFeatureId.Speed:
			FeatureValueRules.Validate(id, settings.SpeedMultiplier);
			_speed.Apply(settings.SpeedEnabled, settings.SpeedMultiplier);
			break;
		case TrainerFeatureId.Fov:
			FeatureValueRules.Validate(id, settings.FovOffsetDegrees);
			_fov.Apply(settings.FovEnabled, settings.FovOffsetDegrees);
			break;
		case TrainerFeatureId.CameraDistance:
			FeatureValueRules.Validate(id, settings.CameraDistanceMultiplier);
			_cameraDistance.Apply(settings.CameraDistanceEnabled, settings.CameraDistanceMultiplier);
			break;
		case TrainerFeatureId.AutoQte:
			_input.Apply(settings.AutoQte, _input.AutoExecute);
			break;
		case TrainerFeatureId.AutoExecute:
			_input.Apply(_input.AutoQte, settings.AutoExecute);
			break;
		default:
			throw new ArgumentException("此功能不属于便利模块", "id");
		}
	}

	public void RestoreAll()
	{
		List<Exception> list = new List<Exception>();
		PatchFeature[] array = new PatchFeature[4] { _health, _fov, _cameraDistance, _speed };
		foreach (PatchFeature patchFeature in array)
		{
			try
			{
				patchFeature.Restore();
			}
			catch (Exception item)
			{
				list.Add(item);
			}
		}
		try
		{
			_input.Restore();
		}
		catch (Exception item2)
		{
			list.Add(item2);
		}
		if (list.Count != 0)
		{
			throw new AggregateException("辅助功能恢复未完成，请再次停止重试", list);
		}
	}

	public NativeQteStatus ReadQteStatus()
	{
		return _input.ReadQteStatus();
	}

	public static byte[] BuildHealth(ulong code, ulong data, ulong resume)
	{
		byte[] array = Convert.FromHexString("F30F1187902B0000F30F1097902B0000");
		byte[] array2 = array;
		byte[] array3 = NativeCodePatch.Jump(code + (ulong)array.Length, resume);
		int num = 0;
		byte[] array4 = new byte[array2.Length + array3.Length];
		ReadOnlySpan<byte> readOnlySpan = new ReadOnlySpan<byte>(array2);
		readOnlySpan.CopyTo(new Span<byte>(array4).Slice(num, readOnlySpan.Length));
		num += readOnlySpan.Length;
		ReadOnlySpan<byte> readOnlySpan2 = new ReadOnlySpan<byte>(array3);
		readOnlySpan2.CopyTo(new Span<byte>(array4).Slice(num, readOnlySpan2.Length));
		num += readOnlySpan2.Length;
		return array4;
	}

	public static byte[] BuildSpeed(ulong code, ulong data, ulong resume)
	{
		byte[] array = Convert.FromHexString("9C4883FB037408F30F5905000000009DF30F11849EC0FF7703");
		BinaryPrimitives.WriteInt32LittleEndian(array.AsSpan(11, 4), checked((int)((long)data - (long)code - 15)));
		byte[] array2 = array;
		byte[] array3 = NativeCodePatch.Jump(code + (ulong)array.Length, resume);
		int num = 0;
		byte[] array4 = new byte[array2.Length + array3.Length];
		ReadOnlySpan<byte> readOnlySpan = new ReadOnlySpan<byte>(array2);
		readOnlySpan.CopyTo(new Span<byte>(array4).Slice(num, readOnlySpan.Length));
		num += readOnlySpan.Length;
		ReadOnlySpan<byte> readOnlySpan2 = new ReadOnlySpan<byte>(array3);
		readOnlySpan2.CopyTo(new Span<byte>(array4).Slice(num, readOnlySpan2.Length));
		num += readOnlySpan2.Length;
		return array4;
	}

	public static byte[] BuildFov(ulong code, ulong data, ulong resume)
	{
		return BuildFovReturn(code, data, resume, "F30F1081A0010000");
	}

	public static byte[] BuildFovAlternate(ulong code, ulong data, ulong resume)
	{
		return BuildFovReturn(code, data, resume, "F30F1080EC000000");
	}

	private static byte[] BuildFovReturn(ulong code, ulong data, ulong resume, string originalLoad)
	{
		byte[] array = Convert.FromHexString(originalLoad + "F30F580500000000F30F5F0500000000F30F5D0500000000");
		BinaryPrimitives.WriteInt32LittleEndian(array.AsSpan(12, 4), checked((int)((long)data - (long)code - 16)));
		BinaryPrimitives.WriteInt32LittleEndian(array.AsSpan(20, 4), 13);
		BinaryPrimitives.WriteInt32LittleEndian(array.AsSpan(28, 4), 9);
		List<byte> list = new List<byte>();
		list.AddRange(array);
		list.AddRange(NativeCodePatch.Jump(code + 32, resume));
		list.AddRange(BitConverter.GetBytes(5f));
		list.AddRange(BitConverter.GetBytes(160f));
		return list.ToArray();
	}

	public static byte[] BuildCameraDistance(ulong code, ulong data, ulong resume)
	{
		byte[] array = Convert.FromHexString("F30F104590F30F590500000000");
		BinaryPrimitives.WriteInt32LittleEndian(array.AsSpan(9, 4), checked((int)((long)data - (long)code - 13)));
		byte[] array2 = array;
		byte[] array3 = NativeCodePatch.Jump(code + (ulong)array.Length, resume);
		int num = 0;
		byte[] array4 = new byte[array2.Length + array3.Length];
		ReadOnlySpan<byte> readOnlySpan = new ReadOnlySpan<byte>(array2);
		readOnlySpan.CopyTo(new Span<byte>(array4).Slice(num, readOnlySpan.Length));
		num += readOnlySpan.Length;
		ReadOnlySpan<byte> readOnlySpan2 = new ReadOnlySpan<byte>(array3);
		readOnlySpan2.CopyTo(new Span<byte>(array4).Slice(num, readOnlySpan2.Length));
		num += readOnlySpan2.Length;
		return array4;
	}

	public static byte[] BuildCameraDistanceFrameTargets(ulong code, ulong data, ulong resume)
	{
		byte[] array = Convert.FromHexString("F30F104D90F30F590D00000000");
		BinaryPrimitives.WriteInt32LittleEndian(array.AsSpan(9, 4), checked((int)((long)data - (long)code - 13)));
		byte[] array2 = array;
		byte[] array3 = NativeCodePatch.Jump(code + (ulong)array.Length, resume);
		int num = 0;
		byte[] array4 = new byte[array2.Length + array3.Length];
		ReadOnlySpan<byte> readOnlySpan = new ReadOnlySpan<byte>(array2);
		readOnlySpan.CopyTo(new Span<byte>(array4).Slice(num, readOnlySpan.Length));
		num += readOnlySpan.Length;
		ReadOnlySpan<byte> readOnlySpan2 = new ReadOnlySpan<byte>(array3);
		readOnlySpan2.CopyTo(new Span<byte>(array4).Slice(num, readOnlySpan2.Length));
		num += readOnlySpan2.Length;
		return array4;
	}
}
