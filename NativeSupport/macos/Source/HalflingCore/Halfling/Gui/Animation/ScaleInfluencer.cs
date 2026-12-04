using System;
using Halfling.Geometry;
using Halfling.Gui.Components.Animation;
using Halfling.Timing;

namespace Halfling.Gui.Animation;

/// <summary>
/// An animation influencer that influences the scale factor of a widget.
/// </summary>
public class ScaleInfluencer : IAnimInfluencer
{
	private readonly InfluencerWeightFunc _weightFunc;

	/// <summary>
	/// Gets or sets the desired scale factor of the widget.
	/// </summary>
	public Vector2 Scale { get; set; }

	/// <summary>
	/// Gets or sets the spatial dimensions that should be influenced.
	/// </summary>
	public DimensionMask Mask { get; set; }

	/// <summary>
	/// Returns whether the animated widget should be rendered even when it is inactive so long as this influencer isn't done.
	/// </summary>
	public bool ForceWidgetRendering { get; }

	/// <summary>
	/// Creates a new ScaleInfluencer that influences the scale factor of a widget.
	/// </summary>
	/// <param name="scale">The desired scale factor of the widget.</param>
	/// <param name="weightFunc">A delegate that returns either the weight of this influencer or null if this influencer is done and can be removed.</param>
	/// <param name="forceWidgetRendering">Whether the animated widget should be rendered even when it is inactive so long as this influencer isn't done.</param>
	/// <param name="mask">The spatial dimensions that should be influenced.</param>
	public ScaleInfluencer(Vector2 scale, InfluencerWeightFunc weightFunc, bool forceWidgetRendering = false, DimensionMask mask = DimensionMask.All)
	{
		if (weightFunc == null)
		{
			throw new ArgumentNullException("weightFunc");
		}
		Scale = scale;
		_weightFunc = weightFunc;
		Mask = mask;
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
			if ((Mask & DimensionMask.X) != 0)
			{
				values.AddValue(AnimProps.XScale, Scale.X, weight.Value);
			}
			if ((Mask & DimensionMask.Y) != 0)
			{
				values.AddValue(AnimProps.YScale, Scale.Y, weight.Value);
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns a new ScaleInfluencer that animates from the specified scale factor to the base scale factor over the specified duration.
	/// </summary>
	/// <param name="easing">An optional easing function (such as those in Mathx) that will be applied to the tween. If null, the tween will be linear.</param>
	/// <param name="forceWidgetRendering">Whether the animated widget should be rendered even when it is inactive so long as this influencer isn't done.</param>
	/// <param name="mask">The spatial dimensions that should be influenced.</param>
	/// <param name="clock">The Clock that provides the current time for tween calculations. If null, then App.Clock will be used.</param>
	public static ScaleInfluencer TweenFrom(Vector2 scale, Time duration, EasingFunc? easing = null, bool forceWidgetRendering = false, DimensionMask mask = DimensionMask.All, Clock? clock = null)
	{
		if (clock == null)
		{
			clock = App.Clock;
		}
		Time startTime = clock.Time;
		Time endTime = startTime + duration;
		return new ScaleInfluencer(scale, _WeightFunc, forceWidgetRendering, mask);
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
	/// Returns a new ScaleInfluencer that animates to the specified scale facot from the base scale factor over the specified duration.
	/// </summary>
	/// <param name="easing">An optional easing function (such as those in Mathx) that will be applied to the tween. If null, the tween will be linear.</param>
	/// <param name="forceWidgetRendering">Whether the animated widget should be rendered even when it is inactive so long as this influencer isn't done.</param>
	/// <param name="mask">The spatial dimensions that should be influenced.</param>
	/// <param name="clock">The Clock that provides the current time for tween calculations. If null, then App.Clock will be used.</param>
	public static ScaleInfluencer TweenTo(Vector2 scale, Time duration, EasingFunc? easing = null, bool forceWidgetRendering = false, DimensionMask mask = DimensionMask.All, Clock? clock = null)
	{
		if (clock == null)
		{
			clock = App.Clock;
		}
		Time startTime = clock.Time;
		Time endTime = startTime + duration;
		return new ScaleInfluencer(scale, _WeightFunc, forceWidgetRendering, mask);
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
