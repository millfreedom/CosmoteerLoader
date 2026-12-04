using System;

namespace Halfling.ObjectText;

/// <summary>
/// Thrown when there was an error navigating an ObjectText file.
/// </summary>
public class OTNavigateException : ApplicationException
{
	internal OTNavigateException()
	{
	}

	internal OTNavigateException(string message)
		: base(message)
	{
	}

	internal OTNavigateException(string message, Exception innerException)
		: base(message, innerException)
	{
	}
}
