using System;

namespace Halfling.Logging;

/// <summary>
/// Contains information for a single entry in the log history.
/// </summary>
public readonly struct LogEntry : IEquatable<LogEntry>
{
	public readonly string Text;

	public readonly LogTypes LogType;

	/// <summary>
	/// Initializes a new LogEntry.
	/// </summary>
	public LogEntry(string text, LogTypes logType)
	{
		Text = text;
		LogType = logType;
	}

	/// <summary>
	/// Returns whether this LogEntry is equal to the specified object.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj is LogEntry le)
		{
			return Equals(le);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this LogEntry is equal to the specified other LogEntry.
	/// </summary>
	public bool Equals(LogEntry other)
	{
		if (Text == other.Text)
		{
			return LogType == other.LogType;
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this LogEntry.
	/// </summary>
	public override int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + Text.GetHashCode();
		return hash * 23 + LogType.GetHashCode();
	}

	/// <summary>
	/// Returns the string representation of this LogEntry.
	/// </summary>
	public override string ToString()
	{
		return $"({LogType}) {Text}";
	}
}
