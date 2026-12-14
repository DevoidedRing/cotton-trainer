using System.Collections.Generic;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense.Logging;

internal sealed record NativeProductCombatContextReceipt(string Schema, ulong TraceGeneration, IReadOnlyList<NativeExecutionTraceEvent> PreEvents, NativeProductDecisionPoll? DecisionPoll, NativeProductCombatContextQuality Quality);
