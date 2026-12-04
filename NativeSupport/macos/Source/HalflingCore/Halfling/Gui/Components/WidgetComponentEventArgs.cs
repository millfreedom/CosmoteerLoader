using System;

namespace Halfling.Gui.Components;

/// <summary>
/// Stores data for an event about a component.
/// </summary>
public class WidgetComponentEventArgs : EventArgs
{
	/// <summary>
	/// Gets the WidgetComponent that is the object of the event.
	/// </summary>
	public WidgetComponent Component { get; }

	/// <summary>
	/// Creates a new WidgetComponentEventArgs.
	/// </summary>
	public WidgetComponentEventArgs(WidgetComponent component)
	{
		Component = component;
	}
}
