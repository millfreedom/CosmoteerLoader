using System;

namespace Halfling.Gui.Components.Focus;

/// <summary>
/// Exposes an IsFocused property and events that are fired when the property changes.
/// </summary>
public interface IFocusStateProvider
{
	/// <summary>
	/// Gets whether the Widget is currently focused.
	/// </summary>
	bool IsFocused { get; }

	/// <summary>
	/// Invoked when the Widget has become focused.
	/// </summary>
	event EventHandler<EventArgs> Focused;

	/// <summary>
	/// Invoked when the Widget has become defocused.
	/// </summary>
	event EventHandler<EventArgs> Defocused;
}
