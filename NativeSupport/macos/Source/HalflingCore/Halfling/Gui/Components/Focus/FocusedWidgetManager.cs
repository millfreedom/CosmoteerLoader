using System;
using Halfling.Events;

namespace Halfling.Gui.Components.Focus;

/// <summary>
/// Implements the IFocusedWidgetManager interface by tracking which Widget is currently-focused.
/// </summary>
public class FocusedWidgetManager : IFocusedWidgetManager
{
	/// <summary>
	/// Gets the Widget that is currently focused, or null if no Widget is currently focused.
	/// </summary>
	public Widget? FocusedWidget
	{
		get;
		private set
		{
			if (value != field)
			{
				Widget prevWidget = field;
				field = value;
				FocusedWidgetChanged?.Invoke(this, new ValueChangedEventArgs<Widget>(prevWidget, FocusedWidget));
			}
		}
	}

	/// <summary>
	/// Invoked when the value of the FocusedWidget property has changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<Widget?>>? FocusedWidgetChanged;

	/// <summary>
	/// Requests from this manager that the currently-focused Widget be changed to the specified Widget.
	/// </summary>
	/// <returns>True if the specified Widget is now focused.</returns>
	public bool RequestFocus(Widget widget)
	{
		if (widget == null)
		{
			throw new ArgumentNullException("widget");
		}
		FocusedWidget = widget;
		return true;
	}

	/// <summary>
	/// Requests from this manager that the focus on the currently-focused Widget be relinquished such that
	/// it is no longer focused. The focus may either become null (no Widget is focused) or be transferred to another Widget.
	/// </summary>
	public void RelinquishFocus()
	{
		FocusedWidget = null;
	}
}
