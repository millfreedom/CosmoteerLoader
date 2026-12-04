using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Halfling.Random;
using Halfling.Timing;

namespace Halfling.Audio;

/// <summary>
/// The base class for creating and playing sound and music.
/// </summary>
public abstract class AudioManager : IDisposable
{
	private readonly Rand _rand = new FastRand();

	/// <summary>
	/// Gets the AudioGroup in which all sounds will be placed by default.
	/// </summary>
	public abstract AudioGroup DefaultAudioGroup { get; }

	/// <summary>
	/// Gets or sets the object used to create and load sound data.
	/// </summary>
	public abstract SoundFactory Sounds { get; }

	/// <summary>
	/// Releases any unmanaged resources allocated by this AudioManager excluding any explicitly-created sounds.
	/// This will also Dispose() any resources created by this AudioManager as requested by the application.
	/// </summary>
	public void Dispose()
	{
		Dispose(disposing: true);
		GC.SuppressFinalize(this);
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by this AudioManager excluding any explicitly-created sounds.
	/// This will also Dispose() any resources created by this AudioManager as requested by the application.
	/// </summary>
	protected virtual void Dispose(bool disposing)
	{
	}

	/// <summary>
	/// Causes any sound-related events to fire.
	/// Any sounds that have played to completion will be stopped.
	/// </summary>
	public abstract void HandleEvents();

	/// <summary>
	/// Creates a new AudioGroup.
	/// </summary>
	/// <param name="parentGroup">The AudioGroup from which the returned group will inherit adjustments, or null for it to be a root-level group.</param>
	public abstract AudioGroup CreateAudioGroup(string? name, AudioGroup? parentGroup);

	/// <summary>
	/// Plays the specified Sound through the specified AudioGroup.
	/// </summary>
	/// <param name="audioGroup">The audio group in which the sound will play and from which it will inherit adjustments.</param>
	/// <param name="volume">Volume at which to play sound.</param>
	/// <param name="speed">Speed at which to play sound.</param>
	/// <param name="start">Time in seconds into the sound file at which the audio should start playing.</param>
	/// <param name="loop">Whether the sound should be repeated until stopped.</param>
	/// <param name="filter">The filter, if any, to apply to the played sound.</param>
	/// <returns>
	/// A SoundInstance representing the state of the now-playing sound instance. Once the sound instance has stopped playing,
	/// the returned SoundInstance object will likely be reused to represent future sound instances and thus its information
	/// should not be considered reliable after the sound instance has stopped. In order to (temporarily or permanently) prevent
	/// the SoundInstance from being reused in the future, call its Retain() method.
	/// </returns>
	[return: NotNullIfNotNull("sound")]
	public abstract SoundInstance? Play(Sound? sound, AudioGroup? audioGroup, float volume = 1f, float speed = 1f, Time start = default(Time), bool loop = false, FilterParams? filter = null);

	/// <summary>
	/// Plays the specified Sound through the MasterAudioGroup.
	/// </summary>
	/// <param name="volume">Volume at which to play sound.</param>
	/// <param name="speed">Speed at which to play sound.</param>
	/// <param name="start">Time in seconds into the sound file at which the audio should start playing.</param>
	/// <param name="loop">Whether the sound should be repeated until stopped.</param>
	/// <param name="filter">The filter, if any, to apply to the played sound.</param>
	/// <returns>
	/// A SoundInstance representing the state of the now-playing sound instance. Once the sound instance has stopped playing,
	/// the returned SoundInstance object will likely be reused to represent future sound instances and thus its information
	/// should not be considered reliable after the sound instance has stopped. In order to (temporarily or permanently) prevent
	/// the SoundInstance from being reused in the future, call its Retain() method.
	/// </returns>
	[return: NotNullIfNotNull("sound")]
	public SoundInstance? Play(Sound? sound, float volume = 1f, float speed = 1f, Time start = default(Time), bool loop = false, FilterParams? filter = null)
	{
		return Play(sound, DefaultAudioGroup, volume, speed, start, loop, filter);
	}

	/// <summary>
	/// Plays the specified audio effect through the MasterAudioGroup.
	/// </summary>
	/// <param name="loop">Whether the sound should be repeated until stopped.</param>
	/// <returns>
	/// A SoundInstance representing the state of the now-playing sound instance. Once the sound instance has stopped playing,
	/// the returned SoundInstance object will likely be reused to represent future sound instances and thus its information
	/// should not be considered reliable after the sound instance has stopped. In order to (temporarily or permanently) prevent
	/// the SoundInstance from being reused in the future, call its Retain() method.
	/// </returns>
	public SoundInstance? Play(ISoundEffect? soundEffect, bool loop = false)
	{
		if (soundEffect == null)
		{
			return null;
		}
		IReadOnlyList<Sound> sounds = soundEffect.Sounds;
		if (sounds == null)
		{
			goto IL_004b;
		}
		int count = sounds.Count;
		Sound sound;
		if (count <= 1)
		{
			if (count != 1)
			{
				goto IL_004b;
			}
			sound = soundEffect.Sounds[0];
		}
		else
		{
			sound = _rand.SelectElement(soundEffect.Sounds);
		}
		goto IL_004e;
		IL_004b:
		sound = null;
		goto IL_004e;
		IL_004e:
		Sound sound2 = sound;
		float volume = (soundEffect.VolumeRange.IsRanged ? _rand.Single(soundEffect.VolumeRange) : soundEffect.VolumeRange.Min);
		float speed = (soundEffect.SpeedRange.IsRanged ? _rand.Single(soundEffect.SpeedRange) : soundEffect.SpeedRange.Min);
		Time start = (soundEffect.StartRange.IsRanged ? _rand.Time(soundEffect.StartRange) : soundEffect.StartRange.Min);
		return Play(sound2, volume, speed, start, loop, soundEffect.Filter);
	}

	/// <summary>
	/// Plays the specified audio effect through the specified AudioGroup.
	/// </summary>
	/// <param name="audioGroup">The audio group in which the sound will play and from which it will inherit adjustments.</param>
	/// <param name="loop">Whether the sound should be repeated until stopped.</param>
	/// <returns>
	/// A SoundInstance representing the state of the now-playing sound instance. Once the sound instance has stopped playing,
	/// the returned SoundInstance object will likely be reused to represent future sound instances and thus its information
	/// should not be considered reliable after the sound instance has stopped. In order to (temporarily or permanently) prevent
	/// the SoundInstance from being reused in the future, call its Retain() method.
	/// </returns>
	public SoundInstance? Play(ISoundEffect? soundEffect, AudioGroup? audioGroup, bool loop = false)
	{
		if (soundEffect == null)
		{
			return null;
		}
		IReadOnlyList<Sound> sounds = soundEffect.Sounds;
		if (sounds == null)
		{
			goto IL_004b;
		}
		int count = sounds.Count;
		Sound sound;
		if (count <= 1)
		{
			if (count != 1)
			{
				goto IL_004b;
			}
			sound = soundEffect.Sounds[0];
		}
		else
		{
			sound = _rand.SelectElement(soundEffect.Sounds);
		}
		goto IL_004e;
		IL_004b:
		sound = null;
		goto IL_004e;
		IL_004e:
		Sound sound2 = sound;
		float volume = (soundEffect.VolumeRange.IsRanged ? _rand.Single(soundEffect.VolumeRange) : soundEffect.VolumeRange.Min);
		float speed = (soundEffect.SpeedRange.IsRanged ? _rand.Single(soundEffect.SpeedRange) : soundEffect.SpeedRange.Min);
		Time start = (soundEffect.StartRange.IsRanged ? _rand.Time(soundEffect.StartRange) : soundEffect.StartRange.Min);
		return Play(sound2, audioGroup, volume, speed, start, loop, soundEffect.Filter);
	}

	/// <summary>
	/// Fills the specified list with all of the currently-playing SoundInstance objects.
	/// </summary>
	public abstract void GetAllSoundInstances(IList<SoundInstance> instances);

	/// <summary>
	/// Returns the debug text to be printed by the Director.
	/// </summary>
	public abstract string GetDebugText();
}
