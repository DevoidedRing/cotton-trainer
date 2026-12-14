using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CottonTrainer.Defense.Logging;

internal sealed class ProductLogQuota
{
	private sealed class RootState
	{
		internal readonly string Root;

		internal readonly long MaxBytes;

		internal readonly int MaxFiles;

		internal readonly Dictionary<string, long> Files;

		internal long Bytes;

		internal bool Loaded;

		public RootState(string root, long maxBytes, int maxFiles)
		{
			Root = Path.GetFullPath(root);
			MaxBytes = maxBytes;
			MaxFiles = maxFiles;
			Files = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
		}
	}

	private static readonly ConcurrentDictionary<string, ProductLogQuota> Shared = new ConcurrentDictionary<string, ProductLogQuota>(StringComparer.OrdinalIgnoreCase);

	private readonly object _sync = new object();

	private readonly RootState _research;

	private readonly RootState _user;

	private ProductLogQuota(string researchRoot, string userRoot, long researchBytes, int researchFiles, long userBytes, int userFiles)
	{
		_research = new RootState(researchRoot, researchBytes, researchFiles);
		_user = new RootState(userRoot, userBytes, userFiles);
	}

	internal static ProductLogQuota ForRoots(string researchRoot, string userRoot)
	{
		return Shared.GetOrAdd(Path.GetFullPath(researchRoot) + "\0" + Path.GetFullPath(userRoot), (string _) => new ProductLogQuota(researchRoot, userRoot, 6291456L, 64, 2097152L, 16));
	}

	internal static ProductLogQuota CreateForTest(string researchRoot, string userRoot, long researchBytes, int researchFiles, long userBytes, int userFiles)
	{
		return new ProductLogQuota(researchRoot, userRoot, researchBytes, researchFiles, userBytes, userFiles);
	}

	internal bool TryReserve(string path, long additionalBytes)
	{
		return TryReserve(path, additionalBytes, replace: false);
	}

	internal bool TryReserveReplace(string path, long replacementBytes)
	{
		return TryReserve(path, replacementBytes, replace: true);
	}

	private bool TryReserve(string path, long bytes, bool replace)
	{
		if (bytes < 0)
		{
			throw new ArgumentOutOfRangeException("bytes");
		}
		string fullPath = Path.GetFullPath(path);
		RootState rootState;
		if (!IsOwnedProductPath(_research.Root, fullPath))
		{
			if (!IsOwnedProductPath(_user.Root, fullPath))
			{
				throw new InvalidOperationException("Product log quota cannot reserve outside its two product roots");
			}
			rootState = _user;
		}
		else
		{
			rootState = _research;
		}
		RootState rootState2 = rootState;
		long maxBytes = rootState2.MaxBytes;
		int maxFiles = rootState2.MaxFiles;
		long num = (Path.GetFileName(fullPath).StartsWith("CottonTrainer-ui-", StringComparison.OrdinalIgnoreCase) ? 1048576 : 5242880);
		lock (_sync)
		{
			EnsureLoaded(rootState2);
			long value;
			long num2 = (rootState2.Files.TryGetValue(fullPath, out value) ? value : 0);
			bool flag = rootState2.Files.ContainsKey(fullPath);
			long num3 = (replace ? (bytes - num2) : bytes);
			long num4 = (replace ? bytes : (num2 + bytes));
			if (num4 > num)
			{
				return false;
			}
			int num5 = rootState2.Files.Count + ((!flag) ? 1 : 0);
			long num6 = rootState2.Bytes + num3;
			if (num5 > maxFiles || num6 > maxBytes)
			{
				string[] array = (from file in rootState2.Files.Keys
					where !string.Equals(file, fullPath, StringComparison.OrdinalIgnoreCase)
					select (Path: file, LastWrite: SafeGetLastWriteTimeUtc(file)) into item
					orderby item.LastWrite
					select item.Path).ToArray();
				foreach (string text in array)
				{
					if (num5 <= maxFiles && num6 <= maxBytes)
					{
						break;
					}
					try
					{
						long num8 = rootState2.Files[text];
						File.Delete(text);
						rootState2.Files.Remove(text);
						rootState2.Bytes -= num8;
						num5--;
						num6 -= num8;
					}
					catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
					{
					}
				}
			}
			if (num5 > maxFiles || num6 > maxBytes)
			{
				return false;
			}
			rootState2.Files[fullPath] = num4;
			rootState2.Bytes = num6;
			return true;
		}
	}

	private static DateTime SafeGetLastWriteTimeUtc(string path)
	{
		try
		{
			return File.GetLastWriteTimeUtc(path);
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			return DateTime.MaxValue;
		}
	}

	internal void Forget(string path)
	{
		string fullPath = Path.GetFullPath(path);
		RootState rootState = (IsWithin(_research.Root, fullPath) ? _research : (IsWithin(_user.Root, fullPath) ? _user : null));
		if (rootState == null)
		{
			return;
		}
		lock (_sync)
		{
			if (rootState.Files.Remove(fullPath, out var value))
			{
				rootState.Bytes -= value;
			}
		}
	}

	private static void EnsureLoaded(RootState state)
	{
		if (state.Loaded)
		{
			return;
		}
		Directory.CreateDirectory(state.Root);
		foreach (string item in EnumerateOwned(state.Root).Where(IsOwnedLog))
		{
			long length = new FileInfo(item).Length;
			state.Files[item] = length;
			state.Bytes += length;
		}
		state.Loaded = true;
	}

	private static bool IsWithin(string root, string path)
	{
		string relativePath = Path.GetRelativePath(root, path);
		if (relativePath != "." && !Path.IsPathRooted(relativePath) && relativePath != ".." && !relativePath.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
		{
			return !relativePath.StartsWith(".." + Path.AltDirectorySeparatorChar, StringComparison.Ordinal);
		}
		return false;
	}

	private static bool IsOwnedProductPath(string root, string path)
	{
		if (!IsWithin(root, path) || !IsOwnedLog(path))
		{
			return false;
		}
		string[] array = Path.GetRelativePath(root, path).Split(new char[2]
		{
			Path.DirectorySeparatorChar,
			Path.AltDirectorySeparatorChar
		}, StringSplitOptions.RemoveEmptyEntries);
		if (array.Length != 1)
		{
			if (array.Length == 2)
			{
				return ProductLogPolicy.SidecarDirectories.Contains(array[0], StringComparer.OrdinalIgnoreCase);
			}
			return false;
		}
		return true;
	}

	private static IEnumerable<string> EnumerateOwned(string root)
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

	private static bool IsOwnedLog(string path)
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
}
