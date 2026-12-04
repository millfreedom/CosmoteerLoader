using System;
using Halfling.Graphics;
using Halfling.Gui.Components.Animation;
using Halfling.Gui.Components.Graphics;
using Halfling.Timing;

namespace Halfling.Gui.Animation;

/// <summary>
/// An animation influencer that influences the vertex color of a particular GuiSprite object.
/// </summary>
public class GuiSpriteVertexColorInfluencer : IAnimInfluencer
{
	private readonly InfluencerWeightFunc _weightFunc;

	private readonly AnimProps.GuiSpriteVertexRed _redProp;

	private readonly AnimProps.GuiSpriteVertexGreen _greenProp;

	private readonly AnimProps.GuiSpriteVertexBlue _blueProp;

	private readonly AnimProps.GuiSpriteVertexAlpha _alphaProp;

	/// <summary>
	/// Gets or sets the desired color of the GuiSprite.
	/// </summary>
	public Color Color { get; set; }

	/// <summary>
	/// Gets or sets the color channels that should be influenced.
	/// </summary>
	public ColorChannelMask Mask { get; set; }

	/// <summary>
	/// Returns whether the animated widget should be rendered even when it is inactive so long as this influencer isn't done.
	/// </summary>
	public bool ForceWidgetRendering { get; }

	/// <summary>
	/// Creates a new GuiSpriteVertexColorInfluencer that influences the color of the specified GuiSprite object.
	/// </summary>
	/// <param name="guiSprite">The GuiSprite object whose color will be influenced.</param>
	/// <param name="color">The desired color of the GuiSprite.</param>
	/// <param name="weightFunc">A delegate that returns either the weight of this influencer or null if this influencer is done and can be removed.</param>
	/// <param name="forceWidgetRendering">Whether the animated widget should be rendered even when it is inactive so long as this influencer isn't done.</param>
	/// <param name="mask">The color channels that should be influenced.</param>
	public GuiSpriteVertexColorInfluencer(GuiSprite guiSprite, Color color, InfluencerWeightFunc weightFunc, bool forceWidgetRendering = false, ColorChannelMask mask = ColorChannelMask.All)
	{
		if (guiSprite == null)
		{
			throw new ArgumentNullException("guiSprite");
		}
		if (weightFunc == null)
		{
			throw new ArgumentNullException("weightFunc");
		}
		Color = color;
		_weightFunc = weightFunc;
		Mask = mask;
		ForceWidgetRendering = forceWidgetRendering;
		_redProp = new AnimProps.GuiSpriteVertexRed(guiSprite);
		_greenProp = new AnimProps.GuiSpriteVertexGreen(guiSprite);
		_blueProp = new AnimProps.GuiSpriteVertexBlue(guiSprite);
		_alphaProp = new AnimProps.GuiSpriteVertexAlpha(guiSprite);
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
			if ((Mask & ColorChannelMask.R) != 0)
			{
				values.AddValue(_redProp, Color.R, weight.Value);
			}
			if ((Mask & ColorChannelMask.G) != 0)
			{
				values.AddValue(_greenProp, Color.G, weight.Value);
			}
			if ((Mask & ColorChannelMask.B) != 0)
			{
				values.AddValue(_blueProp, Color.B, weight.Value);
			}
			if ((Mask & ColorChannelMask.A) != 0)
			{
				values.AddValue(_alphaProp, Color.A, weight.Value);
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns a new GuiSpriteVertexColorInfluencer that animates from the specified color to the base color over the specified duration.
	/// </summary>
	/// <param name="easing">An optional easing function (such as those in Mathx) that will be applied to the tween. If null, the tween will be linear.</param>
	/// <param name="forceWidgetRendering">Whether the animated widget should be rendered even when it is inactive so long as this influencer isn't done.</param>
	/// <param name="mask">The color channels that should be influenced.</param>
	/// <param name="clock">The Clock that provides the current time for tween calculations. If null, then App.Clock will be used.</param>
	public static GuiSpriteVertexColorInfluencer TweenFrom(GuiSprite guiSprite, Color color, Time duration, EasingFunc? easing = null, bool forceWidgetRendering = false, ColorChannelMask mask = ColorChannelMask.All, Clock? clock = null)
	{
		if (clock == null)
		{
			clock = App.Clock;
		}
		Time startTime = clock.Time;
		Time endTime = startTime + duration;
		return new GuiSpriteVertexColorInfluencer(guiSprite, color, _WeightFunc, forceWidgetRendering, mask);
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
	/// Returns a new GuiSpriteVertexColorInfluencer that animates to the specified color from the base color over the specified duration.
	/// </summary>
	/// <param name="easing">An optional easing function (such as those in Mathx) that will be applied to the tween. If null, the tween will be linear.</param>
	/// <param name="forceWidgetRendering">Whether the animated widget should be rendered even when it is inactive so long as this influencer isn't done.</param>
	/// <param name="mask">The color channels that should be influenced.</param>
	/// <param name="clock">The Clock that provides the current time for tween calculations. If null, then App.Clock will be used.</param>
	public static GuiSpriteVertexColorInfluencer TweenTo(GuiSprite guiSprite, Color color, Time duration, EasingFunc? easing = null, bool forceWidgetRendering = false, ColorChannelMask mask = ColorChannelMask.All, Clock? clock = null)
	{
		if (clock == null)
		{
			clock = App.Clock;
		}
		Time startTime = clock.Time;
		Time endTime = startTime + duration;
		return new GuiSpriteVertexColorInfluencer(guiSprite, color, _WeightFunc, forceWidgetRendering, mask);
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
