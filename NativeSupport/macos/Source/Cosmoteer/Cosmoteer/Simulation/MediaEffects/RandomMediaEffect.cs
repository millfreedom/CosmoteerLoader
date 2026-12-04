using System;
using System.Collections.Generic;
using Halfling;
using Halfling.Random;
using Halfling.Timing;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Plays a set of media effects depending on a randomly-weighted chance.
/// </summary>
internal class RandomMediaEffect : MediaEffect, IDisposable
{
	private readonly FloatRouletteWheel<MediaEffect[]> _effectSets = new FloatRouletteWheel<MediaEffect[]>();

	private readonly List<MediaEffect> _playingEffects = new List<MediaEffect>();

	/// <summary>
	/// Gets the rules for this RandomMediaEffect.
	/// </summary>
	public RandomMediaEffectRules Rules { get; }

	/// <summary>
	/// Creates a new RandomMediaEffect for the specified RandomMediaEffectRules.
	/// </summary>
	public RandomMediaEffect(RandomMediaEffectRules rules, MultiMediaEffectNode node, MediaEffectParams parameters)
		: base(parameters)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
		EventHandler<EventArgs> finishedEventHandler = OnEffectFinished;
		RandomMediaEffectRules.EffectSet[] randomOptions = rules.RandomOptions;
		foreach (RandomMediaEffectRules.EffectSet setRules in randomOptions)
		{
			MediaEffect[] set = new MediaEffect[setRules.MediaEffects.Effects.Length];
			for (int j = 0; j < set.Length; j++)
			{
				MediaEffect effect = setRules.MediaEffects.Effects[j].CreateEffect(node, parameters);
				effect.Finished += finishedEventHandler;
				set[j] = effect;
			}
			_effectSets.Add(set, setRules.RandomWeight);
		}
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by the contained sub-effects.
	/// </summary>
	public void Dispose()
	{
		foreach (WeightedObject<MediaEffect[], float> effectSet in _effectSets)
		{
			MediaEffect[] array = effectSet.Object;
			foreach (MediaEffect effect in array)
			{
				(effect as IDisposable)?.Dispose();
			}
		}
	}

	/// <summary>
	/// Plays one iteration of this game effect.
	/// </summary>
	/// <param name="suppressDelay">If true, any delay specified in the rules will be suppressed.</param>
	/// <returns>True if the effect is now playing; false if it is already finished.</returns>
	public override bool PlayOneShot(bool suppressDelay = false)
	{
		if (ConfigureOneShotDelay(Rules.Delay.GetValue(Parameters), suppressDelay))
		{
			return true;
		}
		MediaEffect[] set = PickEffectSet();
		foreach (MediaEffect effect in set)
		{
			if (effect.PlayOneShot(suppressDelay))
			{
				_playingEffects.Add(effect);
			}
		}
		return _playingEffects.Count > 0;
	}

	/// <summary>
	/// Continuously plays this effect until EndContinuous() is called.
	/// </summary>
	public override void PlayContinuous(bool immediate)
	{
		MediaEffect[] set = PickEffectSet();
		_playingEffects.AddRange(set);
		foreach (MediaEffect effect in set)
		{
			effect.PlayContinuous(immediate);
		}
	}

	public override void PlayContinuous(Time playingSince)
	{
		MediaEffect[] set = PickEffectSet();
		_playingEffects.AddRange(set);
		foreach (MediaEffect effect in set)
		{
			effect.PlayContinuous(playingSince);
		}
	}

	/// <summary>
	/// Stops this effect at the end of the current iteration.
	/// </summary>
	public override void EndContinuous(bool immediate)
	{
		int i;
		for (i = 0; i < _playingEffects.Count; i++)
		{
			int startCount = _playingEffects.Count;
			_playingEffects[i].EndContinuous(immediate);
			int endCount = _playingEffects.Count;
			i -= startCount - endCount;
		}
	}

	/// <summary>
	/// Picks a random set of effects.
	/// </summary>
	private MediaEffect[] PickEffectSet()
	{
		if (Rules.Deterministic)
		{
			Sim.Rand.GetState(out var oldA, out var oldB);
			MediaEffect[] ret = _effectSets.PickRandom(Sim.Rand).Object;
			Sim.Rand.SetState(oldA, oldB);
			return ret;
		}
		return _effectSets.PickRandom(App.Rand).Object;
	}

	/// <summary>
	/// Called when a contained effect has finished playing.
	/// </summary>
	private void OnEffectFinished(object? sender, EventArgs e)
	{
		MediaEffect effect = (MediaEffect)sender;
		_playingEffects.Remove(effect);
		if (_playingEffects.Count == 0)
		{
			OnFinished();
		}
	}
}
