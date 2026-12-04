using System;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Triggers;
using Halfling.Input;

namespace Halfling.Gui.Triggers.TweenTriggers;

/// <summary>
/// A widget trigger that causes a tween while the mouse is pressed down over the attached widget.
/// </summary>
public class WidgetMousePressedTweenTrigger : BaseWidgetTweenTrigger
{
	private readonly IInputButton _btn;

	/// <summary>
	/// Creates a new WidgetMousePressedTweenTrigger.
	/// </summary>
	/// <param name="mouseButton">The IInputButton that when pressed over the attached widget will trigger the tween.</param>
	/// <param name="addInfluencers">The method that will be called when necessary to add the influencers to the widget.</param>
	public WidgetMousePressedTweenTrigger(IInputButton mouseButton, AddInfluencersCallback addInfluencers)
		: base(addInfluencers)
	{
		if (mouseButton == null)
		{
			throw new ArgumentNullException("mouseButton");
		}
		_btn = mouseButton;
	}

	/// <summary>
	/// Initializes a new WidgetMousePressedTweenTrigger by copying all of the base settings from the specified other WidgetMousePressedTweenTrigger.
	/// This constructor should be used when cloning a WidgetMousePressedTweenTrigger.
	/// </summary>
	protected WidgetMousePressedTweenTrigger(WidgetMousePressedTweenTrigger copyFrom)
		: base(copyFrom)
	{
		_btn = copyFrom._btn;
	}

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetMousePressedTweenTrigger(this);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		widget.RegisterMouseButtonPressed(_btn, OnWidgetMousePressed);
		widget.RegisterMouseButtonReleased(_btn, OnWidgetMouseReleased);
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		widget.UnregisterMouseButtonPressed(_btn, OnWidgetMousePressed);
		widget.UnregisterMouseButtonReleased(_btn, OnWidgetMouseReleased);
		StopTween();
	}

	/// <summary>
	/// Called when the mouse cursor has entered the attached widget.
	/// </summary>
	private void OnWidgetMousePressed(object? sender, InputButtonEventArgs inputButtonEventArgs)
	{
		StartTween();
	}

	/// <summary>
	/// Called when the mouse cursor has left the attached widget.
	/// </summary>
	private void OnWidgetMouseReleased(object? sender, InputButtonEventArgs inputButtonEventArgs)
	{
		StopTween();
	}
}
