using System;

namespace Halfling.Serialization;

/// <summary>
/// Thrown when there was an error deserializing data.
/// </summary>
public class DeserializeException : ApplicationException
{
	public DeserializeException()
	{
	}

	public DeserializeException(string message)
		: base(message)
	{
	}

	public DeserializeException(string message, Exception innerException)
		: base(message, innerException)
	{
	}
}
