namespace CottonTrainer.Defense.Hooking;

public sealed record NativeDodgeBinding(ulong TransformReader, ulong TransformMode, ulong SideQuery, ulong SideSlot, ulong AttributeQuery, ulong MotionListGlobal, ulong DynamicRules, ulong FallbackActor, ulong CameraReader, ulong CameraGlobal, ulong ProfileQuery, ulong SideProfile, ulong SideAngle = 0uL, ulong SideFromAngle = 0uL);
