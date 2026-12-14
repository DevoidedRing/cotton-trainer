using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense.Logging;

public static class NativeExecutionTraceEncoding
{
	public const string Format = "gzip-json-v1";

	public const int MaxEvents = 512;

	public const int MaxDecodedBytes = 4194304;

	public static string Encode(IReadOnlyList<NativeExecutionTraceEvent> events)
	{
		ArgumentNullException.ThrowIfNull(events, "events");
		if (events.Count > 512)
		{
			throw new ArgumentOutOfRangeException("events", $"A trace batch cannot contain more than {512} events.");
		}
		using MemoryStream memoryStream = new MemoryStream();
		using (GZipStream utf8Json = new GZipStream(memoryStream, CompressionLevel.Fastest, leaveOpen: true))
		{
			JsonSerializer.Serialize(utf8Json, events);
		}
		return Convert.ToBase64String(memoryStream.GetBuffer(), 0, checked((int)memoryStream.Length));
	}

	public static byte[] DecodeUtf8(string base64)
	{
		using MemoryStream stream = new MemoryStream(Convert.FromBase64String(base64), writable: false);
		using GZipStream gZipStream = new GZipStream(stream, CompressionMode.Decompress);
		using MemoryStream memoryStream = new MemoryStream();
		byte[] array = new byte[81920];
		while (true)
		{
			int num = gZipStream.Read(array, 0, array.Length);
			if (num == 0)
			{
				break;
			}
			if (memoryStream.Length + num > 4194304)
			{
				throw new InvalidDataException($"Decoded trace batch exceeds {4194304} bytes.");
			}
			memoryStream.Write(array, 0, num);
		}
		return memoryStream.ToArray();
	}

	public static JsonDocument DecodeJson(string base64)
	{
		return JsonDocument.Parse(DecodeUtf8(base64));
	}
}
