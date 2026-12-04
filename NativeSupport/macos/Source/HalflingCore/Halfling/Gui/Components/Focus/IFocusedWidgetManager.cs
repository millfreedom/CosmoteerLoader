using System;
using Halfling.Events;

namespace Halfling.Gui.Components.Focus;

/// <summary>
/// Exposes a property that indicates which widget is currently focused, along with an event that is fired when the
/// focused widget changes, and methods for requesting that the focused widget be changed.
/// </summary>
public interface IFocusedWidgetManager
{
	/// <summary>
	/// Gets the Widget that is currently focused, or null if no Widget is currently focused.
	/// </summary>
	Widget? FocusedWidget { get; }

	/// <summary>
	/// Invoked when the value of the FocusedWidget property has changed.
	/// </summary>
	event EventHandler<ValueChangedEventArgs<Widget?>> FocusedWidgetChanged;

	/// <summary>
	/// Requests from this manager that the currently-focused Widget be changed to the specified Widget.
	/// </summary>
	/// <returns>True if the specified Widget is now focused.</returns>
	bool RequestFocus(Widget widget);

	/// <summary>
	/// Requests from this manager that the focus on the currently-focused Widget be relinquished such that
	/// it is no longer focused. The focus may either become null (no Widget is focused) or be transferred to another Widget.
	/// </summary>
	void RelinquishFocus();
}
