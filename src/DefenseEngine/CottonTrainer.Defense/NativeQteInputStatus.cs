namespace CottonTrainer.Defense;

public sealed record NativeQteInputStatus(ulong Calls, ulong AutomaticInputs, ulong LastOwner, ulong LastContext, ulong LastControl, ulong LastNativeResult);
