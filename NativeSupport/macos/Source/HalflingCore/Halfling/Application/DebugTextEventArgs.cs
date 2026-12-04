using System;
using System.Text;

namespace Halfling.Application;

/// <summary>
/// Stores event data for the DebugTextEventHandler.
/// </summary>
public class DebugTextEventArgs : EventArgs
{
	private readonly StringBuilder _sb = new StringBuilder();

	/// <summary>
	/// Appends the specified debug text.
	/// </summary>
	public void AppendDebugText(string text)
	{
		_sb.Append(text);
	}

	/// <summary>
	/// Gets the debug text appended by callees.
	/// </summary>
	public string GetDebugText()
	{
		return _sb.ToString();
	}
}
