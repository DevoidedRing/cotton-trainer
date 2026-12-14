using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CottonTrainer.Defense.Logging;

public static class TrainerLogPaths
{
	public static string UserDataDirectory => TrainerPaths.UserDataDirectory;

	public static string UserLogDirectory => Path.Combine(UserDataDirectory, "Logs");

	public static string ProductUserLogDirectory => Path.Combine(UserLogDirectory, "product");

	public static string ResearchLogDirectory => ResolveResearchLogDirectory(AppContext.BaseDirectory);

	public static string ProductResearchLogDirectory => Path.Combine(ResearchLogDirectory, "product");

	public static IReadOnlyList<string> ProductSupportLogFiles()
	{
		return EnumerateProductSupportLogFiles(ProductUserLogDirectory, ProductResearchLogDirectory);
	}

	internal static IReadOnlyList<string> EnumerateProductSupportLogFiles(string userRoot, string researchRoot, int maximumFiles = 100)
	{
		ArgumentOutOfRangeException.ThrowIfLessThan(maximumFiles, 1, "maximumFiles");
		return EnumerateProductSupportRoot(userRoot).Concat(EnumerateProductSupportRoot(researchRoot)).Where(IsProductSupportLog).Distinct<string>(StringComparer.OrdinalIgnoreCase)
			.OrderByDescending(File.GetLastWriteTimeUtc)
			.ThenByDescending<string, string>(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
			.Take(maximumFiles)
			.ToArray();
	}

	private static IEnumerable<string> EnumerateProductSupportRoot(string root)
	{
		if (!Directory.Exists(root))
		{
			yield break;
		}
		foreach (string item in Directory.EnumerateFiles(root, "*", SearchOption.TopDirectoryOnly))
		{
			yield return item;
		}
		string[] sidecarDirectories = ProductLogPolicy.SidecarDirectories;
		foreach (string path in sidecarDirectories)
		{
			string path2 = Path.Combine(root, path);
			if (!Directory.Exists(path2) || (File.GetAttributes(path2) & FileAttributes.ReparsePoint) != FileAttributes.None)
			{
				continue;
			}
			foreach (string item2 in Directory.EnumerateFiles(path2, "*", SearchOption.TopDirectoryOnly))
			{
				yield return item2;
			}
		}
	}

	private static bool IsProductSupportLog(string path)
	{
		string fileName = Path.GetFileName(path);
		bool flag;
		switch (Path.GetExtension(path))
		{
		case ".log":
		case ".jsonl":
		case ".json":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			if (!fileName.StartsWith("CottonTrainer-", StringComparison.OrdinalIgnoreCase))
			{
				return fileName.StartsWith("native-", StringComparison.OrdinalIgnoreCase);
			}
			return true;
		}
		return false;
	}

	public static string ResolveResearchLogDirectory(string applicationBaseDirectory)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(applicationBaseDirectory, "applicationBaseDirectory");
		string fullPath = Path.GetFullPath(applicationBaseDirectory);
		string text = Path.Combine(fullPath, "Projects", "Auto Defense", ".agent-local");
		if (Directory.Exists(text))
		{
			return Path.Combine(text, "research-logs");
		}
		for (DirectoryInfo directoryInfo = new DirectoryInfo(fullPath); directoryInfo != null; directoryInfo = directoryInfo.Parent)
		{
			if (string.Equals(directoryInfo.Name, "Auto Defense", StringComparison.OrdinalIgnoreCase))
			{
				string text2 = Path.Combine(directoryInfo.FullName, ".agent-local");
				string path = Path.Combine(directoryInfo.FullName, ".workspace");
				if (Directory.Exists(text2) || Directory.Exists(path) || string.Equals(directoryInfo.Parent?.Name, "Projects", StringComparison.OrdinalIgnoreCase))
				{
					return Path.Combine(text2, "research-logs");
				}
			}
			if (string.Equals(directoryInfo.Name, ".workspace", StringComparison.OrdinalIgnoreCase) && directoryInfo.Parent != null)
			{
				DirectoryInfo parent = directoryInfo.Parent;
				if (string.Equals(parent.Name, "Auto Defense", StringComparison.OrdinalIgnoreCase))
				{
					return Path.Combine(parent.FullName, ".agent-local", "research-logs");
				}
			}
		}
		return Path.Combine(UserDataDirectory, "ResearchLogs");
	}
}
