namespace CottonTrainer.Defense.Hooking;

public sealed record NativeArrowSamplerRecord(ulong Sequence, ulong ThreadId, ulong ScopeToken, ulong Identity, ulong Arrow, ulong Handle, ulong Source, ulong SourceGameObject, ulong Target, ulong Collision, ulong Arg0, ulong Arg1, ulong ReturnValue, NativeArrowSamplerKind Kind, uint CallsiteRva, uint Quality, uint DataLength, uint PredictBits, uint ResultBefore, uint ResultAfter, byte[] Raw, bool IdentityComplete, bool ScopeAvailable, bool SameHitProven = false, string IdentityStatus = "unknown");
