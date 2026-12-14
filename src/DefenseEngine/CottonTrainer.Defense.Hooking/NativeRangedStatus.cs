using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeRangedStatus(ulong Epoch, ulong Scans, ulong Dropped, ulong Requests, ulong Continuations, ulong Changes, ulong ActiveInput, ulong ActiveHandle, ulong ActiveSource, ulong ActiveSourceGameObject, ulong ActivePlayerGameObject, ulong RequestEpoch, uint Count, bool Complete, bool Holding, uint LastReason, IReadOnlyList<NativeRangedThreat> Threats, NativeRangedDodgeStatus? Dodge = null, NativeForecastStatus? Forecast = null, NativeOwnerlessArrowStatus? Ownerless = null);
