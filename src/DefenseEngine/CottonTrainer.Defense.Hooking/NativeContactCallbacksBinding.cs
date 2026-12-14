namespace CottonTrainer.Defense.Hooking;

public sealed record NativeContactCallbacksBinding(ulong Dispatcher, ulong Component, ulong Module, ulong Filter);
