using System;

namespace Halfling.Gui.Components.DragAndDrop;

/// <summary>
/// Specifies the "state" of a drag-and-drop operation.
/// Can be OR'ed together to indicate multiple states.
/// </summary>
[Flags]
public enum DragAndDropState
{
	/// <summary>
	/// No drag-and-drop operation is currently happening.
	/// </summary>
	None = 1,
	/// <summary>
	/// A drag-and-drop operation is currently in-progress but not being hovered over a compatible receiving widget.
	/// </summary>
	Dragging = 2,
	/// <summary>
	/// A drag-and-drop operation is hovering over a compatible receiving widget.
	/// </summary>
	Hovering = 4
}
