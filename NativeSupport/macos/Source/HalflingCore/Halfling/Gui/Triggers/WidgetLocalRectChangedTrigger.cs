using System;
using Halfling.Events;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Triggers;

namespace Halfling.Gui.Triggers;

/// <summary>
/// A Widget trigger that is triggered when the attached widget's local rect changes.
/// </summary>
public class WidgetLocalRectChangedTrigger : BaseWidgetTrigger, ITrigger
{
	private readonly Action<Widget, RectEventArgs> _onActivated;

	private EventHandler<EventArgs>? e_triggered;

	/// <summary>
	/// Invoked when the trigger occurs.
	/// </summary>
	public event EventHandler<RectEventArgs>? Triggered;

	/// <summary>
	/// Invoked when the trigger occurs.
	/// </summary>
	event EventHandler<EventArgs>? ITrigger.Triggered
	{
		add
		{
			e_triggered = (EventHandler<EventArgs>)Delegate.Combine(e_triggered, value);
		}
		remove
		{
			e_triggered = (EventHandler<EventArgs>)Delegate.Remove(e_triggered, value);
		}
	}

	/// <summary>
	/// Creates a new WidgetLocalRectChangedTrigger that calls the specified delegate when the trigger is actiavted.
	/// </summary>
	public WidgetLocalRectChangedTrigger(Action<Widget, RectEventArgs> onActivated)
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
		return new WidgetLocalRectChangedTrigger(_onActivated);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		widget.LocalRectChanged += OnWidgetLocalRectChanged;
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		widget.LocalRectChanged -= OnWidgetLocalRectChanged;
	}

	/// <summary>
	/// Called when the widget's local rect has changed.
	/// </summary>
	private void OnWidgetLocalRectChanged(object? sender, RectEventArgs e)
	{
		_onActivated(Widget, e);
		Triggered?.Invoke(this, e);
		e_triggered?.Invoke(this, e);
	}
}
