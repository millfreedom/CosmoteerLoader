using System;
using Halfling.Graphics.Text;

namespace Halfling.Gui.Components.Text;

/// <summary>
/// Stores data for a text selection-related event.
/// </summary>
public class TextSelectionEventArgs : EventArgs
{
	/// <summary>
	/// Gets the caret location of the start of the selection.
	/// </summary>
	public CaretLocation SelectionStart { get; }

	/// <summary>
	/// Gets the caret location of the end of the selection.
	/// </summary>
	public CaretLocation SelectionEnd { get; }

	/// <summary>
	/// Creates a new TextSelectionEventArgs.
	/// </summary>
	public TextSelectionEventArgs(CaretLocation selectionStart, CaretLocation selectionEnd)
	{
		SelectionStart = selectionStart;
		SelectionEnd = selectionEnd;
	}
}
