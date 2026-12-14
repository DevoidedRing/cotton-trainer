namespace CottonTrainer.Defense;

public sealed record ResolvedAddress(string Name, uint ReferenceRva, uint CurrentRva, ulong Address, string Section, string Kind);
