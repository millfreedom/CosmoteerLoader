using System;
using Halfling.Events;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Triggers;
using Halfling.Input;

namespace Halfling.Gui.Triggers;

/// <summary>
/// A widget trigger that is triggered when the mouse cursor is pressed over the attached widget.
/// </summary>
public class WidgetMousePressedTrigger : BaseWidgetTrigger, ITrigger
{
	private readonly IInputButton _btn;

	private readonly Action<Widget> _onMousePressed;

	/// <summary>
	/// Invoked when the trigger occurs.
	/// </summary>
	public event EventHandler<EventArgs>? Triggered;

	/// <summary>
	/// Creates a new WidgetMousePressedTrigger that calls the specified delegate when the trigger is activated.
	/// </summary>
	/// <param name="mouseButton">The mouse IInputButton that must be pressed over the attached widget to trigger.</param>
	public WidgetMousePressedTrigger(IInputButton mouseButton, Action<Widget> onMousePressed)
	{
		if (mouseButton == null)
		{
			throw new ArgumentNullException("mouseButton");
		}
		if (onMousePressed == null)
		{
			throw new ArgumentNullException("onMousePressed");
		}
		_btn = mouseButton;
		_onMousePressed = onMousePressed;
	}

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetMousePressedTrigger(_btn, _onMousePressed);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		widget.RegisterMouseButtonPressed(_btn, OnWidgetMousePressed);
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		widget.UnregisterMouseButtonPressed(_btn, OnWidgetMousePressed);
	}

	/// <summary>
	/// Called when the mouse cursor is pressed over the attached widget.
	/// </summary>
	private void OnWidgetMousePressed(object? sender, InputButtonEventArgs inputButtonEventArgs)
	{
		_onMousePressed(Widget);
		Triggered?.Invoke(this, EventArgs.Empty);
	}
}
