using System;
using Halfling.Events;
using Halfling.Gui.Components.Triggers;

namespace Halfling.Gui.Triggers;

/// <summary>
/// A widget trigger that is triggered when the attached widget deactivates.
/// </summary>
public class WidgetDeactivatedTrigger : BaseWidgetTrigger, ITrigger
{
	private readonly Action<Widget> _onDeactivated;

	/// <summary>
	/// Invoked when the trigger occurs.
	/// </summary>
	public event EventHandler<EventArgs>? Triggered;

	/// <summary>
	/// Creates a new WidgetDeactivatedTrigger that calls the specified delegate when the widget is deactivated.
	/// </summary>
	public WidgetDeactivatedTrigger(Action<Widget> onDeactivated)
	{
		if (onDeactivated == null)
		{
			throw new ArgumentNullException("onDeactivated");
		}
		_onDeactivated = onDeactivated;
	}

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetDeactivatedTrigger(_onDeactivated);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		widget.Deactivated += OnWidgetDeactivated;
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		widget.Deactivated -= OnWidgetDeactivated;
	}

	/// <summary>
	/// Called when the widget was deactivated.
	/// </summary>
	private void OnWidgetDeactivated(object? sender, EventArgs e)
	{
		_onDeactivated(Widget);
		Triggered?.Invoke(this, EventArgs.Empty);
	}
}
