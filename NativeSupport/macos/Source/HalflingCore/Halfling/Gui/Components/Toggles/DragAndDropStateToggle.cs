using System;
using Halfling.Events;
using Halfling.Gui.Components.DragAndDrop;

namespace Halfling.Gui.Components.Toggles;

/// <summary>
/// A toggle that is on according to the drag-and-drop state of an IDragAndDropStateProvider.
/// </summary>
public class DragAndDropStateToggle : BaseToggle
{
	private readonly IDragAndDropStateProvider _dragAndDropStateProvider;

	private readonly DragAndDropState _onWhenInStates;

	/// <summary>
	/// Creates a new DragAndDropStateToggle that is on according to the drag-and-drop state of the specified IDragAndDropStateProvider.
	/// </summary>
	/// <param name="onWhenInStates">This toggle will be on when the drag-and-drop state of the widget is in one of these states.</param>
	public DragAndDropStateToggle(IDragAndDropStateProvider dragAndDropStateProvider, DragAndDropState onWhenInStates)
	{
		if (dragAndDropStateProvider == null)
		{
			throw new ArgumentNullException("dragAndDropStateProvider");
		}
		_dragAndDropStateProvider = dragAndDropStateProvider;
		_onWhenInStates = onWhenInStates;
		WeakEventHandler.Subscribe<IDragAndDropStateProvider, ValueChangedEventArgs<DragAndDropState>>(_dragAndDropStateProvider, "DragAndDropStateChanged", OnStateChanged);
		OnStateChanged(null, null);
	}

	/// <summary>
	/// Called when the drag-and-drop state of the widget has changed.
	/// </summary>
	private void OnStateChanged(object? sender, ValueChangedEventArgs<DragAndDropState>? e)
	{
		IsOn = (_dragAndDropStateProvider.DragAndDropState & _onWhenInStates) != 0;
	}
}
