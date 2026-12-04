using System;
using Halfling.Gui.Components.Triggers;

namespace Halfling.Gui.Triggers.TweenTriggers;

/// <summary>
/// A widget trigger that causes a tween while the widget is itself set to be active.
/// </summary>
public class WidgetSelfActiveTweenTrigger : BaseWidgetTweenTrigger
{
	/// <summary>
	/// Creates a new WidgetSelfActiveTweenTrigger.
	/// </summary>
	/// <param name="addInfluencers">The method that will be called when necessary to add the influencers to the widget.</param>
	public WidgetSelfActiveTweenTrigger(AddInfluencersCallback addInfluencers)
		: base(addInfluencers)
	{
	}

	/// <summary>
	/// Initializes a new WidgetSelfActiveTweenTrigger by copying all of the base settings from the specified other WidgetActiveTweenTrigger.
	/// This constructor should be used when cloning a WidgetActiveTweenTrigger.
	/// </summary>
	protected WidgetSelfActiveTweenTrigger(WidgetSelfActiveTweenTrigger copyFrom)
		: base(copyFrom)
	{
	}

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetSelfActiveTweenTrigger(this);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		widget.SelfActivated += OnWidgetSelfActivated;
		widget.SelfDeactivated += OnWidgetSelfDeactivated;
		if (widget.SelfActive)
		{
			StartTween();
		}
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		widget.SelfActivated -= OnWidgetSelfActivated;
		widget.SelfDeactivated -= OnWidgetSelfDeactivated;
		StopTween();
	}

	/// <summary>
	/// Called when the attached widget has become active.
	/// </summary>
	private void OnWidgetSelfActivated(object? sender, EventArgs e)
	{
		StartTween();
	}

	/// <summary>
	/// Called when the attached widget has become inactive.
	/// </summary>
	private void OnWidgetSelfDeactivated(object? sender, EventArgs e)
	{
		StopTween();
	}
}
