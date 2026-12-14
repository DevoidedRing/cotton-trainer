using System.Collections.Generic;

namespace CottonTrainer.Defense.Logging;

internal sealed record NativeProductDecisionPoll(string Association, ulong PollEpoch, uint FeatureMask, IReadOnlyList<NativeProductThreatDecision> Threats);
