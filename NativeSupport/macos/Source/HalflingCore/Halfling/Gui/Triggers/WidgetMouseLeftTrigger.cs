using System;
using Halfling.Events;
using Halfling.Gui.Components.Triggers;

namespace Halfling.Gui.Triggers;

/// <summary>
/// A widget trigger that is triggered when the mouse cursor leaves the attached widget.
/// </summary>
public class WidgetMouseLeftTrigger : BaseWidgetTrigger, ITrigger
{
	private readonly Action<Widget> _onMouseLeft;

	/// <summary>
	/// Invoked when the trigger occurs.
	/// </summary>
	public event EventHandler<EventArgs>? Triggered;

	/// <summary>
	/// Creates a new WidgetMouseLeftTrigger that calls the specified delegate when the trigger is activated.
	/// </summary>
	public WidgetMouseLeftTrigger(Action<Widget> onMouseLeft)
	{
		if (onMouseLeft == null)
		{
			throw new ArgumentNullException("onMouseLeft");
		}
		_onMouseLeft = onMouseLeft;
	}

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetMouseLeftTrigger(_onMouseLeft);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		widget.MouseLeft += OnWidgetMouseLeft;
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		widget.MouseLeft -= OnWidgetMouseLeft;
	}

	/// <summary>
	/// Called when the mouse cursor leaves the attached widget.
	/// </summary>
	private void OnWidgetMouseLeft(object? sender, EventArgs e)
	{
		_onMouseLeft(Widget);
		Triggered?.Invoke(this, EventArgs.Empty);
	}
}
