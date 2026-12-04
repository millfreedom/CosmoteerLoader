using System;
using Halfling.Events;

namespace Halfling.Gui.Components.DragAndDrop;

/// <summary>
/// Provides a DragAndDropState and an event that is invoked when it changes.
/// </summary>
public interface IDragAndDropStateProvider
{
	/// <summary>
	/// Gets the current DragAndDropState.
	/// </summary>
	DragAndDropState DragAndDropState { get; }

	/// <summary>
	/// Invoked when the DragAndDropState property has changed.
	/// </summary>
	event EventHandler<ValueChangedEventArgs<DragAndDropState>> DragAndDropStateChanged;
}
