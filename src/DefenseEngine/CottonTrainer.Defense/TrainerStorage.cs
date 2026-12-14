using System;
using System.IO;
using System.Text;
using System.Text.Json;

namespace CottonTrainer.Defense;

internal static class TrainerStorage
{
	private static readonly string SettingsPath = Path.Combine(Root, "settings.json");

	private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
	{
		WriteIndented = true
	};

	internal static string Root => TrainerPaths.UserDataDirectory;

	internal static TrainerSettings Load(string? path = null)
	{
		try
		{
			TrainerSettings trainerSettings = JsonSerializer.Deserialize<TrainerSettings>(File.ReadAllText(path ?? SettingsPath));
			if (trainerSettings != null)
			{
				trainerSettings.Validate();
				return trainerSettings;
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException || ex is ArgumentException) ? 1 : 0) != 0)
		{
		}
		return new TrainerSettings();
	}

	internal static void Save(TrainerSettings settings, string? path = null)
	{
		settings.Validate();
		string text = path ?? SettingsPath;
		string directoryName = Path.GetDirectoryName(text);
		if (!string.IsNullOrEmpty(directoryName))
		{
			Directory.CreateDirectory(directoryName);
		}
		string text2 = text + ".tmp-" + Guid.NewGuid().ToString("N");
		try
		{
			File.WriteAllText(text2, JsonSerializer.Serialize(settings, Options), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			File.Move(text2, text, overwrite: true);
		}
		finally
		{
			if (File.Exists(text2))
			{
				File.Delete(text2);
			}
		}
	}
}
