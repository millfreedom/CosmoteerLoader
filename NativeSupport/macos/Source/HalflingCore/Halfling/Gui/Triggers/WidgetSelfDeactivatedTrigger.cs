using System;
using Halfling.Events;
using Halfling.Gui.Components.Triggers;

namespace Halfling.Gui.Triggers;

/// <summary>
/// A widget trigger that is triggered when the attached widget becomes self-inactive.
/// </summary>
public class WidgetSelfDeactivatedTrigger : BaseWidgetTrigger, ITrigger
{
	private readonly Action<Widget> _onSelfDeactivated;

	/// <summary>
	/// Invoked when the trigger occurs.
	/// </summary>
	public event EventHandler<EventArgs>? Triggered;

	/// <summary>
	/// Creates a new WidgetSelfDeactivatedTrigger that calls the specified delegate when the widget becomes self-inactive.
	/// </summary>
	public WidgetSelfDeactivatedTrigger(Action<Widget> onSelfDeactivated)
	{
		if (onSelfDeactivated == null)
		{
			throw new ArgumentNullException("onSelfDeactivated");
		}
		_onSelfDeactivated = onSelfDeactivated;
	}

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetSelfDeactivatedTrigger(_onSelfDeactivated);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		widget.SelfDeactivated += OnWidgetSelfDeactivated;
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		widget.SelfDeactivated -= OnWidgetSelfDeactivated;
	}

	/// <summary>
	/// Called when the widget has become self-inactive.
	/// </summary>
	private void OnWidgetSelfDeactivated(object? sender, EventArgs e)
	{
		_onSelfDeactivated(Widget);
		Triggered?.Invoke(this, EventArgs.Empty);
	}
}
