namespace CottonTrainer.Defense.Hooking;

public sealed record NativeWindowAudit(ulong Owner, ulong GameObject, ulong Collision, ulong MoveHash, ulong Target, ulong Epoch, uint Sequence, uint ReasonCode, uint CollisionFlags, uint CollisionCount, ulong HitFlags, ulong Context)
{
	public string Reason => ReasonCode switch
	{
		0u => "accepted", 
		1u => "not_enemy", 
		2u => "snapshot_unavailable", 
		3u => "attack_type_unclassified", 
		4u => "snapshot_not_owned", 
		5u => "hit_type_rejected", 
		6u => "reserved_legacy_context_rejection", 
		7u => "collision_flags_rejected", 
		8u => "target_mismatch", 
		9u => "game_object_unavailable", 
		10u => "ignore_partitions_always_hit", 
		11u => "only_hit_environment", 
		_ => "unknown", 
	};
}
