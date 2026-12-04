using System;
using System.Collections.Generic;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Audio;
using Halfling.Timing;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Plays and manages all of the concurrent (and possibly shared) sound effects in a particular game.
/// </summary>
internal class ConcurrentSoundEffectManager
{
	private readonly AudioGroup _audioGroup;

	private readonly Dictionary<(AudioEffectRules, Ship?), int> _oneShotEffects = new Dictionary<(AudioEffectRules, Ship), int>();

	private readonly Dictionary<(AudioEffectRules, Ship?), List<SharedSoundEffect>> _loopingEffects = new Dictionary<(AudioEffectRules, Ship), List<SharedSoundEffect>>();

	/// <summary>
	/// Creates a new ConcurrentSoundEffectManager that plays sounds in the specified audio group.
	/// </summary>
	public ConcurrentSoundEffectManager(AudioGroup audioGroup)
	{
		if (audioGroup == null)
		{
			throw new ArgumentNullException("audioGroup");
		}
		_audioGroup = audioGroup;
	}

	/// <summary>
	/// Plays the specified sound effect, possibly sharing the underlying sound instance with other playing effects.
	/// </summary>
	/// <returns>A SoundInstance representing the played effect. This object will *not* be shared with any other effects, but may act as a proxy to the actual instance.</returns>
	public SoundInstance? Play(AudioEffectRules effect, float volume, float speed, Time start, bool loop, DynamicFilterParams? filter, float filterFactor, Ship? concurrencyParent)
	{
		if (effect.MaxConcurrent == 0)
		{
			Sound sound = App.Rand.SelectElement(effect.Sounds);
			return App.Audio.Play(sound, _audioGroup, volume, speed, start, loop, filter?.ToFilterParams(filterFactor));
		}
		if (loop && effect.AllowStacking)
		{
			(AudioEffectRules, Ship?) key = _GetConcurrencyKey();
			List<SharedSoundEffect> sseList;
			lock (_loopingEffects)
			{
				if (!_loopingEffects.TryGetValue(key, out sseList))
				{
					_loopingEffects.Add(key, sseList = new List<SharedSoundEffect>());
				}
			}
			lock (sseList)
			{
				if (sseList.Count < effect.MaxConcurrent)
				{
					SharedSoundEffect sse = new SharedSoundEffect(App.Rand.SelectElement(effect.Sounds), _audioGroup, volume, speed, start, loop: true, effect.MaxConcurrentVolume, filter, filterFactor, out SoundInstance virtualInstance);
					sse.Stopped += delegate
					{
						RemoveLoopingSharedSoundEffect(key, sse);
					};
					sseList.Add(sse);
					return virtualInstance;
				}
				float minTotalVolume = float.MaxValue;
				SharedSoundEffect minSharedEffect = null;
				for (int i = 0; i < sseList.Count; i++)
				{
					SharedSoundEffect sse2 = sseList[i];
					float vol = sse2.TotalVolume;
					if (vol < minTotalVolume)
					{
						minTotalVolume = vol;
						minSharedEffect = sse2;
					}
				}
				return minSharedEffect.AddVirtualInstance(volume, speed, filterFactor);
			}
		}
		(AudioEffectRules, Ship?) key2 = _GetConcurrencyKey();
		int curInstances;
		lock (_oneShotEffects)
		{
			_oneShotEffects.TryGetValue(key2, out curInstances);
		}
		if (curInstances < effect.MaxConcurrent)
		{
			lock (_oneShotEffects)
			{
				_oneShotEffects[key2] = curInstances + 1;
			}
			Sound sound2 = App.Rand.SelectElement(effect.Sounds);
			SoundInstance instance = App.Audio.Play(sound2, _audioGroup, volume, speed, start, loop, filter?.ToFilterParams(filterFactor));
			bool decremented = false;
			if (effect.ConcurrencyDuration.HasValue)
			{
				instance.AddPositionCallback(effect.ConcurrencyDuration.Value, delegate
				{
					if (!decremented)
					{
						lock (_oneShotEffects)
						{
							_oneShotEffects[key2]--;
						}
						decremented = true;
					}
				});
			}
			instance.Stopped += delegate
			{
				if (!decremented)
				{
					lock (_oneShotEffects)
					{
						_oneShotEffects[key2]--;
					}
					decremented = true;
				}
			};
			return instance;
		}
		return null;
		(AudioEffectRules, Ship?) _GetConcurrencyKey()
		{
			return effect.ConcurrencyMode switch
			{
				ConcurrencyMode.Global => (effect, null), 
				ConcurrencyMode.PerShip => (effect, concurrencyParent), 
				_ => throw new ArgumentOutOfRangeException(), 
			};
		}
	}

	/// <summary>
	/// Removes the specified looping shared sound effect from this manager.
	/// </summary>
	private void RemoveLoopingSharedSoundEffect((AudioEffectRules, Ship?) key, SharedSoundEffect sse)
	{
		lock (_loopingEffects)
		{
			List<SharedSoundEffect> sseList = _loopingEffects[key];
			lock (sseList)
			{
				sseList.Remove(sse);
				if (sseList.Count == 0)
				{
					_loopingEffects.Remove(key);
				}
			}
		}
	}
}
