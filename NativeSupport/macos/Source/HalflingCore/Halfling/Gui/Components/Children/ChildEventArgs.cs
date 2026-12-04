using System;

namespace Halfling.Gui.Components.Children;

/// <summary>
/// Stores data for an event about a child widget.
/// </summary>
public class ChildEventArgs<TChild> : EventArgs where TChild : IChildWidget
{
	/// <summary>
	/// Gets the child that is the object of the event.
	/// </summary>
	public TChild Child { get; private set; }

	/// <summary>
	/// Creates a new ChildEventArgs.
	/// </summary>
	public ChildEventArgs(TChild child)
	{
		Child = child;
	}
}
