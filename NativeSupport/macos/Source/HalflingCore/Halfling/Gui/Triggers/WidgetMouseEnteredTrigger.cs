using System;
using Halfling.Events;
using Halfling.Gui.Components.Triggers;

namespace Halfling.Gui.Triggers;

/// <summary>
/// A widget trigger that is triggered when the mouse cursor enters the attached widget.
/// </summary>
public class WidgetMouseEnteredTrigger : BaseWidgetTrigger, ITrigger
{
	private readonly Action<Widget> _onMouseEntered;

	/// <summary>
	/// Invoked when the trigger occurs.
	/// </summary>
	public event EventHandler<EventArgs>? Triggered;

	/// <summary>
	/// Creates a new WidgetMouseEnteredTrigger that calls the specified delegate when the trigger is activated.
	/// </summary>
	public WidgetMouseEnteredTrigger(Action<Widget> onMouseEntered)
	{
		if (onMouseEntered == null)
		{
			throw new ArgumentNullException("onMouseEntered");
		}
		_onMouseEntered = onMouseEntered;
	}

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetMouseEnteredTrigger(_onMouseEntered);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		widget.MouseEntered += OnWidgetMouseEntered;
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		widget.MouseEntered -= OnWidgetMouseEntered;
	}

	/// <summary>
	/// Called when the mouse cursor enters the attached widget.
	/// </summary>
	private void OnWidgetMouseEntered(object? sender, EventArgs e)
	{
		_onMouseEntered(Widget);
		Triggered?.Invoke(this, EventArgs.Empty);
	}
}
