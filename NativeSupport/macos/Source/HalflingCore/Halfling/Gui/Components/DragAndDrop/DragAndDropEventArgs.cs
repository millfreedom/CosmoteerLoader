using System;

namespace Halfling.Gui.Components.DragAndDrop;

/// <summary>
/// Stores data for a drag-and-drop drop event.
/// </summary>
public class DragAndDropEventArgs : EventArgs
{
	/// <summary>
	/// Gets the widget that is being dragged.
	/// </summary>
	public Widget SourceWidget { get; }

	/// <summary>
	/// Gets the widget that was or might be dropped onto.
	/// </summary>
	public Widget? TargetWidget { get; }

	/// <summary>
	/// Gets the data that is being dragged.
	/// </summary>
	public object? Data { get; }

	/// <summary>
	/// Creates a new DragAndDropEventArgs.
	/// </summary>
	public DragAndDropEventArgs(Widget sourceWidget, Widget? targetWidget, object? data)
	{
		SourceWidget = sourceWidget;
		TargetWidget = targetWidget;
		Data = data;
	}
}
