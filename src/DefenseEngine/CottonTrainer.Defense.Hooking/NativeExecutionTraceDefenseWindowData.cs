namespace CottonTrainer.Defense.Hooking;

public sealed record NativeExecutionTraceDefenseWindowData(ulong Context, ulong Branch, ulong Snapshot, ulong Target, float? OriginalOn, float? OriginalOff, float? EffectiveOn, float? EffectiveOff, float? Previous, float? Current, float? Contact, float? ProtectionOff, uint Action, uint Opened, uint Reason = 0u)
{
	public string ReasonName => Reason switch
	{
		1u => "context_mismatch", 
		2u => "invalid_interval", 
		3u => "protection_unavailable", 
		4u => "native_window_already_open", 
		5u => "cancel_window_opened", 
		_ => "unknown", 
	};
}
