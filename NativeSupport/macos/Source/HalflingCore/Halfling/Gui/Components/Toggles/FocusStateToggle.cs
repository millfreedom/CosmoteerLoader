using System;
using Halfling.Events;
using Halfling.Gui.Components.Focus;

namespace Halfling.Gui.Components.Toggles;

/// <summary>
/// A toggle that is on according to the selection state of an IFocusStateProvider.
/// </summary>
public class FocusStateToggle : BaseToggle
{
	private readonly IFocusStateProvider _fsp;

	private readonly bool _onWhenFocused;

	/// <summary>
	/// Creates a new FocusStateToggle that is on according to the selection state of the specified IFocusStateProvider.
	/// </summary>
	/// <param name="onWhenFocused">If true, this toggle will be on when the widget is focused. If false, this toggle will be on when the widget is defocused.</param>
	public FocusStateToggle(IFocusStateProvider focusStateProvider, bool onWhenFocused)
	{
		if (focusStateProvider == null)
		{
			throw new ArgumentNullException("focusStateProvider");
		}
		_fsp = focusStateProvider;
		_onWhenFocused = onWhenFocused;
		WeakEventHandler.Subscribe<IFocusStateProvider, EventArgs>(_fsp, "Focused", OnFocusStateChanged);
		WeakEventHandler.Subscribe<IFocusStateProvider, EventArgs>(_fsp, "Defocused", OnFocusStateChanged);
		OnFocusStateChanged(null, null);
	}

	/// <summary>
	/// Called when the focus state of the widget has changed.
	/// </summary>
	private void OnFocusStateChanged(object? sender, EventArgs? e)
	{
		IsOn = _fsp.IsFocused == _onWhenFocused;
	}
}
