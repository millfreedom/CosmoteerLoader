using System;

namespace Halfling.Scene2D;

/// <summary>
/// Stores data for an event about a component.
/// </summary>
public class ComponentEventArgs : EventArgs
{
	/// <summary>
	/// Gets the component that is the object of the event.
	/// </summary>
	public SceneComponent Component { get; }

	/// <summary>
	/// Creates a new ComponentEventArgs.
	/// </summary>
	public ComponentEventArgs(SceneComponent component)
	{
		Component = component;
	}
}
