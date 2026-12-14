namespace CottonTrainer.Defense.Hooking;

public sealed record NativeExplicitPhysicalBinding(ulong Registry, ulong GoActive, ulong RegisterModifier, ulong LookupModifier, ulong Immunity, ulong SourceItem, ulong LookupEntry);
