using System;

namespace Halfling;

/// <summary>
/// An exception that can be thrown for testing purposes.
/// </summary>
public class TestException : Exception
{
	/// <summary>
	/// Creates a new TestException with default message text.
	/// </summary>
	public TestException()
		: base("Test")
	{
	}

	/// <summary>
	/// Creates a new TestException with the specified message text.
	/// </summary>
	public TestException(string message)
		: base(message)
	{
	}

	/// <summary>
	/// Creates a new TestException with the specified message text and inner exception.
	/// </summary>
	public TestException(string message, Exception innerException)
		: base(message, innerException)
	{
	}
}
