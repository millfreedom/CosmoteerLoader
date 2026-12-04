using System;
using Halfling.Events;

namespace Halfling.Gui.Components.Toggles;

/// <summary>
/// A toggle that is on according to the SelfInputActive state of a Widget.
/// </summary>
public class SelfInputActiveStateToggle : BaseToggle
{
	private readonly Widget _widget;

	private readonly bool _onWhenActive;

	/// <summary>
	/// Creates a new SelfInputActiveStateToggle that is on according to the SelfInputActive state of the specified Widget.
	/// </summary>
	/// <param name="onWhenActive">If true, this toggle will be on when the widget's SelfInputActive property is true. If false, this toggle will be on when the widget's SelfInputActive property is false.</param>
	public SelfInputActiveStateToggle(Widget widget, bool onWhenActive)
	{
		if (widget == null)
		{
			throw new ArgumentNullException("widget");
		}
		_widget = widget;
		_onWhenActive = onWhenActive;
		WeakEventHandler.Subscribe<Widget, EventArgs>(_widget, "SelfInputActivated", OnSelfInputActiveStateChanged);
		WeakEventHandler.Subscribe<Widget, EventArgs>(_widget, "SelfInputDeactivated", OnSelfInputActiveStateChanged);
		OnSelfInputActiveStateChanged(null, null);
	}

	/// <summary>
	/// Called when the input active state of the widget has changed.
	/// </summary>
	private void OnSelfInputActiveStateChanged(object? sender, EventArgs? e)
	{
		IsOn = _widget.SelfInputActive == _onWhenActive;
	}
}
