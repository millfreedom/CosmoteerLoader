using System;

namespace Halfling.Gui.Components.Selection;

/// <summary>
/// Exposes methods and events that allows a collection of selected widgets to be queried and modified.
/// </summary>
public interface ISelectionManager
{
	/// <summary>
	/// Invoked when a Widget has been selected.
	/// </summary>
	event EventHandler<WidgetEventArgs> WidgetSelected;

	/// <summary>
	/// Invoked when a Widget has been deselected.
	/// </summary>
	event EventHandler<WidgetEventArgs> WidgetDeselected;

	/// <summary>
	/// Selects the specified Widget, regardless of whether the maximum number of selectable Widgets has been reached.
	/// </summary>
	/// <returns>Whether the specified Widget was not already selected.</returns>
	bool SelectWidget(Widget widget);

	/// <summary>
	/// Deselects the specified Widget, regardless of whether the minimum number of selectable Widgets has been reached.
	/// </summary>
	/// <returns>Whether the specified Widget was not already deselected.</returns>
	bool DeselectWidget(Widget widget);

	/// <summary>
	/// Attempts to select the specified Widget.
	/// </summary>
	/// <returns>Whether the selected Widget is now selected.</returns>
	bool AttemptToSelect(Widget widget);

	/// <summary>
	/// Attempts to deselect the specified Widget.
	/// </summary>
	/// <returns>Whether the selected Widget is now deselected.</returns>
	bool AttemptToDeselect(Widget widget);

	/// <summary>
	/// Returns whether the specified Widget is currently selected.
	/// </summary>
	bool IsWidgetSelected(Widget widget);
}
