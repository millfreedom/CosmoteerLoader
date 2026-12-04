using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Animation;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Timing;

namespace Halfling.Gui.Components.Animation;

/// <summary>
/// Allows the position, rotation, scale, and color of a Widget to be animated according to some number of weighted animation influencers.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetAnimator : WidgetComponent
{
	/// <summary>
	/// Wraps an IAnimInfluencer with its TaskCompletionSource that is completed when the influencer is done.
	/// </summary>
	private class InfluencerInfo
	{
		public readonly IAnimInfluencer Influencer;

		public readonly TaskCompletionSource CompletionSource = new TaskCompletionSource();

		public InfluencerInfo(IAnimInfluencer influencer)
		{
			Influencer = influencer;
		}
	}

	/// <summary>
	/// A private implementation of the IAnimatorPropertyValues interface.
	/// </summary>
	private class AnimatorPropertyValues : IAnimatorPropertyValues
	{
		private readonly WidgetAnimator _animator;

		private readonly Dictionary<IAnimPropertyType, (float Value, float Weight)> _curValues = new Dictionary<IAnimPropertyType, (float, float)>();

		private readonly Dictionary<IAnimPropertyType, float> _initialValues = new Dictionary<IAnimPropertyType, float>();

		private readonly List<IAnimPropertyType> _toRemove = new List<IAnimPropertyType>();

		/// <summary>
		/// Creates the AnimatorPropertyValues object.
		/// </summary>
		public AnimatorPropertyValues(WidgetAnimator animator)
		{
			_animator = animator;
		}

		/// <summary>
		/// Adds a property value of the specified weight to be animated with all the other properties.
		/// </summary>
		public void AddValue(IAnimPropertyType propertyType, float value, float weight)
		{
			if (!_initialValues.ContainsKey(propertyType))
			{
				_initialValues.Add(propertyType, propertyType.GetCurrentValue(_animator.Widget));
			}
			if (_curValues.TryGetValue(propertyType, out (float, float) valueAndWeight))
			{
				valueAndWeight.Item1 += value * weight;
				valueAndWeight.Item2 += weight;
				_curValues[propertyType] = valueAndWeight;
			}
			else
			{
				valueAndWeight = (value * weight, weight);
				_curValues.Add(propertyType, valueAndWeight);
			}
		}

		/// <summary>
		/// Should be called after all values are added to apply the property values and clear out the properties for next frame.
		/// </summary>
		public void ApplyAndReset()
		{
			IAnimPropertyType key;
			foreach (KeyValuePair<IAnimPropertyType, (float, float)> curValue in _curValues)
			{
				curValue.Deconstruct(out key, out var value);
				(float, float) tuple = value;
				IAnimPropertyType propertyType = key;
				float value2 = tuple.Item1;
				float weight = tuple.Item2;
				float finalVal = CalculateFinalValue(value2, weight, _initialValues[propertyType]);
				propertyType.SetValue(_animator.Widget, finalVal);
			}
			foreach (KeyValuePair<IAnimPropertyType, float> initialValue in _initialValues)
			{
				initialValue.Deconstruct(out key, out var value3);
				IAnimPropertyType propertyType2 = key;
				float initValue = value3;
				if (!_curValues.ContainsKey(propertyType2))
				{
					propertyType2.SetValue(_animator.Widget, initValue);
					_toRemove.Add(propertyType2);
				}
			}
			for (int i = 0; i < _toRemove.Count; i++)
			{
				_initialValues.Remove(_toRemove[i]);
			}
			_toRemove.Clear();
			_curValues.Clear();
		}

		/// <summary>
		/// Calculates the final value to be applied to a property.
		/// </summary>
		private static float CalculateFinalValue(float totalValue, float totalWeight, float baseValue)
		{
			if (totalWeight >= 1f)
			{
				return totalValue / totalWeight;
			}
			return totalValue + (1f - totalWeight) * baseValue;
		}
	}

	private readonly List<InfluencerInfo> _activeInfluencers = new List<InfluencerInfo>();

	private readonly AnimatorPropertyValues _propertyValues;

	private bool _needsAnimate;

	/// <summary>
	/// Gets whether the attached widget has any currently-active animation influencers.
	/// </summary>
	public bool HasActiveInfluencers => _activeInfluencers.Count > 0;

	/// <summary>
	/// Creates a new WidgetAnimator.
	/// </summary>
	public WidgetAnimator()
	{
		_propertyValues = new AnimatorPropertyValues(this);
		SelfActivated += OnSelfActivated;
		SelfDeactivated += OnSelfDeactivated;
	}

	/// <summary>
	/// Adds the specified animation influencer that will influence the attached Widget's animation.
	/// The added influencers will *not* be copied by the CopySettingsFrom method.
	/// </summary>
	/// <returns>A task that is completed when the specified animation influencer is done and has been removed from this WidgetAnimator.</returns>
	public Task AddActiveInfluencer(IAnimInfluencer influencer)
	{
		if (influencer == null)
		{
			throw new ArgumentNullException("influencer");
		}
		InfluencerInfo ii = new InfluencerInfo(influencer);
		_activeInfluencers.Add(ii);
		if (_activeInfluencers.Count == 1)
		{
			Widget widget = Widget;
			if (widget != null && widget.IsRenderingActive && SelfActive)
			{
				ActivateAnimation();
			}
		}
		return ii.CompletionSource.Task;
	}

	/// <summary>
	/// Removes the specified animation influencer so that it will no longer influence the attached Widget's animation.
	/// </summary>
	/// <returns>Whether or not the specified influencer had been added (and not removed) from this WidgetAnimator.</returns>
	/// <remarks>The task returned by AddActiveInfluencer will *not* be completed when the animation influencer is removed via this method.</remarks>
	public bool RemoveActiveInfluencer(IAnimInfluencer influencer)
	{
		if (influencer == null)
		{
			throw new ArgumentNullException("influencer");
		}
		int index = _activeInfluencers.FindIndex((InfluencerInfo ii) => ii.Influencer == influencer);
		if (index >= 0)
		{
			_activeInfluencers.RemoveAt(index);
			if (_activeInfluencers.Count == 0)
			{
				Widget widget = Widget;
				if (widget != null && widget.IsRenderingActive && SelfActive)
				{
					DeactivateAnimation();
				}
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Animates the attached widget from the specified offset to the base offset over the specified duration.
	/// </summary>
	/// <param name="easing">An optional easing function (such as those in Mathx) that will be applied to the tween. If null, the tween will be linear.</param>
	/// <param name="forceWidgetRendering">Whether the attached widget should be rendered even when it is inactive so long as this tween is still running.</param>
	/// <param name="mask">The spatial dimensions that should be influenced.</param>
	/// <param name="clock">The Clock that provides the current time for tween calculations. If null, then App.Clock will be used.</param>
	/// <returns>A task that is completed when the animation is done.</returns>
	public Task TweenOffsetFrom(Vector2 offset, Time duration, EasingFunc? easing = null, bool forceWidgetRendering = false, DimensionMask mask = DimensionMask.All, Clock? clock = null)
	{
		return AddActiveInfluencer(OffsetInfluencer.TweenFrom(offset, duration, easing, forceWidgetRendering, mask, clock));
	}

	/// <summary>
	/// Animates the attached widget to the specified offset from the base offset over the specified duration.
	/// </summary>
	/// <param name="easing">An optional easing function (such as those in Mathx) that will be applied to the tween. If null, the tween will be linear.</param>
	/// <param name="forceWidgetRendering">Whether the attached widget should be rendered even when it is inactive so long as this tween is still running.</param>
	/// <param name="mask">The spatial dimensions that should be influenced.</param>
	/// <param name="clock">The Clock that provides the current time for tween calculations. If null, then App.Clock will be used.</param>
	/// <returns>A task that is completed when the animation is done.</returns>
	public Task TweenOffsetTo(Vector2 offset, Time duration, EasingFunc? easing = null, bool forceWidgetRendering = false, DimensionMask mask = DimensionMask.All, Clock? clock = null)
	{
		return AddActiveInfluencer(OffsetInfluencer.TweenTo(offset, duration, easing, forceWidgetRendering, mask, clock));
	}

	/// <summary>
	/// Animates the attached widget from the specified scale factor to the base scale factor over the specified duration.
	/// </summary>
	/// <param name="easing">An optional easing function (such as those in Mathx) that will be applied to the tween. If null, the tween will be linear.</param>
	/// <param name="forceWidgetRendering">Whether the attached widget should be rendered even when it is inactive so long as this tween is still running.</param>
	/// <param name="mask">The spatial dimensions that should be influenced.</param>
	/// <param name="clock">The Clock that provides the current time for tween calculations. If null, then App.Clock will be used.</param>
	/// <returns>A task that is completed when the animation is done.</returns>
	public Task TweenScaleFrom(Vector2 scale, Time duration, EasingFunc? easing = null, bool forceWidgetRendering = false, DimensionMask mask = DimensionMask.All, Clock? clock = null)
	{
		return AddActiveInfluencer(ScaleInfluencer.TweenFrom(scale, duration, easing, forceWidgetRendering, mask, clock));
	}

	/// <summary>
	/// Animates the attached widget to the specified scale factor from the base scale factor over the specified duration.
	/// </summary>
	/// <param name="easing">An optional easing function (such as those in Mathx) that will be applied to the tween. If null, the tween will be linear.</param>
	/// <param name="forceWidgetRendering">Whether the attached widget should be rendered even when it is inactive so long as this tween is still running.</param>
	/// <param name="mask">The spatial dimensions that should be influenced.</param>
	/// <param name="clock">The Clock that provides the current time for tween calculations. If null, then App.Clock will be used.</param>
	/// <returns>A task that is completed when the animation is done.</returns>
	public Task TweenScaleTo(Vector2 scale, Time duration, EasingFunc? easing = null, bool forceWidgetRendering = false, DimensionMask mask = DimensionMask.All, Clock? clock = null)
	{
		return AddActiveInfluencer(ScaleInfluencer.TweenTo(scale, duration, easing, forceWidgetRendering, mask, clock));
	}

	/// <summary>
	/// Animates the attached widget from the specified rotation to the base rotation over the specified duration.
	/// </summary>
	/// <param name="easing">An optional easing function (such as those in Mathx) that will be applied to the tween. If null, the tween will be linear.</param>
	/// <param name="forceWidgetRendering">Whether the attached widget should be rendered even when it is inactive so long as this tween is still running.</param>
	/// <param name="clock">The Clock that provides the current time for tween calculations. If null, then App.Clock will be used.</param>
	/// <returns>A task that is completed when the animation is done.</returns>
	public Task TweenRotationFrom(Angle rotation, Time duration, EasingFunc? easing = null, bool forceWidgetRendering = false, Clock? clock = null)
	{
		return AddActiveInfluencer(RotationInfluencer.TweenFrom(rotation, duration, easing, forceWidgetRendering, clock));
	}

	/// <summary>
	/// Animates the attached widget to the specified rotation from the base rotation over the specified duration.
	/// </summary>
	/// <param name="easing">An optional easing function (such as those in Mathx) that will be applied to the tween. If null, the tween will be linear.</param>
	/// <param name="forceWidgetRendering">Whether the attached widget should be rendered even when it is inactive so long as this tween is still running.</param>
	/// <param name="clock">The Clock that provides the current time for tween calculations. If null, then App.Clock will be used.</param>
	/// <returns>A task that is completed when the animation is done.</returns>
	public Task TweenRotationTo(Angle rotation, Time duration, EasingFunc? easing = null, bool forceWidgetRendering = false, Clock? clock = null)
	{
		return AddActiveInfluencer(RotationInfluencer.TweenTo(rotation, duration, easing, forceWidgetRendering, clock));
	}

	/// <summary>
	/// Animates the attached widget from the specified color factor to the base color factor over the specified duration.
	/// </summary>
	/// <param name="easing">An optional easing function (such as those in Mathx) that will be applied to the tween. If null, the tween will be linear.</param>
	/// <param name="forceWidgetRendering">Whether the attached widget should be rendered even when it is inactive so long as this tween is still running.</param>
	/// <param name="mask">The color channels that should be influenced.</param>
	/// <param name="clock">The Clock that provides the current time for tween calculations. If null, then App.Clock will be used.</param>
	/// <returns>A task that is completed when the animation is done.</returns>
	public Task TweenColorFrom(Color color, Time duration, EasingFunc? easing = null, bool forceWidgetRendering = false, ColorChannelMask mask = ColorChannelMask.All, Clock? clock = null)
	{
		return AddActiveInfluencer(ColorInfluencer.TweenFrom(color, duration, easing, forceWidgetRendering, mask, clock));
	}

	/// <summary>
	/// Animates the attached widget to the specified color factor from the base color factor over the specified duration.
	/// </summary>
	/// <param name="easing">An optional easing function (such as those in Mathx) that will be applied to the tween. If null, the tween will be linear.</param>
	/// <param name="forceWidgetRendering">Whether the attached widget should be rendered even when it is inactive so long as this tween is still running.</param>
	/// <param name="mask">The color channels that should be influenced.</param>
	/// <param name="clock">The Clock that provides the current time for tween calculations. If null, then App.Clock will be used.</param>
	/// <returns>A task that is completed when the animation is done.</returns>
	public Task TweenColorTo(Color color, Time duration, EasingFunc? easing = null, bool forceWidgetRendering = false, ColorChannelMask mask = ColorChannelMask.All, Clock? clock = null)
	{
		return AddActiveInfluencer(ColorInfluencer.TweenTo(color, duration, easing, forceWidgetRendering, mask, clock));
	}

	/// <summary>
	/// Performs an offset animation using the specified sequence of keyframes.
	/// </summary>
	public async Task DoOffsetAnimation(IEnumerable<(Time Time, Vector2 Offset)> keyframes, EasingFunc? easing = null, bool forceWidgetRendering = false, DimensionMask mask = DimensionMask.All, Clock? clock = null)
	{
		if (keyframes == null)
		{
			throw new ArgumentNullException("keyframes");
		}
		Time prevTime = 0f;
		foreach (var keyframe in keyframes)
		{
			Time time = keyframe.Time;
			Vector2 offset = keyframe.Offset;
			Time duration = time - prevTime;
			if (duration < 0f)
			{
				throw new InvalidOperationException($"Keyframe time {time} is less than previous keyframe time {prevTime}.");
			}
			await TweenOffsetTo(offset, duration, easing, forceWidgetRendering, mask, clock);
			if (Widget != null)
			{
				Widget.RenderSettings.LocationOffset = offset;
			}
			prevTime = time;
		}
	}

	/// <summary>
	/// Performs a scale animation using the specified sequence of keyframes.
	/// </summary>
	public async Task DoScaleAnimation(IEnumerable<(Time Time, Vector2 Scale)> keyframes, EasingFunc? easing = null, bool forceWidgetRendering = false, DimensionMask mask = DimensionMask.All, Clock? clock = null)
	{
		if (keyframes == null)
		{
			throw new ArgumentNullException("keyframes");
		}
		Time prevTime = 0f;
		foreach (var keyframe in keyframes)
		{
			Time time = keyframe.Time;
			Vector2 scale = keyframe.Scale;
			Time duration = time - prevTime;
			if (duration < 0f)
			{
				throw new InvalidOperationException($"Keyframe time {time} is less than previous keyframe time {prevTime}.");
			}
			await TweenScaleTo(scale, duration, easing, forceWidgetRendering, mask, clock);
			if (Widget != null)
			{
				Widget.RenderSettings.ScaleFactor = scale;
			}
			prevTime = time;
		}
	}

	/// <summary>
	/// Performs a rotation animation using the specified sequence of keyframes.
	/// </summary>
	public async Task DoRotationAnimation(IEnumerable<(Time Time, Angle Rotation)> keyframes, EasingFunc? easing = null, bool forceWidgetRendering = false, Clock? clock = null)
	{
		if (keyframes == null)
		{
			throw new ArgumentNullException("keyframes");
		}
		Time prevTime = 0f;
		foreach (var keyframe in keyframes)
		{
			Time time = keyframe.Time;
			Angle rot = keyframe.Rotation;
			Time duration = time - prevTime;
			if (duration < 0f)
			{
				throw new InvalidOperationException($"Keyframe time {time} is less than previous keyframe time {prevTime}.");
			}
			await TweenRotationTo(rot, duration, easing, forceWidgetRendering, clock);
			if (Widget != null)
			{
				Widget.RenderSettings.Rotation = rot;
			}
			prevTime = time;
		}
	}

	/// <summary>
	/// Performs a color animation using the specified sequence of keyframes.
	/// </summary>
	public async Task DoColorAnimation(IEnumerable<(Time Time, Color Color)> keyframes, EasingFunc? easing = null, bool forceWidgetRendering = false, ColorChannelMask mask = ColorChannelMask.All, Clock? clock = null)
	{
		if (keyframes == null)
		{
			throw new ArgumentNullException("keyframes");
		}
		Time prevTime = 0f;
		foreach (var keyframe in keyframes)
		{
			Time time = keyframe.Time;
			Color color = keyframe.Color;
			Time duration = time - prevTime;
			if (duration < 0f)
			{
				throw new InvalidOperationException($"Keyframe time {time} is less than previous keyframe time {prevTime}.");
			}
			await TweenColorTo(color, duration, easing, forceWidgetRendering, mask, clock);
			if (Widget != null)
			{
				Widget.RenderSettings.ColorScale = color;
			}
			prevTime = time;
		}
	}

	/// <summary>
	/// Returns whether the Widget should still render even when it is deactivated.
	/// Once deactivated, this method will be called every frame until all such methods of all components return false.
	/// </summary>
	protected internal override bool ShouldForceWidgetRenderingWhenInactive()
	{
		if (!SelfActive)
		{
			return false;
		}
		return _activeInfluencers.Any((InfluencerInfo ii) => ii.Influencer.ForceWidgetRendering);
	}

	/// <summary>
	/// Called when this WidgetComponent has been attached to a Widget.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentAttached(Widget widget)
	{
		Widget.RenderingActivated += OnWidgetRenderingActivated;
		Widget.RenderingDeactivated += OnWidgetRenderingDeactivated;
		if (Widget.IsRenderingActive && SelfActive && _activeInfluencers.Count > 0)
		{
			ActivateAnimation();
		}
	}

	/// <summary>
	/// Called when this WidgetComponent has been detached from a Widget.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDetached(Widget widget)
	{
		widget.RenderingActivated -= OnWidgetRenderingActivated;
		widget.RenderingDeactivated -= OnWidgetRenderingDeactivated;
		if (widget.IsRenderingActive && SelfActive && _activeInfluencers.Count > 0)
		{
			DeactivateAnimation();
		}
	}

	/// <summary>
	/// Called when the widget's rendering has been activated.
	/// </summary>
	private void OnWidgetRenderingActivated(object? sender, EventArgs e)
	{
		if (SelfActive && _activeInfluencers.Count > 0)
		{
			ActivateAnimation();
		}
	}

	/// <summary>
	/// Called when the widget's rendering has been deactivated.
	/// </summary>
	private void OnWidgetRenderingDeactivated(object? sender, EventArgs e)
	{
		if (SelfActive && _activeInfluencers.Count > 0)
		{
			DeactivateAnimation();
		}
	}

	/// <summary>
	/// Called when this component's SelfActive property becomes true.
	/// </summary>
	private void OnSelfActivated(object? sender, EventArgs e)
	{
		Widget widget = Widget;
		if (widget != null && widget.IsRenderingActive && _activeInfluencers.Count > 0)
		{
			ActivateAnimation();
		}
	}

	/// <summary>
	/// Called when this component's SelfActive property becomes false.
	/// </summary>
	private void OnSelfDeactivated(object? sender, EventArgs e)
	{
		Widget widget = Widget;
		if (widget != null && widget.IsRenderingActive && _activeInfluencers.Count > 0)
		{
			DeactivateAnimation();
		}
	}

	/// <summary>
	/// Turns on the animation to run every frame.
	/// </summary>
	private void ActivateAnimation()
	{
		Widget.BeforeFrameDraw += OnBeforeFrameDraw;
		SetNeedsAnimate();
	}

	/// <summary>
	/// Turns off the animation so that it no longer runs every frame.
	/// </summary>
	private void DeactivateAnimation()
	{
		Widget.BeforeFrameDraw -= OnBeforeFrameDraw;
	}

	/// <summary>
	/// Called before the GUI is rendered to the screen.
	/// </summary>
	private void OnBeforeFrameDraw(object? sender, EventArgs e)
	{
		SetNeedsAnimate();
	}

	/// <summary>
	/// Sets the flag indicating that the widget needs to be animated, and registers the Animate() method to get called.
	/// </summary>
	private void SetNeedsAnimate()
	{
		if (!_needsAnimate)
		{
			_needsAnimate = true;
			AddOneTimePreGuiDrawCallback(Animate, onlyWhenActive: false, 500);
		}
	}

	/// <summary>
	/// Called every frame while there are active influencers to animate the Widget.
	/// </summary>
	private void Animate()
	{
		_needsAnimate = false;
		using TempList<InfluencerInfo> toRemove = TempList<InfluencerInfo>.Alloc();
		for (int i = 0; i < _activeInfluencers.Count; i++)
		{
			InfluencerInfo ii = _activeInfluencers[i];
			IAnimInfluencer influencer = ii.Influencer;
			if (!influencer.AddPropertyValues(_propertyValues))
			{
				toRemove.Add(ii);
			}
		}
		for (int j = 0; j < toRemove.Count; j++)
		{
			InfluencerInfo ii2 = toRemove[j];
			AddOneTimePreGuiDrawCallback(() =>
			{
				ii2.CompletionSource.SetResult();
			}, onlyWhenActive: false, 700);
			_activeInfluencers.Remove(ii2);
		}
		_propertyValues.ApplyAndReset();
		if (_activeInfluencers.Count == 0)
		{
			Widget widget = Widget;
			if (widget != null && widget.IsRenderingActive && SelfActive)
			{
				Widget.BeforeFrameDraw -= OnBeforeFrameDraw;
			}
		}
	}
}
