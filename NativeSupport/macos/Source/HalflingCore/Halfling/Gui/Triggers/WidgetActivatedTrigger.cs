using System;
using Halfling.Events;
using Halfling.Gui.Components.Triggers;

namespace Halfling.Gui.Triggers;

/// <summary>
/// A widget trigger that is triggered when the attached widget activates.
/// </summary>
public class WidgetActivatedTrigger : BaseWidgetTrigger, ITrigger
{
	private readonly Action<Widget> _onActivated;

	/// <summary>
	/// Invoked when the trigger occurs.
	/// </summary>
	public event EventHandler<EventArgs>? Triggered;

	/// <summary>
	/// Creates a new WidgetActivatedTrigger that calls the specified delegate when the widget is activated.
	/// </summary>
	public WidgetActivatedTrigger(Action<Widget> onActivated)
	{
		if (onActivated == null)
		{
			throw new ArgumentNullException("onActivated");
		}
		_onActivated = onActivated;
	}

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetActivatedTrigger(_onActivated);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		widget.Activated += OnWidgetActivated;
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		widget.Activated -= OnWidgetActivated;
	}

	/// <summary>
	/// Called when the widget was activated.
	/// </summary>
	private void OnWidgetActivated(object? sender, EventArgs e)
	{
		_onActivated(Widget);
		Triggered?.Invoke(this, EventArgs.Empty);
	}
}
