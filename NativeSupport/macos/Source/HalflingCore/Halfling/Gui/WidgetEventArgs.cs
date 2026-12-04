using System;

namespace Halfling.Gui;

/// <summary>
/// Stores data for an event about a widget.
/// </summary>
public class WidgetEventArgs : EventArgs
{
	/// <summary>
	/// Gets the Widget that is the object of the event.
	/// </summary>
	public Widget Widget { get; }

	/// <summary>
	/// Creates a new WidgetEventArgs.
	/// </summary>
	public WidgetEventArgs(Widget widget)
	{
		Widget = widget;
	}
}
