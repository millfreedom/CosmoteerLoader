using System;
using Halfling.Gui.Components.Triggers;

namespace Halfling.Gui.Triggers.TweenTriggers;

/// <summary>
/// A widget trigger that causes a tween while the mouse is over the attached widget.
/// </summary>
public class WidgetMouseOverTweenTrigger : BaseWidgetTweenTrigger
{
	/// <summary>
	/// Creates a new WidgetMouseOverTweenTrigger.
	/// </summary>
	/// <param name="addInfluencers">The method that will be called when necessary to add the influencers to the widget.</param>
	public WidgetMouseOverTweenTrigger(AddInfluencersCallback addInfluencers)
		: base(addInfluencers)
	{
	}

	/// <summary>
	/// Initializes a new WidgetMouseOverTweenTrigger by copying all of the base settings from the specified other WidgetMouseOverTweenTrigger.
	/// This constructor should be used when cloning a WidgetMouseOverTweenTrigger.
	/// </summary>
	/// <param name="copyFrom"></param>
	protected WidgetMouseOverTweenTrigger(WidgetMouseOverTweenTrigger copyFrom)
		: base(copyFrom)
	{
	}

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetMouseOverTweenTrigger(this);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		widget.MouseEntered += OnWidgetMouseEntered;
		widget.MouseLeft += OnWidgetMouseLeft;
		if (widget.IsMouseOver)
		{
			StartTween();
		}
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		widget.MouseEntered -= OnWidgetMouseEntered;
		widget.MouseLeft -= OnWidgetMouseLeft;
		StopTween();
	}

	/// <summary>
	/// Called when the mouse cursor has entered the attached widget.
	/// </summary>
	private void OnWidgetMouseEntered(object? sender, EventArgs e)
	{
		StartTween();
	}

	/// <summary>
	/// Called when the mouse cursor has left the attached widget.
	/// </summary>
	private void OnWidgetMouseLeft(object? sender, EventArgs e)
	{
		StopTween();
	}
}
