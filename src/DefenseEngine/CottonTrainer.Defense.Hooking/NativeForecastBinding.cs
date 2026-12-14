namespace CottonTrainer.Defense.Hooking;

public sealed record NativeForecastBinding(ulong RayPredict, ulong SpherePredict, ulong SourcePlayerKind, ulong Worlds, ulong HalfToFloat, ulong NormalizeWindow, ulong MoveAnimHash, ulong MoveAnimSpeed, ulong FindAnimation, ulong EvalWhen, ulong DecisionEval, ulong ArrowContactFilter = 0uL, ulong NormalizedClock = 0uL, ulong AnimationInfo = 0uL);
