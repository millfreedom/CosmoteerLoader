using System;
using Halfling.Events;
using Halfling.Gui.Components.Triggers;

namespace Halfling.Gui.Triggers;

/// <summary>
/// A widget trigger that is triggered when the attached widget becomes self-active.
/// </summary>
public class WidgetSelfActivatedTrigger : BaseWidgetTrigger, ITrigger
{
	private readonly Action<Widget> _onSelfActivated;

	/// <summary>
	/// Invoked when the trigger occurs.
	/// </summary>
	public event EventHandler<EventArgs>? Triggered;

	/// <summary>
	/// Creates a new WIdgetSelfActivatedTrigger that calls the specified delgate when the widget becomes self-active.
	/// </summary>
	public WidgetSelfActivatedTrigger(Action<Widget> onSelfActivated)
	{
		if (onSelfActivated == null)
		{
			throw new ArgumentNullException("onSelfActivated");
		}
		_onSelfActivated = onSelfActivated;
	}

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetSelfActivatedTrigger(_onSelfActivated);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		widget.SelfActivated += OnWidgetSelfActivated;
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		widget.SelfActivated -= OnWidgetSelfActivated;
	}

	/// <summary>
	/// Called when the widget becomes self-active.
	/// </summary>
	private void OnWidgetSelfActivated(object? sender, EventArgs e)
	{
		_onSelfActivated(Widget);
		Triggered?.Invoke(this, EventArgs.Empty);
	}
}
