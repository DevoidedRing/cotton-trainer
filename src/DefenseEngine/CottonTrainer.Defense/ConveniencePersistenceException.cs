using System;

namespace CottonTrainer.Defense;

public sealed class ConveniencePersistenceException : Exception
{
	public ConveniencePersistenceException(string message, Exception innerException)
		: base(message, innerException)
	{
	}
}
