using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Gui.Animation;
using Halfling.Timing;

namespace Halfling.Gui.Triggers.TweenTriggers;

/// <summary>
/// The base class for widget triggers that cause a tween while some condition is met.
/// </summary>
public abstract class BaseWidgetTweenTrigger : BaseWidgetTrigger
{
	/// <summary>
	/// A callback method that will be called when animation influencers should be added to the attached widget.
	/// </summary>
	/// <param name="widget">The widget to which the influencers should be added.</param>
	/// <param name="weightFunc">The weight function that the influencers should use.</param>
	public delegate void AddInfluencersCallback(Widget widget, InfluencerWeightFunc weightFunc);

	/// <summary>
	/// A helper class that tracks start time, stop time, and calculates tween weight values.
	/// </summary>
	private class WeightFuncCalculator
	{
		private readonly BaseWidgetTweenTrigger _trigger;

		private Time _startTime;

		private Time? _stopTime;

		private bool _needReAddInfluencers;

		/// <summary>
		/// Returns whether the tweens whose weights are controlled by this object are done and this object can be discarded.
		/// </summary>
		public bool IsDone => !WeightFunc().HasValue;

		/// <summary>
		/// Creates a new WeightFuncCalculator that calculates tween weights assuming that the tween starts at the time of creation.
		/// </summary>
		public WeightFuncCalculator(BaseWidgetTweenTrigger trigger)
		{
			_trigger = trigger;
			_startTime = (trigger.StartAtFull ? Time.MinValue : (trigger.Clock.Time + trigger.InDelay));
		}

		/// <summary>
		/// Should be called when the tween should be stopped.
		/// </summary>
		public void Stop()
		{
			if (_stopTime.HasValue)
			{
				throw new InvalidOperationException("The tween was already stopped.");
			}
			if (_needReAddInfluencers)
			{
				_trigger._addInfluencers(_trigger.Widget, WeightFunc);
			}
			if (_trigger.FullIn)
			{
				_stopTime = _trigger.OutDelay + Mathx.Max(_trigger.Clock.Time, _startTime + _trigger.InTime);
				return;
			}
			Time curTime = _trigger.Clock.Time;
			if (curTime < _startTime + _trigger.InTime)
			{
				float t = Mathx.InverseLerp(_startTime + _trigger.InTime, _startTime, curTime);
				_stopTime = curTime - t * (float)_trigger.OutTime;
			}
			else
			{
				_stopTime = _trigger.Clock.Time + _trigger.OutDelay;
			}
		}

		/// <summary>
		/// Should be called when the tween was stopped and started again, and the IsDone property is not yet true.
		/// </summary>
		public void Restart()
		{
			if (!_stopTime.HasValue)
			{
				throw new InvalidOperationException("The tween was either not stopped or already restarted.");
			}
			if (_needReAddInfluencers)
			{
				_trigger._addInfluencers(_trigger.Widget, WeightFunc);
			}
			Time curTime = _trigger.Clock.Time;
			Time stopTime = _stopTime.Value;
			_stopTime = null;
			if (curTime >= stopTime)
			{
				if (curTime < stopTime + _trigger.OutTime)
				{
					float t = Mathx.InverseLerp(stopTime + _trigger.OutTime, stopTime, curTime);
					_startTime = curTime - t * (float)_trigger.InTime;
				}
				else
				{
					_startTime = curTime + _trigger.InDelay;
				}
			}
		}

		/// <summary>
		/// Returns the current weight for the tweens, or null if the tweens are done and can be removed.
		/// </summary>
		public float? WeightFunc()
		{
			Time curTime = _trigger.Clock.Time;
			if (!_stopTime.HasValue || curTime < _stopTime.Value)
			{
				if (curTime < _startTime + _trigger.InTime)
				{
					float t = Mathx.InverseLerp(_startTime, _startTime + _trigger.InTime, curTime);
					if (_trigger.InEasingFunc != null)
					{
						return _trigger.InEasingFunc(0f, _trigger.MaxWeight, t);
					}
					return t * _trigger.MaxWeight;
				}
				if (_trigger.DontAnimateAtFull)
				{
					_needReAddInfluencers = true;
					return null;
				}
				return _trigger.MaxWeight;
			}
			Time stopTime = _stopTime.Value;
			if (curTime < stopTime + _trigger.OutTime)
			{
				if (_trigger.OutEasingFunc != null)
				{
					float t2 = Mathx.InverseLerp(stopTime, stopTime + _trigger.OutTime, curTime);
					return _trigger.OutEasingFunc(_trigger.MaxWeight, 0f, t2);
				}
				float t3 = Mathx.InverseLerp(stopTime + _trigger.OutTime, stopTime, curTime);
				return t3 * _trigger.MaxWeight;
			}
			return null;
		}
	}

	private readonly AddInfluencersCallback _addInfluencers;

	private WeightFuncCalculator? _curWeightFunc;

	private bool _isStarted;

	private Clock p_clock;

	/// <summary>
	/// Gets or sets the amount of time it takes after the trigger starts to reach the maximum tween weight.
	/// The default value is 0.2.
	/// </summary>
	public Time InTime { get; set; } = 0.2f;

	/// <summary>
	/// Gets or sets the amount of time it takes after the trigger stops to reach zero tween weight.
	/// The default value is 0.2.
	/// </summary>
	public Time OutTime { get; set; } = 0.2f;

	/// <summary>
	/// Gets or sets the amount of time after the trigger activates and before the actual tween happens.
	/// </summary>
	public Time InDelay { get; set; }

	/// <summary>
	/// Gets or sets the amount of time after the trigger deactivates and before the actual tween happens.
	/// </summary>
	public Time OutDelay { get; set; }

	/// <summary>
	/// Gets or sets whether the tween should start at full weight.
	/// </summary>
	public bool StartAtFull { get; set; }

	/// <summary>
	/// Gets or sets whether the tween will reach full weight before fading out, even if the trigger is stopped before reaching reaching maximum weight.
	/// </summary>
	public bool FullIn { get; set; }

	/// <summary>
	/// Gets or sets the easing function (such as those in Mathx) to apply to the tween weight when tweening in, or null to use no easing.
	/// </summary>
	public EasingFunc? InEasingFunc { get; set; }

	/// <summary>
	/// Gets or sets the easing function (such as those in Mathx) to apply to the tween weight when tweening out, or null to use no easing.
	/// </summary>
	public EasingFunc? OutEasingFunc { get; set; }

	/// <summary>
	/// Gets or sets the maximum weight of the tween.
	/// The default value is 1.0.
	/// </summary>
	public float MaxWeight { get; set; } = 1f;

	/// <summary>
	/// Gets or sets whether, when the tween is at full strength, the weight function will return null thus causing influencers
	/// using that weight to be removed. Once the tween starts easing back out, the influencers will be re-added.
	/// This will eliminate any per-frame runtime cost when the tween is at full strength.
	/// </summary>
	public bool DontAnimateAtFull { get; set; }

	/// <summary>
	/// Gets or sets the Clock to use when calculating tween weights.
	/// The default value is App.Clock.
	/// </summary>
	public Clock Clock
	{
		get
		{
			return p_clock;
		}
		[MemberNotNull("p_clock")]
		set
		{
			p_clock = value ?? throw new ArgumentNullException("value");
		}
	}

	/// <summary>
	/// Initializes a new BaseWidgetTweenTrigger.
	/// </summary>
	/// <param name="addInfluencers">The method that will be called when necessary to add the influencers to the widget.</param>
	protected BaseWidgetTweenTrigger(AddInfluencersCallback addInfluencers)
	{
		if (addInfluencers == null)
		{
			throw new ArgumentNullException("addInfluencers");
		}
		Clock = App.Clock;
		_addInfluencers = addInfluencers;
	}

	/// <summary>
	/// Initializes a new BaseWidgetTweenTrigger by copying all of the base settings from the specified other BaseWidgetTweenTrigger.
	/// This constructor should be used when cloning a BaseWidgetTweenTrigger.
	/// </summary>
	protected BaseWidgetTweenTrigger(BaseWidgetTweenTrigger copyFrom)
	{
		if (copyFrom == null)
		{
			throw new ArgumentNullException("copyFrom");
		}
		_addInfluencers = copyFrom._addInfluencers;
		InTime = copyFrom.InTime;
		OutTime = copyFrom.OutTime;
		InDelay = copyFrom.InDelay;
		OutDelay = copyFrom.OutDelay;
		StartAtFull = copyFrom.StartAtFull;
		FullIn = copyFrom.FullIn;
		InEasingFunc = copyFrom.InEasingFunc;
		OutEasingFunc = copyFrom.OutEasingFunc;
		MaxWeight = copyFrom.MaxWeight;
		DontAnimateAtFull = copyFrom.DontAnimateAtFull;
		Clock = copyFrom.Clock;
	}

	/// <summary>
	/// Should be called by the sub-class when the tween should be started.
	/// </summary>
	protected void StartTween()
	{
		if (!_isStarted)
		{
			WeightFuncCalculator curWeightFunc = _curWeightFunc;
			if (curWeightFunc != null && !curWeightFunc.IsDone)
			{
				_curWeightFunc.Restart();
			}
			else
			{
				_curWeightFunc = new WeightFuncCalculator(this);
				StartAtFull = false;
				_addInfluencers(Widget, _curWeightFunc.WeightFunc);
			}
			_isStarted = true;
		}
	}

	/// <summary>
	/// Should be called by the sub-class when the tween should be stopped.
	/// </summary>
	protected void StopTween()
	{
		if (_isStarted)
		{
			_curWeightFunc.Stop();
			_isStarted = false;
		}
	}
}
