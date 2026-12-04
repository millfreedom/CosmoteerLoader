using System;
using Halfling.Input;

namespace Halfling.Gui.Components.Input;

/// <summary>
/// Stores data for a mouse button-related event.
/// </summary>
public class InputButtonEventArgs : EventArgs
{
	/// <summary>
	/// Gets the button that was pressed or released.
	/// </summary>
	public IInputButton Button { get; }

	/// <summary>
	/// Creates a new MouseButtonEventArgs.
	/// </summary>
	public InputButtonEventArgs(IInputButton button)
	{
		Button = button;
	}
}
