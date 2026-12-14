using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeContactEntry(int Slot, ulong Epoch, ulong Source, ulong Collision, uint Sequence, uint Status, float? Remaining, float? Horizon, float? Delta, float? EarliestCollisionTime, ulong SourceBody, ulong TargetBody, uint SourcePart, uint TargetPart, uint Partition, uint Pairs, IReadOnlyList<float?> SourceWorld, IReadOnlyList<float?> Incoming, uint DirectionMode, ulong TargetPartFlags, uint EligibilityFlags = 0u, [property: JsonIgnore] NativeEarlyGeometry? EarlyGeometry = null)
{
	public string StatusName => Status switch
	{
		1u => "no_eligible_swept_contact", 
		2u => "native_velocity_contact_prediction", 
		3u => "native_wave_contact_prediction", 
		4u => "prepared_wave_contact_prediction", 
		5u => "native_beam_contact", 
		_ => "unavailable", 
	};
}
