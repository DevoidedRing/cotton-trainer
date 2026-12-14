using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense.Logging;

internal sealed class NativeArrowStage6ReceiptJournal : IDisposable
{
	private const int DefaultMaxFileBytes = 2097152;

	private const int MaxLineBytes = 65536;

	private readonly object _sync = new object();

	private readonly string _directory;

	private readonly string _stem;

	private readonly int _processId;

	private readonly int _maxFileBytes;

	private readonly ProductLogQuota? _productQuota;

	private FileStream? _stream;

	private string? _currentPath;

	private int _part = 1;

	private bool _disposed;

	private bool _disabled;

	internal string? LastError { get; private set; }

	internal string? CurrentPath
	{
		get
		{
			lock (_sync)
			{
				return _currentPath;
			}
		}
	}

	internal string SessionStem => _stem;

	internal NativeArrowStage6ReceiptJournal(string? researchDirectory = null, int gameProcessId = 0, int maxFileBytes = 2097152, ProductLogQuota? productQuota = null)
	{
		if (maxFileBytes < 1024)
		{
			throw new ArgumentOutOfRangeException("maxFileBytes");
		}
		_directory = Path.Combine(researchDirectory ?? TrainerLogPaths.ResearchLogDirectory, "arrow-stage6-receipts");
		_processId = gameProcessId;
		_maxFileBytes = maxFileBytes;
		_productQuota = productQuota;
		_stem = $"native-arrow-stage6-{DateTime.Now:yyyyMMdd-HHmmss}-{gameProcessId}-{Guid.NewGuid():N}";
	}

	internal void WriteReceipt(NativeArrowStage6Receipt receipt)
	{
		ArgumentNullException.ThrowIfNull(receipt, "receipt");
		Write("receipt", new
		{
			receipt = receipt,
			claim = "passive_native_arrow_stage6_ring_record; source_sequence_is_native_response_sequence_not_damage_attack_sequence; no_same_hit_join_or_input_effect"
		});
	}

	internal void WriteQuality(NativeArrowStage6ReceiptStatus status, IReadOnlyList<NativeArrowStage6LostRange> lostRanges, bool ringReset = false, ulong pendingAttemptsInvalidatedByReset = 0uL, ulong managedPendingEvictions = 0uL)
	{
		ArgumentNullException.ThrowIfNull(status, "status");
		ArgumentNullException.ThrowIfNull(lostRanges, "lostRanges");
		Write("ring_quality", new
		{
			Writes = status.Writes,
			Next = status.Next,
			Dropped = status.Dropped,
			UnstableSlots = status.UnstableSlots,
			MalformedSlots = status.MalformedSlots,
			NotificationChangedDuringRead = status.NotificationChangedDuringRead,
			LostRanges = lostRanges,
			managedPendingEvictions = managedPendingEvictions,
			ringReset = ringReset,
			pendingAttemptsInvalidatedByReset = pendingAttemptsInvalidatedByReset,
			claim = "per_slot_stamp_checked_ring_quality; revision_is_notification_counter_not_seqlock; missing_tickets_are_not_attack_attribution"
		});
	}

	public void Dispose()
	{
		lock (_sync)
		{
			if (_disposed)
			{
				return;
			}
			_disposed = true;
			try
			{
				_stream?.Dispose();
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ObjectDisposedException) ? 1 : 0) != 0)
			{
				if (LastError == null)
				{
					string text = (LastError = "sidecar close: " + ex.Message);
				}
			}
			_stream = null;
		}
	}

	private void Write(string kind, object payload)
	{
		lock (_sync)
		{
			if (_disposed || _disabled)
			{
				return;
			}
			try
			{
				byte[] array = JsonSerializer.SerializeToUtf8Bytes(new
				{
					schema = "native-arrow-stage6-receipt-v1",
					capturedAt = DateTimeOffset.Now,
					gameProcessId = _processId,
					session = _stem,
					kind = kind,
					payload = payload
				});
				if (array.Length + 1 > 65536 || array.Length + 1 > _maxFileBytes)
				{
					throw new InvalidDataException($"Arrow stage6 sidecar line exceeds its bound ({array.Length + 1} bytes)");
				}
				EnsureWriter(array.Length + 1);
				if (_productQuota != null && _currentPath != null && !_productQuota.TryReserve(_currentPath, array.Length + 1))
				{
					throw new IOException("Product research log quota is full");
				}
				_stream.Write(array);
				_stream.WriteByte(10);
				_stream.Flush();
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is InvalidDataException || ex is ObjectDisposedException) ? 1 : 0) != 0)
			{
				if (LastError == null)
				{
					string text = (LastError = ex.ToString());
				}
				_disabled = true;
				try
				{
					_stream?.Dispose();
				}
				catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException || ex2 is ObjectDisposedException) ? 1 : 0) != 0)
				{
				}
				_stream = null;
			}
		}
	}

	private void EnsureWriter(int nextLineBytes)
	{
		if (_stream == null || _stream.Length + nextLineBytes > _maxFileBytes)
		{
			_stream?.Dispose();
			_stream = null;
			Directory.CreateDirectory(_directory);
			string text = Path.Combine(_directory, $"{_stem}-part{_part:000}.jsonl");
			_stream = new FileStream(text, FileMode.CreateNew, FileAccess.Write, FileShare.ReadWrite);
			_currentPath = text;
			checked
			{
				_part++;
			}
		}
	}
}
