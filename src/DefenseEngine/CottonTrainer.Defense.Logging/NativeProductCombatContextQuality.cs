namespace CottonTrainer.Defense.Logging;

internal sealed record NativeProductCombatContextQuality(ulong Captured, ulong ReadThrough, ulong Dropped, ulong Lost, ulong ReadErrors, int PreEventCount, int PreWindowMilliseconds, bool IdentityComplete, bool SourceHistoryTruncated, bool SourceCacheMayHaveEvictedHistory, bool PreHistoryIncomplete, ulong SourceEvictions, long EstimatedCacheBytes, string PreEventOrder);
