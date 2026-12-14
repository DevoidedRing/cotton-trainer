namespace CottonTrainer.Defense.Hooking;

public sealed record NativeQueuedWaveBinding(ulong RadiusConstructor, ulong PlaneConstructor, ulong BoxConstructor, ulong AttachmentResolver, ulong PhysicsStepGlobal = 0uL);
