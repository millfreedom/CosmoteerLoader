using System;

namespace Halfling.Windows;

/// <summary>
/// Stores data for an OS drag event.
/// </summary>
public class DragEventArgs : EventArgs
{
	/// <summary>
	/// Gets the text contained in the drag operation.
	/// </summary>
	public string? Text { get; }

	/// <summary>
	/// Gets or sets whether the drag operation should be accepted. The default is false.
	/// </summary>
	public bool Accept { get; set; }

	/// <summary>
	/// Creates a new DragEventArgs.
	/// </summary>
	public DragEventArgs(string? text)
	{
		Text = text;
	}
}
