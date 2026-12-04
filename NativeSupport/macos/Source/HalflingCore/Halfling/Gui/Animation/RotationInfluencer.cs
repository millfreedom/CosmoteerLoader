using System;
using Halfling.Geometry;
using Halfling.Gui.Components.Animation;
using Halfling.Timing;

namespace Halfling.Gui.Animation;

/// <summary>
/// An animation influencer that influences the rotation of a widget.
/// </summary>
public class RotationInfluencer : IAnimInfluencer
{
	private readonly InfluencerWeightFunc _weightFunc;

	/// <summary>
	/// Gets or sets the desired rotation of the widget.
	/// </summary>
	public Angle Rotation { get; set; }

	/// <summary>
	/// Returns whether the animated widget should be rendered even when it is inactive so long as this influencer isn't done.
	/// </summary>
	public bool ForceWidgetRendering { get; }

	/// <summary>
	/// Creates a new RotationInfluencer that influences the rotation of a widget.
	/// </summary>
	/// <param name="rotation">The desired rotation of the widget.</param>
	/// <param name="weightFunc">A delegate that returns either the weight of this influencer or null if this influencer is done and can be removed.</param>
	/// <param name="forceWidgetRendering">Whether the animated widget should be rendered even when it is inactive so long as this influencer isn't done.</param>
	public RotationInfluencer(Angle rotation, InfluencerWeightFunc weightFunc, bool forceWidgetRendering = false)
	{
		if (weightFunc == null)
		{
			throw new ArgumentNullException("weightFunc");
		}
		Rotation = rotation;
		_weightFunc = weightFunc;
		ForceWidgetRendering = forceWidgetRendering;
	}

	/// <summary>
	/// Will be called when this influencer should add property values to be animated.
	/// </summary>
	/// <returns>True if this influencer is still influenceing the animation state of the Widget, or false if it is done and can be removed.</returns>
	public bool AddPropertyValues(IAnimatorPropertyValues values)
	{
		float? weight = _weightFunc();
		if (weight.HasValue)
		{
			values.AddValue(AnimProps.Rotation, Rotation, weight.Value);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns a new RotationInfluencer that animates from the specified rotation to the base rotation over the specified duration.
	/// </summary>
	/// <param name="easing">An optional easing function (such as those in Mathx) that will be applied to the tween. If null, the tween will be linear.</param>
	/// <param name="forceWidgetRendering">Whether the animated widget should be rendered even when it is inactive so long as this influencer isn't done.</param>
	/// <param name="clock">The Clock that provides the current time for tween calculations. If null, then App.Clock will be used.</param>
	public static RotationInfluencer TweenFrom(Angle rotation, Time duration, EasingFunc? easing = null, bool forceWidgetRendering = false, Clock? clock = null)
	{
		if (clock == null)
		{
			clock = App.Clock;
		}
		Time startTime = clock.Time;
		Time endTime = startTime + duration;
		return new RotationInfluencer(rotation, _WeightFunc, forceWidgetRendering);
		float? _WeightFunc()
		{
			Time curTime = clock.Time;
			if (curTime >= endTime)
			{
				return null;
			}
			if (easing != null)
			{
				return easing(1f, 0f, Mathx.InverseLerp(startTime, endTime, curTime));
			}
			return Mathx.InverseLerp(endTime, startTime, curTime);
		}
	}

	/// <summary>
	/// Returns a new RotationInfluencer that animates to the specified rotation from the base rotation over the specified duration.
	/// </summary>
	/// <param name="easing">An optional easing function (such as those in Mathx) that will be applied to the tween. If null, the tween will be linear.</param>
	/// <param name="forceWidgetRendering">Whether the animated widget should be rendered even when it is inactive so long as this influencer isn't done.</param>
	/// <param name="clock">The Clock that provides the current time for tween calculations. If null, then App.Clock will be used.</param>
	public static RotationInfluencer TweenTo(Angle rotation, Time duration, EasingFunc? easing = null, bool forceWidgetRendering = false, Clock? clock = null)
	{
		if (clock == null)
		{
			clock = App.Clock;
		}
		Time startTime = clock.Time;
		Time endTime = startTime + duration;
		return new RotationInfluencer(rotation, _WeightFunc, forceWidgetRendering);
		float? _WeightFunc()
		{
			Time curTime = clock.Time;
			if (curTime >= endTime)
			{
				return null;
			}
			if (easing != null)
			{
				return easing(0f, 1f, Mathx.InverseLerp(startTime, endTime, curTime));
			}
			return Mathx.InverseLerp(startTime, endTime, curTime);
		}
	}
}
