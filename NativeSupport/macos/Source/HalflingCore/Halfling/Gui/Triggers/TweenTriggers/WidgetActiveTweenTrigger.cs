using System;
using Halfling.Gui.Components.Triggers;

namespace Halfling.Gui.Triggers.TweenTriggers;

/// <summary>
/// A widget trigger that causes a tween while the widget is active.
/// </summary>
public class WidgetActiveTweenTrigger : BaseWidgetTweenTrigger
{
	/// <summary>
	/// Creates a new WidgetActiveTweenTrigger.
	/// </summary>
	/// <param name="addInfluencers">The method that will be called when necessary to add the influencers to the widget.</param>
	public WidgetActiveTweenTrigger(AddInfluencersCallback addInfluencers)
		: base(addInfluencers)
	{
	}

	/// <summary>
	/// Initializes a new WidgetActiveTweenTrigger by copying all of the base settings from the specified other WidgetActiveTweenTrigger.
	/// This constructor should be used when cloning a WidgetActiveTweenTrigger.
	/// </summary>
	protected WidgetActiveTweenTrigger(WidgetActiveTweenTrigger copyFrom)
		: base(copyFrom)
	{
	}

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetActiveTweenTrigger(this);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		widget.Activated += OnWidgetActivated;
		widget.Deactivated += OnWidgetDeactivated;
		if (widget.IsActive)
		{
			StartTween();
		}
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		widget.Activated -= OnWidgetActivated;
		widget.Deactivated -= OnWidgetDeactivated;
		StopTween();
	}

	/// <summary>
	/// Called when the attached widget has become active.
	/// </summary>
	private void OnWidgetActivated(object? sender, EventArgs e)
	{
		StartTween();
	}

	/// <summary>
	/// Called when the attached widget has become inactive.
	/// </summary>
	private void OnWidgetDeactivated(object? sender, EventArgs e)
	{
		StopTween();
	}
}
