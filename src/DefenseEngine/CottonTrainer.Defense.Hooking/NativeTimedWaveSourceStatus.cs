namespace CottonTrainer.Defense.Hooking;

public sealed record NativeTimedWaveSourceStatus(int Slot, ulong Reference, ulong Instance, ulong Script, ulong Epoch, ulong DamageHandle, ulong DamageOwner, ulong DamageGameObject, ulong IssuedRequest, float? EmissionFirst, float? EmissionLast, float? ContactFirst, float? ContactLast, bool QueueJoined, uint ProducerKind = 0u)
{
	public string ProducerKindName => ProducerKind switch
	{
		0u => "sticky_bomb_script", 
		1u => "arrow_timed_payload", 
		2u => "concussion_end_effect", 
		_ => "unknown", 
	};

	public string ReferenceRole
	{
		get
		{
			if (ProducerKind != 2)
			{
				return "unknown";
			}
			return "parent_birth_sequence";
		}
	}

	public string InstanceRole => ProducerKind switch
	{
		0u => "script_instance", 
		1u => "arrow_instance", 
		2u => "parent_concussion_instance", 
		_ => "unknown", 
	};

	public string ScriptRole => ProducerKind switch
	{
		0u => "script_callback_owner", 
		1u => "arrow_configuration", 
		2u => "parent_concussion_config", 
		_ => "unknown", 
	};
}
