namespace CottonTrainer.Defense.Hooking;

public sealed record NativeDefenseSite(ulong Address, ulong Target, byte[] Original, NativeDefenseSiteKind Kind, bool EntryPoint = false, bool TailJump = false, uint? SiteReferenceRva = null, uint? TargetReferenceRva = null);
