using System;
using Halfling.Events;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Triggers;
using Halfling.Input;

namespace Halfling.Gui.Triggers;

/// <summary>
/// A widget trigger that is triggered when the mouse cursor is released over the attached widget.
/// </summary>
public class WidgetMouseReleasedTrigger : BaseWidgetTrigger, ITrigger
{
	private readonly IInputButton _btn;

	private readonly Action<Widget> _onMouseReleased;

	/// <summary>
	/// Invoked when the trigger occurs.
	/// </summary>
	public event EventHandler<EventArgs>? Triggered;

	/// <summary>
	/// Creates a new WidgetMouseReleasedTrigger that calls the specified delegate when the trigger is activated.
	/// </summary>
	/// <param name="mouseButton">The mouse IInputButton that must be released over the attached widget to trigger.</param>
	public WidgetMouseReleasedTrigger(IInputButton mouseButton, Action<Widget> onMouseReleased)
	{
		if (mouseButton == null)
		{
			throw new ArgumentNullException("mouseButton");
		}
		if (onMouseReleased == null)
		{
			throw new ArgumentNullException("onMouseReleased");
		}
		_btn = mouseButton;
		_onMouseReleased = onMouseReleased;
	}

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetMouseReleasedTrigger(_btn, _onMouseReleased);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		widget.RegisterMouseButtonReleased(_btn, OnWidgetMouseReleased);
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		widget.UnregisterMouseButtonReleased(_btn, OnWidgetMouseReleased);
	}

	/// <summary>
	/// Called when the mouse cursor is pressed over the attached widget.
	/// </summary>
	private void OnWidgetMouseReleased(object? sender, InputButtonEventArgs inputButtonEventArgs)
	{
		_onMouseReleased(Widget);
		Triggered?.Invoke(this, EventArgs.Empty);
	}
}
