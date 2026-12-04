using System;
using Cosmoteer.Simulation.Cameras;
using Halfling;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Causes a screen shake effect at the location of the attached node.
/// </summary>
internal class ScreenShakeEffect : MediaEffect, IScreenShaker
{
	private float _shakeAmount;

	private Time? _shakingSince;

	/// <summary>
	/// Gets the ScreenShakeEffectRules for this ScreenShakeEffect.
	/// </summary>
	public ScreenShakeEffectRules Rules { get; }

	/// <summary>
	/// Gets the amount of screen shake that should currently be applied.
	/// </summary>
	float IScreenShaker.ScreenShakeAmount => _shakeAmount;

	/// <summary>
	/// Creates a new ScreenShakeEffect component for the specified ScreenShakeEffectRules.
	/// </summary>
	public ScreenShakeEffect(ScreenShakeEffectRules rules, MediaEffectParams parameters)
		: base(parameters)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
		UpdateBucket = 13;
		UpdatingEnabled = false;
	}

	/// <summary>
	/// Plays one iteration of this game effect.
	/// </summary>
	/// <param name="suppressDelay">If true, any delay specified in the rules will be suppressed.</param>
	/// <returns>True if the effect is now playing; false if it is already finished.</returns>
	public override bool PlayOneShot(bool suppressDelay = false)
	{
		if (Rules.Filter != null && !Rules.Filter.ValidateMediaEffect(Parameters))
		{
			return false;
		}
		_shakingSince = RootNode.Clock.Time + (suppressDelay ? ((Time)0f) : Rules.Delay.GetValue(Parameters));
		Sim.Camera.ScreenShakeController.AddScreenShaker(this);
		UpdatingEnabled = true;
		return true;
	}

	/// <summary>
	/// Continuously plays this effect until EndContinuous() is called.
	/// </summary>
	public override void PlayContinuous(bool immediate)
	{
		_shakingSince = Time.MaxValue;
		Sim.Camera.ScreenShakeController.AddScreenShaker(this);
		UpdatingEnabled = true;
	}

	public override void PlayContinuous(Time playingSince)
	{
		PlayContinuous(immediate: false);
	}

	/// <summary>
	/// Stops this effect at the end of the current iteration.
	/// </summary>
	public override void EndContinuous(bool immediate)
	{
		_shakingSince = (immediate ? Time.MinValue : RootNode.Clock.Time);
	}

	/// <summary>
	/// Updates this component's logic. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's Updateables collection.
	/// </summary>
	protected override void Update(SceneRoot root)
	{
		if (_shakingSince.HasValue)
		{
			Time shakeEndTime = _shakingSince.Value + Rules.Duration.GetValue(Parameters);
			if (root.Clock.Time >= shakeEndTime)
			{
				_shakeAmount = 0f;
				_shakingSince = null;
				Sim.Camera.ScreenShakeController.RemoveScreenShaker(this);
				UpdatingEnabled = false;
				OnFinished();
			}
			else if (Rules.Filter != null && !Rules.Filter.ValidateMediaEffect(Parameters))
			{
				_shakeAmount = 0f;
			}
			else if (root.Clock.Time >= _shakingSince.Value || _shakingSince == Time.MaxValue)
			{
				float distFactor = GetViewScaledDistanceFactor(Rules.DistanceLookupTable);
				float timeFactor = ((_shakingSince == Time.MaxValue) ? 1f : Mathx.Pow(Mathx.InverseLerp(shakeEndTime, _shakingSince.Value, root.Clock.Time), Rules.DurationFalloff.GetValue(Parameters)));
				_shakeAmount = distFactor * timeFactor * Parameters.Intensity * Rules.ShakeAmount.GetValue(Parameters);
			}
			else
			{
				_shakeAmount = 0f;
			}
		}
	}
}
