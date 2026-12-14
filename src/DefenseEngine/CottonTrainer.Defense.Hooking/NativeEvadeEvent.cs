using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeEvadeEvent(ulong Sequence, ulong Epoch, ulong Target, ulong Modifier, ulong HitFlags, ulong Result, ulong ActiveMoveHash, uint Flags, uint ModifierType, uint AngleCount, float? FailAngle, bool UsesFacing, float?[] Incoming, float?[] SourceWorld, float?[] PlayerWorld, float?[] Heading, IReadOnlyList<NativeEvadeAngle> Angles)
{
	public string ObservationSource => (Flags & 0xF00) switch
	{
		256u => "direction_preview", 
		512u => "concussion_contact", 
		1024u => "arrow_contact", 
		2048u => "beam_contact", 
		0u => "ordinary_contact", 
		_ => "unknown", 
	};

	public bool ForceAngleRejected => (Flags & 0x1000) != 0;

	public bool ForceAngleCovered => (Flags & 0x2000) != 0;

	public bool ForceModifierUnavailable => (Flags & 0x4000) != 0;

	public bool ForceContactUnmatched => (Flags & 0x8000) != 0;

	public bool ForceActualConsumerCovered => (Flags & 0x10000) != 0;
}
