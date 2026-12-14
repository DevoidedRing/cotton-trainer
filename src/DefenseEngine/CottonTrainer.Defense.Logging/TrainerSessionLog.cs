using System;
using System.Buffers;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CottonTrainer.Defense.Logging;

public sealed class TrainerSessionLog : IDisposable
{
	private sealed class RotatingWriter : IDisposable
	{
		private readonly string _directory;

		private readonly string _stem;

		private readonly string _extension;

		private readonly string _prefix;

		private readonly int _max;

		private readonly int _retain;

		private readonly bool _bom;

		private readonly bool _product;

		private readonly ProductLogQuota? _quota;

		private int _part = 1;

		private long _quotaRetryAt;

		private FileStream? _stream;

		private FileStream? _activeMarker;

		private StreamWriter? _writer;

		private bool _stopped;

		private ArrayBufferWriter<byte>? _jsonBuffer;

		public string CurrentPath { get; private set; } = string.Empty;

		public RotatingWriter(string path, string prefix, int max, int retain, bool bom, TrainerLoggingPolicy policy, ProductLogQuota? quota)
		{
			_directory = Path.GetDirectoryName(path);
			_stem = Path.GetFileNameWithoutExtension(path);
			_extension = Path.GetExtension(path);
			_prefix = prefix;
			_max = max;
			_retain = retain;
			_bom = bom;
			_product = policy == TrainerLoggingPolicy.Product;
			_quota = quota;
			Directory.CreateDirectory(_directory);
			Prune();
			Open();
		}

		private string PathFor(int part)
		{
			return Path.Combine(_directory, (part == 1) ? (_stem + _extension) : $"{_stem}-part{part:00}{_extension}");
		}

		private void Open()
		{
			string text = PathFor(_part);
			if (_product && _quota != null && !_quota.TryReserve(text, _bom ? 3 : 0))
			{
				_stopped = true;
				_quotaRetryAt = Environment.TickCount64 + 1000;
				return;
			}
			if (_activeMarker == null)
			{
				_activeMarker = new FileStream(Path.Combine(_directory, _stem + _extension + ".active"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
			}
			FileStream fileStream = new FileStream(text, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
			try
			{
				if (_bom)
				{
					fileStream.Write(new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetPreamble());
					fileStream.Flush();
				}
				_writer = new StreamWriter(fileStream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), 4096);
				_stream = fileStream;
				CurrentPath = text;
				_stopped = false;
				_quotaRetryAt = 0L;
			}
			catch
			{
				fileStream.Dispose();
				throw;
			}
		}

		public void Write(string text)
		{
			WriteLine(Fit(text));
		}

		public void WriteJson(object value)
		{
			ArrayBufferWriter<byte> arrayBufferWriter = _jsonBuffer ?? (_jsonBuffer = new ArrayBufferWriter<byte>(4096));
			SerializeJson(arrayBufferWriter, value);
			int num = arrayBufferWriter.WrittenCount + 1;
			if (num > _max)
			{
				SerializeJson(arrayBufferWriter, new
				{
					kind = "truncated",
					originalBytes = num,
					omitted = true
				});
			}
			arrayBufferWriter.GetSpan(1)[0] = 10;
			arrayBufferWriter.Advance(1);
			WriteUtf8Line(arrayBufferWriter.WrittenSpan);
		}

		private static void SerializeJson(ArrayBufferWriter<byte> buffer, object value)
		{
			buffer.ResetWrittenCount();
			using Utf8JsonWriter writer = new Utf8JsonWriter(buffer);
			JsonSerializer.Serialize(writer, value);
		}

		private bool PrepareWrite(int bytes)
		{
			if (_product && _writer == null && Environment.TickCount64 >= _quotaRetryAt)
			{
				_stopped = false;
				Open();
			}
			if (_writer != null && !_stopped)
			{
				return Ensure(bytes);
			}
			return false;
		}

		private void WriteLine(string line)
		{
			try
			{
				if (PrepareWrite(Encoding.UTF8.GetByteCount(line)))
				{
					_writer.Write(line);
					_writer.Flush();
				}
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ObjectDisposedException) ? 1 : 0) != 0)
			{
				try
				{
					DisposeCurrent();
				}
				catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
				{
				}
				throw;
			}
		}

		private void WriteUtf8Line(ReadOnlySpan<byte> line)
		{
			try
			{
				if (PrepareWrite(line.Length))
				{
					_stream.Write(line);
					_stream.Flush();
				}
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ObjectDisposedException) ? 1 : 0) != 0)
			{
				try
				{
					DisposeCurrent();
				}
				catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
				{
				}
				throw;
			}
		}

		private string Fit(string text)
		{
			string newLine = Environment.NewLine;
			int num = _max - (_bom ? 3 : 0);
			string text2 = text + newLine;
			if (Encoding.UTF8.GetByteCount(text2) <= num)
			{
				return text2;
			}
			int num2 = Math.Max(0, num - Encoding.UTF8.GetByteCount(" [truncated]" + newLine));
			StringBuilder stringBuilder = new StringBuilder();
			int num3 = 0;
			foreach (Rune item in text.EnumerateRunes())
			{
				int byteCount = Encoding.UTF8.GetByteCount(item.ToString());
				if (num3 + byteCount > num2)
				{
					break;
				}
				stringBuilder.Append(item.ToString());
				num3 += byteCount;
			}
			return stringBuilder.ToString() + " [truncated]" + newLine;
		}

		private bool Ensure(int byteCount)
		{
			if (_stream.Length + byteCount <= _max)
			{
				if (_product && _quota != null && !_quota.TryReserve(CurrentPath, byteCount))
				{
					return false;
				}
				return true;
			}
			DisposeCurrent();
			_part++;
			if (_product)
			{
				PruneCurrentSessionParts();
			}
			Prune();
			Open();
			if (_writer == null || _stream.Length + byteCount > _max || (_product && _quota != null && !_quota.TryReserve(CurrentPath, byteCount)))
			{
				_stopped = true;
				_quotaRetryAt = Environment.TickCount64 + 1000;
				DisposeCurrent();
				return false;
			}
			return true;
		}

		private void DisposeCurrent()
		{
			StreamWriter? writer = _writer;
			_writer = null;
			_stream = null;
			writer?.Dispose();
		}

		private void Prune()
		{
			if (_product)
			{
				try
				{
					PruneStaleMarkers();
					return;
				}
				catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
				{
					return;
				}
			}
			try
			{
				Regex ownedName = new Regex("^" + Regex.Escape(_prefix) + "\\d{8}-\\d{6}-(\\d+)(?:-(\\d+))?-[a-f0-9]{6}(-part\\d+)?" + Regex.Escape(_extension) + "$", RegexOptions.CultureInvariant);
				string[] source = (from f in Directory.EnumerateFiles(_directory, _prefix + "*" + _extension)
					where ownedName.IsMatch(Path.GetFileName(f)) && (_stream == null || !string.Equals(f, CurrentPath, StringComparison.OrdinalIgnoreCase)) && (SessionStem(f) == _stem || !IsActiveOwnedSession(f, ownedName))
					select f).OrderByDescending(File.GetLastWriteTimeUtc).ThenByDescending(Path.GetFileName).ToArray();
				string[] keep = source.Take(Math.Max(0, _retain - 1)).ToArray();
				foreach (string item in source.Where((string f) => !keep.Contains(f, StringComparer.OrdinalIgnoreCase)))
				{
					try
					{
						File.Delete(item);
					}
					catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
					{
					}
				}
			}
			catch (Exception ex3) when (((ex3 is IOException || ex3 is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
			}
		}

		private static bool IsActiveOwnedSession(string file, Regex ownedName)
		{
			Match match = ownedName.Match(Path.GetFileName(file));
			if (!match.Success)
			{
				return false;
			}
			string text = Path.GetFileNameWithoutExtension(file);
			if (match.Groups[3].Success && match.Groups[3].Length != 0)
			{
				string text2 = text;
				int length = match.Groups[3].Length;
				text = text2.Substring(0, text2.Length - length);
			}
			string path = Path.Combine(Path.GetDirectoryName(file), text + Path.GetExtension(file) + ".active");
			if (!File.Exists(path))
			{
				path = Path.Combine(Path.GetDirectoryName(file), text + ".active");
			}
			if (File.Exists(path))
			{
				try
				{
					using FileStream fileStream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
					fileStream.Dispose();
					File.Delete(path);
					return false;
				}
				catch (IOException)
				{
					return true;
				}
				catch (UnauthorizedAccessException)
				{
					return true;
				}
			}
			if (match.Groups[2].Success)
			{
				return false;
			}
			if (!int.TryParse(match.Groups[1].Value, out var result))
			{
				return true;
			}
			try
			{
				using (Process.GetProcessById(result))
				{
					return true;
				}
			}
			catch (ArgumentException)
			{
				return false;
			}
			catch (InvalidOperationException)
			{
				return false;
			}
			catch (Win32Exception)
			{
				return true;
			}
		}

		private void PruneStaleMarkers()
		{
			foreach (string item in Directory.EnumerateFiles(_directory, _prefix + "*.active"))
			{
				try
				{
					using (new FileStream(item, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
					{
					}
					File.Delete(item);
				}
				catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
				{
				}
			}
		}

		private void PruneCurrentSessionParts()
		{
			foreach (var item in (from path in Directory.EnumerateFiles(_directory, _stem + "*" + _extension)
				select (Path: path, Number: SessionPartNumber(path)) into item
				orderby item.Number descending
				select item).ToArray().Skip(Math.Max(0, _retain - 1)))
			{
				if (!string.Equals(item.Path, CurrentPath, StringComparison.OrdinalIgnoreCase))
				{
					try
					{
						File.Delete(item.Path);
						_quota?.Forget(item.Path);
					}
					catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
					{
					}
				}
			}
		}

		private int SessionPartNumber(string path)
		{
			string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(path);
			if (string.Equals(fileNameWithoutExtension, _stem, StringComparison.OrdinalIgnoreCase))
			{
				return 1;
			}
			Match match = Regex.Match(fileNameWithoutExtension, "^" + Regex.Escape(_stem) + "-part(\\d+)$", RegexOptions.CultureInvariant);
			if (!match.Success || !int.TryParse(match.Groups[1].Value, out var result))
			{
				return 0;
			}
			return result;
		}

		private static string SessionStem(string file)
		{
			string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(file);
			Match match = Regex.Match(fileNameWithoutExtension, "-part\\d+$", RegexOptions.CultureInvariant);
			if (!match.Success)
			{
				return fileNameWithoutExtension;
			}
			string text = fileNameWithoutExtension;
			int length = match.Length;
			return text.Substring(0, text.Length - length);
		}

		public void Dispose()
		{
			DisposeCurrent();
			FileStream? activeMarker = _activeMarker;
			_activeMarker = null;
			activeMarker?.Dispose();
			try
			{
				if (CurrentPath.Length != 0)
				{
					File.Delete(Path.Combine(_directory, _stem + _extension + ".active"));
				}
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
			}
		}
	}

	private readonly object _sync = new object();

	private readonly RotatingWriter? _human;

	private readonly RotatingWriter? _research;

	private readonly string _userInitialPath;

	private readonly string _researchInitialPath;

	private readonly ProductLogQuota? _productQuota;

	private bool _closed;

	public string UserLogPath => _human?.CurrentPath ?? _userInitialPath;

	public string ResearchLogPath => _research?.CurrentPath ?? _researchInitialPath;

	public string? LastError { get; private set; }

	public TrainerSessionLog(string clientName = "ui", string? userDirectory = null, string? researchDirectory = null, int maximumFileBytes = 8388608, int maximumRetainedFiles = 8, TrainerLoggingPolicy policy = TrainerLoggingPolicy.Diagnostic)
		: this(null, clientName, userDirectory, researchDirectory, maximumFileBytes, maximumRetainedFiles, policy)
	{
	}

	internal TrainerSessionLog(ProductLogQuota? productQuota, string clientName = "ui", string? userDirectory = null, string? researchDirectory = null, int maximumFileBytes = 8388608, int maximumRetainedFiles = 8, TrainerLoggingPolicy policy = TrainerLoggingPolicy.Diagnostic)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(clientName, "clientName");
		if (maximumFileBytes < 128)
		{
			throw new ArgumentOutOfRangeException("maximumFileBytes");
		}
		if (maximumRetainedFiles < 1)
		{
			throw new ArgumentOutOfRangeException("maximumRetainedFiles");
		}
		string text = new string(clientName.Where(delegate(char c)
		{
			bool flag = char.IsLetterOrDigit(c);
			if (!flag)
			{
				bool flag2 = ((c == '-' || c == '_') ? true : false);
				flag = flag2;
			}
			return flag;
		}).ToArray());
		if (text.Length == 0)
		{
			text = "client";
		}
		if (policy == TrainerLoggingPolicy.Product)
		{
			maximumFileBytes = 1048576;
			maximumRetainedFiles = 4;
		}
		string value = DateTime.Now.ToString("yyyyMMdd-HHmmss");
		long ticks = Process.GetCurrentProcess().StartTime.ToUniversalTime().Ticks;
		string text2 = $"CottonTrainer-{text}-{value}-{Environment.ProcessId}-{ticks}-{Guid.NewGuid().ToString("N").Substring(0, 6)}";
		string text3 = userDirectory ?? ((policy == TrainerLoggingPolicy.Product) ? TrainerLogPaths.ProductUserLogDirectory : TrainerLogPaths.UserLogDirectory);
		string text4 = researchDirectory ?? ((policy == TrainerLoggingPolicy.Product) ? TrainerLogPaths.ProductResearchLogDirectory : TrainerLogPaths.ResearchLogDirectory);
		_productQuota = ((policy == TrainerLoggingPolicy.Product) ? (productQuota ?? ProductLogQuota.ForRoots(text4, text3)) : null);
		_userInitialPath = Path.Combine(text3, text2 + ".log");
		_researchInitialPath = Path.Combine(text4, text2 + ".jsonl");
		string prefix = "CottonTrainer-" + text + "-";
		_human = TryCreate(_userInitialPath, prefix, maximumFileBytes, maximumRetainedFiles, bom: true, policy, _productQuota);
		_research = TryCreate(_researchInitialPath, prefix, maximumFileBytes, maximumRetainedFiles, bom: false, policy, _productQuota);
		Event("session_started", new
		{
			pid = Environment.ProcessId,
			client = text,
			date = DateTimeOffset.Now,
			runtimeVersion = RuntimeInformation.FrameworkDescription,
			os = RuntimeInformation.OSDescription,
			architecture = RuntimeInformation.ProcessArchitecture.ToString(),
			version = (typeof(TrainerSessionLog).Assembly.GetName().Version?.ToString() ?? "unknown")
		});
		Message($"会话启动 pid={Environment.ProcessId} client={text}");
	}

	public void Message(string text)
	{
		if (text == null)
		{
			return;
		}
		lock (_sync)
		{
			if (!_closed)
			{
				Try(delegate
				{
					_human?.Write(text);
				}, "human message");
				Try(delegate
				{
					_research?.WriteJson(new
					{
						ts = DateTimeOffset.Now,
						kind = "message",
						text = text
					});
				}, "research message");
			}
		}
	}

	public void Event(string kind, object payload)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(kind, "kind");
		lock (_sync)
		{
			if (!_closed)
			{
				Try(delegate
				{
					_research?.WriteJson(new
					{
						ts = DateTimeOffset.Now,
						kind = kind,
						payload = payload
					});
				}, "research event");
			}
		}
	}

	public void Close(string reason)
	{
		lock (_sync)
		{
			if (!_closed)
			{
				Message("会话结束: " + reason);
				Event("session_closed", new { reason });
				_closed = true;
				DisposeWriters();
			}
		}
	}

	public void Dispose()
	{
		lock (_sync)
		{
			if (_closed)
			{
				DisposeWriters();
			}
			else
			{
				Close("dispose");
			}
		}
	}

	private void DisposeWriters()
	{
		Try(delegate
		{
			_human?.Dispose();
		}, "human close");
		Try(delegate
		{
			_research?.Dispose();
		}, "research close");
	}

	private RotatingWriter? TryCreate(string path, string prefix, int bytes, int retained, bool bom, TrainerLoggingPolicy policy, ProductLogQuota? quota)
	{
		try
		{
			return new RotatingWriter(path, prefix, bytes, retained, bom, policy, quota);
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			LastError = ex.Message;
			return null;
		}
	}

	private void Try(Action action, string operation)
	{
		try
		{
			action();
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ObjectDisposedException) ? 1 : 0) != 0)
		{
			LastError = operation + ": " + ex.Message;
		}
	}
}
