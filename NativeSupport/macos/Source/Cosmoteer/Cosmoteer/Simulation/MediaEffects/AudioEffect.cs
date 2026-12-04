using System;
using Halfling;
using Halfling.Audio;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Plays an audio effect at the location of the attached node.
/// </summary>
internal class AudioEffect : MediaEffect
{
	private SoundInstance? _instance;

	private float _volumeFactor;

	private float _randomSpeedFactor;

	private bool _isEndingContinuous;

	/// <summary>
	/// Gets the AudioEffectRules for this AudioEffect.
	/// </summary>
	public AudioEffectRules Rules { get; }

	/// <summary>
	/// Creates a new AudioEffect component for the specified AudioEffectRules.
	/// </summary>
	public AudioEffect(AudioEffectRules rules, MediaEffectParams parameters)
		: base(parameters)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
		UpdateBucket = 10;
		UpdatingEnabled = false;
	}

	/// <summary>
	/// Plays one iteration of this game effect.
	/// </summary>
	/// <param name="suppressDelay">If true, any delay specified in the rules will be suppressed.</param>
	/// <returns>True if the effect is now playing; false if it is already finished.</returns>
	public override bool PlayOneShot(bool suppressDelay = false)
	{
		if (Game == null)
		{
			return false;
		}
		if (Rules.Filter != null && !Rules.Filter.ValidateMediaEffect(Parameters))
		{
			return false;
		}
		if (ConfigureOneShotDelay(Rules.Delay.GetValue(Parameters), suppressDelay))
		{
			return true;
		}
		float intensity = Parameters.Intensity;
		float volume = CalculateVolume(intensity, checkSight: true);
		if (!(volume > 0f))
		{
			DynamicVolumeRules dynamicVolume = Rules.DynamicVolume;
			if (dynamicVolume == null || !dynamicVolume.PlayAtZeroVolume)
			{
				return false;
			}
		}
		if (Rules.RampUpTime <= 0f)
		{
			_volumeFactor = 1f;
		}
		_randomSpeedFactor = 1f + App.Rand.Single(0f - Rules.SpeedVariation, Rules.SpeedVariation);
		float speed = CalculateSpeed(intensity);
		Time start = (Rules.Start.IsRanged ? App.Rand.Time(Rules.Start) : Rules.Start.Min);
		_instance = Sim.ConcurrentSounds.Play(Rules, volume * _volumeFactor, speed, start, loop: false, Rules.DynamicFilter?.Filter, CalculateFilterFactor(), Parameters.SourceShip);
		if (_instance != null)
		{
			_instance.Stopped += delegate
			{
				_instance = null;
				UpdatingEnabled = false;
				OnFinished();
			};
			UpdatingEnabled = true;
			return true;
		}
		return false;
	}

	/// <summary>
	/// Continuously plays this effect until EndContinuous() is called.
	/// </summary>
	public override void PlayContinuous(bool immediate)
	{
		if (Rules.RampUpTime <= 0f)
		{
			_volumeFactor = 1f;
		}
		_isEndingContinuous = false;
		_randomSpeedFactor = 1f + App.Rand.Single(0f - Rules.SpeedVariation, Rules.SpeedVariation);
		float intensity = Parameters.Intensity * _volumeFactor;
		float speed = CalculateSpeed(intensity);
		float volume = CalculateVolume(intensity, checkSight: true);
		Time start = (Rules.Start.IsRanged ? App.Rand.Time(Rules.Start) : Rules.Start.Min);
		float filterFactor = CalculateFilterFactor();
		_instance = Sim.ConcurrentSounds.Play(Rules, volume, speed, start, loop: true, Rules.DynamicFilter?.Filter, filterFactor, Parameters.SourceShip);
		if (_instance != null)
		{
			_instance.Stopped += delegate
			{
				_instance = null;
				UpdatingEnabled = false;
				OnFinished();
			};
			UpdatingEnabled = true;
		}
		else
		{
			OnFinished();
		}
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
		if (_instance == null)
		{
			return;
		}
		if (immediate || !Rules.StopFinishesLoop || Rules.MaxConcurrent > 0)
		{
			if (immediate || Rules.RampDownTime <= 0f)
			{
				_instance.Stop();
			}
			else
			{
				_isEndingContinuous = true;
			}
		}
		else
		{
			_instance.Loop = false;
		}
	}

	/// <summary>
	/// Immediately stops this AudioEffect.
	/// </summary>
	public void Stop()
	{
		_instance?.Stop();
	}

	/// <summary>
	/// Returns the debug text for this MediaEffect.
	/// </summary>
	public override string? ToString()
	{
		return Rules.Sounds[0].CreateParams.FilePath?.Filename;
	}

	/// <summary>
	/// Called when this SceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		Stop();
	}

	/// <summary>
	/// Updates this component's logic. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's Updateables collection.
	/// </summary>
	protected override void Update(SceneRoot root)
	{
		if (_instance == null)
		{
			return;
		}
		if (_instance.IsStopped)
		{
			throw new Exception($"Internal error: Sound instance is stopped. ({_instance.GetType()} {_instance.Sound.CreateParams.FilePath?.Filename})");
		}
		float targetIntensityFactor = ((!_isEndingContinuous) ? 1 : 0);
		if (targetIntensityFactor > _volumeFactor)
		{
			if (Rules.RampUpTime > 0f)
			{
				_volumeFactor = Mathx.MoveToward(_volumeFactor, targetIntensityFactor, root.Clock.DeltaTime / Rules.RampUpTime);
			}
			else
			{
				_volumeFactor = targetIntensityFactor;
			}
		}
		else if (targetIntensityFactor < _volumeFactor)
		{
			if (Rules.RampDownTime > 0f)
			{
				_volumeFactor = Mathx.MoveToward(_volumeFactor, targetIntensityFactor, root.Clock.DeltaTime / Rules.RampDownTime);
			}
			else
			{
				_volumeFactor = targetIntensityFactor;
			}
		}
		float intensity = Parameters.Intensity;
		_instance.Speed = CalculateSpeed(Rules.RampAffectsSpeedIntensity ? (intensity * _volumeFactor) : intensity);
		_instance.Volume = CalculateVolume(intensity, _instance.Loop) * _volumeFactor * Mathx.InverseLerp(0f, 0.05f, _instance.Speed);
		if (Rules.DynamicFilter?.Filter != null)
		{
			float ff = CalculateFilterFactor();
			if (_instance is SharedSoundEffect.IHasFilterFactor hff)
			{
				hff.FilterFactor = ff;
			}
			else
			{
				_instance.Filter = Rules.DynamicFilter.Filter.ToFilterParams(ff);
			}
		}
		if (_isEndingContinuous && _volumeFactor <= 0f)
		{
			Sim.EnqueueNonDeterministic(() =>
			{
				_instance.Stop();
			});
		}
	}

	/// <summary>
	/// Returns the current volume for the sound.
	/// </summary>
	private float CalculateVolume(float intensity, bool checkSight)
	{
		if (Rules.Filter != null && !Rules.Filter.ValidateMediaEffect(Parameters))
		{
			return 0f;
		}
		float exteriorVolume = Mathx.Lerp(1f, Rules.DynamicVolume?.ExteriorVolume.GetValue(Parameters) ?? 1f, Parameters.RoofOpacity);
		if (exteriorVolume <= 0f)
		{
			return 0f;
		}
		float distFactor = GetViewScaledDistanceFactor(Rules.DynamicVolume?.DistanceLookupTable, Rules.DynamicVolume?.UseCustomShapeForDistance ?? false, checkSight && Rules.OnlyWhenInSight);
		float zoomFactor = GetZoomFactor(Rules.DynamicVolume?.ZoomLookupTable);
		float intensityPercent = Mathx.InverseLerp(Rules.IntensityBounds, Mathx.Abs(intensity));
		float volFromIntensity = Mathx.Lerp(Rules.VolumeOverIntensity, intensityPercent);
		return Mathx.Clamp01(exteriorVolume * distFactor * zoomFactor) * volFromIntensity * Rules.Volume.GetValue(Parameters);
	}

	/// <summary>
	/// Returns the current speed of the sound.
	/// </summary>
	private float CalculateSpeed(float intensity)
	{
		float intensityPercent = Mathx.InverseLerp(Rules.IntensityBounds, Mathx.Abs(intensity));
		float speedFromIntensity = Mathx.Lerp(Rules.SpeedOverIntensity, intensityPercent);
		return Rules.Speed * speedFromIntensity * _randomSpeedFactor;
	}

	/// <summary>
	/// Returns the current filter factor for the sound.
	/// </summary>
	private float CalculateFilterFactor()
	{
		if (Rules.DynamicFilter?.Filter == null)
		{
			return 0f;
		}
		float distFactor = GetViewScaledDistanceFactor(Rules.DynamicFilter.DistanceLookupTable, Rules.DynamicFilter.UseCustomShapeForDistance);
		float zoomFactor = GetZoomFactor(Rules.DynamicFilter.ZoomLookupTable);
		return 1f - Mathx.Clamp01(distFactor * zoomFactor);
	}
}
