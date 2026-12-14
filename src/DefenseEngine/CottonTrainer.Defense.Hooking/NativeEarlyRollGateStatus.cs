using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeEarlyRollGateStatus(uint BudgetRevision, uint BudgetCount, ulong NextSourceGeneration, ulong NextAttemptId, ulong CapacityRejected, IReadOnlyList<NativeEarlyRollBudgetEntry> Sources, NativeEarlyRollCurrentAttempt CurrentAttempt, uint Revision, uint NextSlot, ulong Writes, ulong Overwrites, ulong CacheReplacements, IReadOnlyList<NativeEarlyRollGateReceipt> Receipts, ulong ReaderUnstable = 0uL, uint UnstableEntries = 0u);
