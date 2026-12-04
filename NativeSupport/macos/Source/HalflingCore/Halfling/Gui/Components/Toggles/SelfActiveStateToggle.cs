using System;
using Halfling.Events;

namespace Halfling.Gui.Components.Toggles;

/// <summary>
/// A toggle that is on according to the SelfActive state of a Widget.
/// </summary>
public class SelfActiveStateToggle : BaseToggle
{
	private readonly Widget _widget;

	private readonly bool _onWhenActive;

	/// <summary>
	/// Creates a new SelfActiveStateToggle that is on according to the SelfActive state of the specified Widget.
	/// </summary>
	/// <param name="onWhenActive">If true, this toggle will be on when the widget's SelfActive property is true. If false, this toggle will be on when the widget's SelfActive property is false.</param>
	public SelfActiveStateToggle(Widget widget, bool onWhenActive)
	{
		if (widget == null)
		{
			throw new ArgumentNullException("widget");
		}
		_widget = widget;
		_onWhenActive = onWhenActive;
		WeakEventHandler.Subscribe<Widget, EventArgs>(_widget, "SelfActivated", OnSelfActiveStateChanged);
		WeakEventHandler.Subscribe<Widget, EventArgs>(_widget, "SelfDeactivated", OnSelfActiveStateChanged);
		OnSelfActiveStateChanged(null, null);
	}

	/// <summary>
	/// Called when the active state of the widget has changed.
	/// </summary>
	private void OnSelfActiveStateChanged(object? sender, EventArgs? e)
	{
		IsOn = _widget.SelfActive == _onWhenActive;
	}
}
