using System;

namespace Halfling.Logging;

/// <summary>
/// Identifies the type of log being tracked.
/// </summary>
[Flags]
public enum LogTypes : byte
{
	None = 0,
	/// <summary>
	/// A standard log message, including those from stdout.
	/// </summary>
	Standard = 1,
	/// <summary>
	/// An error log message, including those from stderr.
	/// </summary>
	Error = 2,
	/// <summary>
	/// The input typed into the scripting shell.
	/// </summary>
	ScriptInput = 4,
	/// <summary>
	/// The output received from the scripting shell.
	/// </summary>
	ScriptOutput = 8,
	/// <summary>
	/// The error output received from the scripting shell.
	/// </summary>
	ScriptOutputError = 0x10,
	All = Standard | Error | ScriptInput | ScriptOutput | ScriptOutputError
}
