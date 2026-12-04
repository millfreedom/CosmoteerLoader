using System;

namespace Halfling.Gui.Components.Hierarchy;

/// <summary>
/// Stores data for a parenting-related event.
/// </summary>
public class ParentEventArgs : EventArgs
{
	/// <summary>
	/// Gets the IWidgetParent object that the Control is being parented to.
	/// </summary>
	public IWidgetParent Parent { get; }

	/// <summary>
	/// Creates a new ParentEventArgs.
	/// </summary>
	public ParentEventArgs(IWidgetParent parent)
	{
		Parent = parent;
	}
}
