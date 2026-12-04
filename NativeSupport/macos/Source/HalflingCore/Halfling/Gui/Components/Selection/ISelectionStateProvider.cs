using System;

namespace Halfling.Gui.Components.Selection;

/// <summary>
/// Exposes an IsSelected property and an events that fire when the property changes.
/// </summary>
public interface ISelectionStateProvider
{
	/// <summary>
	/// Gets whether the Widget is currently selected.
	/// </summary>
	bool IsSelected { get; }

	/// <summary>
	/// Invoked when the Widget has been selected.
	/// </summary>
	event EventHandler<EventArgs> Selected;

	/// <summary>
	/// Invoked when the Widget has been deselected.
	/// </summary>
	event EventHandler<EventArgs> Deselected;
}
