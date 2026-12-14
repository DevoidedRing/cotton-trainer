namespace CottonTrainer.Defense.Hooking;

public sealed record NativeMotionPreparationStatus(bool Bound, ulong Checks, ulong Rejected, ulong Epoch, uint Reason, uint Tags)
{
	public string ReasonName => Reason switch
	{
		0u => "ready_or_idle", 
		1u => "epoch_unpublished", 
		2u => "identity_changed", 
		3u => "input_unpublished", 
		4u => "producer_source_changed", 
		5u => "movement_unavailable", 
		6u => "native_evade_route_unavailable", 
		7u => "contact_unavailable", 
		_ => "unknown", 
	};
}
