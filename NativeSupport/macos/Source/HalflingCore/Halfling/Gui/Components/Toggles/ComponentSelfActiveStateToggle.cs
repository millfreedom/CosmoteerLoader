using System;
using Halfling.Events;

namespace Halfling.Gui.Components.Toggles;

/// <summary>
/// A toggle that is on according to the SelfActive state of a WidgetComponent.
/// </summary>
internal class ComponentSelfActiveStateToggle : BaseToggle
{
	private readonly WidgetComponent _component;

	private readonly bool _onWhenActive;

	/// <summary>
	/// Creates a new ComponentSelfActiveStateToggle that is on according to the SelfActive state of the specified WidgetComponent.
	/// </summary>
	/// <param name="onWhenActive">If true, this toggle will be on when the component's SelfActive property is true. If false, this toggle will be on when the component's SelfActive property is false.</param>
	public ComponentSelfActiveStateToggle(WidgetComponent component, bool onWhenActive)
	{
		if (component == null)
		{
			throw new ArgumentNullException("component");
		}
		_component = component;
		_onWhenActive = onWhenActive;
		WeakEventHandler.Subscribe<WidgetComponent, EventArgs>(_component, "SelfActivated", OnSelfActiveStateChanged);
		WeakEventHandler.Subscribe<WidgetComponent, EventArgs>(_component, "SelfDeactivated", OnSelfActiveStateChanged);
		OnSelfActiveStateChanged(null, null);
	}

	/// <summary>
	/// Called when the active state of the component has changed.
	/// </summary>
	private void OnSelfActiveStateChanged(object? sender, EventArgs? e)
	{
		IsOn = _component.SelfActive == _onWhenActive;
	}
}
