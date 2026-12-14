using CottonTrainer.Defense.Logging;

namespace CottonTrainer.Defense;

public sealed record TrainerControllerOptions
{
	public bool EnableLogging { get; init; } = true;

	public bool PersistSettings { get; init; } = true;

	public TrainerLoggingPolicy LoggingPolicy { get; init; }

	public string ClientName { get; init; } = "ui";

	public string? UserLogDirectory { get; init; }

	public string? ResearchLogDirectory { get; init; }

	public string? SettingsPath { get; init; }
}
