using System;

namespace Halfling.PortableHashing;

/// <summary>
/// Thrown when there was an error hashing an object.
/// </summary>
public class PortableHashException : ApplicationException
{
	public PortableHashException()
	{
	}

	public PortableHashException(string message)
		: base(message)
	{
	}

	public PortableHashException(string message, Exception innerException)
		: base(message, innerException)
	{
	}
}
