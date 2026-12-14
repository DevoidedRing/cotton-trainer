namespace CottonTrainer.Defense;

public sealed record NativeQteStatus(bool Enabled, NativeQteInputStatus Mash, NativeQteInputStatus Repeat, NativeQteInputStatus RepeatMode, NativeQteInputStatus? BranchMash = null, NativeQteScopeStatus? PromptScope = null, bool AutoExecuteEnabled = false);
