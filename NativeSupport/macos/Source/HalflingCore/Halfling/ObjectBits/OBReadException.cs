using System;

namespace Halfling.ObjectBits;

/// <summary>
/// An exception thrown when there is an error reading an ObjectBits tree from a stream.
/// </summary>
public class OBReadException : Exception
{
	public OBReadException(string message)
		: base(message)
	{
	}

	public OBReadException(Exception innerException)
		: base("There was an error reading an OBNode from the stream.", innerException)
	{
	}
}
