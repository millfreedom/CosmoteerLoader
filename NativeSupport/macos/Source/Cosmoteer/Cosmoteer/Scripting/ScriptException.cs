using System;

namespace Cosmoteer.Scripting;

/// <summary>
/// Thrown when a rules script fails to compile or execute.
/// </summary>
public class ScriptException : Exception
{
	/// <summary>
	/// Creates a new ScriptException.
	/// </summary>
	public ScriptException(string message, Exception? innerException = null)
		: base(message, innerException)
	{
	}
}
