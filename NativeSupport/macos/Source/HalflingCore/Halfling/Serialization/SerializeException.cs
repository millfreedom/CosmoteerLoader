using System;

namespace Halfling.Serialization;

/// <summary>
/// Thrown when there was an error serializing data.
/// </summary>
public class SerializeException : ApplicationException
{
	public SerializeException()
	{
	}

	public SerializeException(string message)
		: base(message)
	{
	}

	public SerializeException(string message, Exception innerException)
		: base(message, innerException)
	{
	}
}
