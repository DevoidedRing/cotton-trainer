namespace CottonTrainer.Defense.Hooking;

public sealed record HookCallSite(uint SiteRva, uint TargetRva, byte[] ExpectedBytes, NativeEventKind Kind, bool IsCall);
