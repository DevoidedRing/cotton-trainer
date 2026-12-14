using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense.Logging;

internal sealed class NativeLateArrowReceiptJournal : IDisposable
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

	internal string DirectoryPath => _directory;

	internal NativeLateArrowReceiptJournal(string? researchDirectory = null, int gameProcessId = 0, int maxFileBytes = 2097152, ProductLogQuota? productQuota = null)
	{
		if (maxFileBytes < 1024)
		{
			throw new ArgumentOutOfRangeException("maxFileBytes");
		}
		string fullPath = Path.GetFullPath(researchDirectory ?? TrainerLogPaths.ResearchLogDirectory);
		_directory = Path.GetFullPath(Path.Combine(fullPath, "late-arrow-receipts"));
		string text = Path.DirectorySeparatorChar.ToString();
		string value = fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + text;
		if (!_directory.StartsWith(value, StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException("Late Arrow receipts must remain under the project research-log directory");
		}
		_processId = gameProcessId;
		_maxFileBytes = maxFileBytes;
		_productQuota = productQuota;
		_stem = $"native-late-arrow-{DateTime.Now:yyyyMMdd-HHmmss}-{gameProcessId}-{Guid.NewGuid():N}";
	}

	internal void WriteReceipt(NativeLateArrowReceipt receipt)
	{
		ArgumentNullException.ThrowIfNull(receipt, "receipt");
		Write("receipt", new
		{
			receipt = receipt,
			timing = new
			{
				row = "immutable_observation_at_native_stage",
				candidateEta = "native_candidate_snapshot",
				contactTime = "native_contact_estimate_snapshot",
				intendedQueryEvent = "action_to_event_mapping_only; does_not_prove_query_executed",
				queryExecution = "true_only_for_query_result_stage_with_valid_nonzero_query_token",
				responseSequence = "native_response_sequence_not_damage_attack_sequence"
			},
			identity = new
			{
				source = receipt.Source,
				collision = receipt.Collision,
				sourceResponseSequence = receipt.ResponseSequence,
				arrow = receipt.Arrow,
				arrowHandle = receipt.ArrowHandle,
				arrowGeneration = receipt.ArrowGeneration,
				tupleComplete = (receipt.HasSourceTuple && receipt.HasArrowTuple),
				managerComplete = receipt.ManagerComplete,
				rosterCount = receipt.ArrowRosterCount
			},
			stageFields = new
			{
				candidateCountRaw = receipt.CandidateCount,
				candidateCountMeaning = receipt.CandidateCountMeaningName,
				inputOwnerPresent = receipt.ProductInputOwnerPresentAtSnapshot,
				dodgeScopeInputEdgeWritten = receipt.DodgeScopeInputEdgeWritten,
				inputObservationMeaning = receipt.InputEdgeMeaningName,
				imminentKnown = receipt.ImminentKnown,
				imminent = receipt.Imminent,
				commitReturnRaw = receipt.CommitReturnRaw,
				commitAttemptedRaw = receipt.CommitAttempted
			},
			claim = "passive_native_late_response_receipt; no_join_to_damage_attack_sequence_or_same_source_arrow"
		});
	}

	internal void WriteQuality(NativeLateArrowReceiptStatus status, IReadOnlyList<NativeLateArrowLostRange> lostRanges, IReadOnlyList<NativeLateArrowUnknownRange> unknownRanges, IReadOnlyList<NativeLateArrowOverwrittenRange> overwrittenRanges, bool ringReset = false, bool initialSnapshot = false)
	{
		ArgumentNullException.ThrowIfNull(status, "status");
		ArgumentNullException.ThrowIfNull(lostRanges, "lostRanges");
		ArgumentNullException.ThrowIfNull(unknownRanges, "unknownRanges");
		ArgumentNullException.ThrowIfNull(overwrittenRanges, "overwrittenRanges");
		Write("ring_quality", new
		{
			Writes = status.Writes,
			Next = status.Next,
			Dropped = status.Dropped,
			UnstableSlots = status.UnstableSlots,
			MalformedSlots = status.MalformedSlots,
			NotificationChangedDuringRead = status.NotificationChangedDuringRead,
			LostRanges = lostRanges,
			UnknownRanges = unknownRanges,
			OverwrittenRanges = overwrittenRanges,
			ringReset = ringReset,
			initialSnapshot = initialSnapshot,
			claim = "per_slot_stamp_and_sequence_validation; absent_receipts_are_not_damage_or_candidate_attribution"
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
					schema = "native-late-arrow-receipt-v1",
					capturedAt = DateTimeOffset.Now,
					gameProcessId = _processId,
					session = _stem,
					kind = kind,
					payload = payload
				});
				if (array.Length + 1 > 65536 || array.Length + 1 > _maxFileBytes)
				{
					throw new InvalidDataException($"Late Arrow sidecar line exceeds its bound ({array.Length + 1} bytes)");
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
