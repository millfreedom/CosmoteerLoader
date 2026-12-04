using System;
using Halfling.Events;
using Halfling.Gui.Components.Selection;

namespace Halfling.Gui.Components.Toggles;

/// <summary>
/// A toggle that is on according to the selection state of an ISelectionStateProvider.
/// </summary>
public class SelectionStateToggle : BaseToggle
{
	private readonly ISelectionStateProvider _ssp;

	private readonly bool _onWhenSelected;

	/// <summary>
	/// Creates a new SelectionStateToggle that is on according to the selection state of the specified ISelectionStateProvider.
	/// </summary>
	/// <param name="onWhenSelected">If true, this toggle will be on when the widget is selected. If false, this toggle will be on when the widget is deselected.</param>
	public SelectionStateToggle(ISelectionStateProvider selectionStateProvider, bool onWhenSelected)
	{
		if (selectionStateProvider == null)
		{
			throw new ArgumentNullException("selectionStateProvider");
		}
		_ssp = selectionStateProvider;
		_onWhenSelected = onWhenSelected;
		WeakEventHandler.Subscribe<ISelectionStateProvider, EventArgs>(_ssp, "Selected", OnSelectionStateChanged);
		WeakEventHandler.Subscribe<ISelectionStateProvider, EventArgs>(_ssp, "Deselected", OnSelectionStateChanged);
		OnSelectionStateChanged(null, null);
	}

	/// <summary>
	/// Called when the selection state of the widget has changed.
	/// </summary>
	private void OnSelectionStateChanged(object? sender, EventArgs? e)
	{
		IsOn = _ssp.IsSelected == _onWhenSelected;
	}
}
