using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using Halfling.IO;
using Halfling.Timing;

namespace Halfling.Audio.Null;

/// <summary>
/// Provides an implementation of AudioManager that doesn't play any sound but otherwise behaves identically.
/// </summary>
public class NullAudioManager : AudioManager
{
	/// <summary>
	/// Implements Sound for NullAudioManager.
	/// </summary>
	private class NullSound : Sound
	{
		private Time _duration;

		/// <summary>
		/// Gets the duration of this sound.
		/// </summary>
		public override Time Duration => _duration;

		/// <summary>
		/// Creates a new NullSound
		/// </summary>
		public NullSound(AbsolutePath? filepath, StreamingMode streamingMode, float duration)
			: base(new CreationParameters(filepath, streamingMode))
		{
			_duration = duration;
		}

		/// <summary>
		/// Reloads the sound data from the specified stream.
		/// </summary>
		public override void Reload(SoundStream stream)
		{
			_duration = stream.Duration;
		}

		/// <summary>
		/// Plays this sound to the user.
		/// </summary>
		/// <param name="loop">Whether the sound should be repeated until stopped.</param>
		/// <param name="volume">Volume at which to play sound.</param>
		/// <param name="speed">Speed at which to play sound.</param>
		/// <param name="start">Time in seconds into the sound file at which the audio should start playing.</param>
		/// <param name="audioGroup">The audio group in which the sound will play and from which it will inherit adjustments.</param>
		/// <param name="filter">The filter, if any, to apply to the played sound.</param>
		/// <returns>The instance object representing the playing sound.</returns>
		internal NullSoundInstance Play(NullAudioManager aud, float volume, float speed, Time start, bool loop, NullAudioGroup audioGroup, FilterParams? filter)
		{
			NullSoundInstance ret = aud.AllocNullSoundInstance();
			ret.InitAndPlay(this, volume, speed, start, loop, audioGroup, filter);
			return ret;
		}
	}

	/// <summary>
	/// Null implementation of SoundFactory.
	/// </summary>
	public class NullSoundFactory : SoundFactory
	{
		/// <summary>
		/// Creates a Sound from the specified SoundStream.
		/// </summary>
		protected override Sound CreateSound(SoundStream stream, bool ownsStream, AbsolutePath? filepath, ref StreamingMode streamingMode, StreamingSoundConfig? streamingConfig)
		{
			NullSound ret = new NullSound(filepath, streamingMode, stream.Duration);
			if (ownsStream)
			{
				stream.Dispose();
			}
			return ret;
		}
	}

	/// <summary>
	/// Implementation of SoundInstance for the NullAudioManager.
	/// </summary>
	private class NullSoundInstance : BaseSoundInstance
	{
		private readonly NullAudioManager _aud;

		private NullSound? _sound;

		private NullAudioGroup? _audioGroup;

		private bool _stopped = true;

		private Time _prevPosition = Time.MinValue;

		/// <summary>
		/// Gets the Sound associated with this instance.
		/// </summary>
		public override Sound Sound => _sound ?? throw new InvalidOperationException("Sound instance is not playing.");

		/// <summary>
		/// Gets the AudioGroup in which this instance is playing and inheriting adjustments.
		/// </summary>
		public override AudioGroup AudioGroup => _audioGroup ?? throw new InvalidOperationException("Sound instance is not playing.");

		/// <summary>
		/// Gets whether this instance has been permanently stopped.
		/// </summary>
		public override bool IsStopped => _stopped;

		/// <summary>
		/// Gets or sets whether this instance is temporarily paused.
		/// An instance that is paused but not stopped will remain in memory.
		/// </summary>
		public override bool Paused
		{
			get;
			set
			{
				using (_lockObj.EnterScope())
				{
					field = value;
				}
			}
		}

		/// <summary>
		/// Gets or sets whether this instance should reset to the beginning when it reaches the end of the Sound.
		/// </summary>
		public override bool Loop
		{
			get;
			set
			{
				using (_lockObj.EnterScope())
				{
					field = value;
				}
			}
		}

		/// <summary>
		/// Gets or sets the volume of this instance as a fraction of the original volume of the Sound.
		/// </summary>
		public override float Volume
		{
			get;
			set
			{
				if (value < 0f)
				{
					throw new ArgumentOutOfRangeException("value", "Volume must not be less than zero.");
				}
				field = value;
			}
		}

		/// <summary>
		/// Gets or sets the speed of this instance as a fraction of the original speed of the Sound.
		/// </summary>
		public override float Speed
		{
			get;
			set
			{
				if (value < 0f)
				{
					throw new ArgumentOutOfRangeException("value", "Speed must not be less than zero.");
				}
				using (_lockObj.EnterScope())
				{
					field = value;
				}
			}
		}

		/// <summary>
		/// Gets or sets the position of this instance from the beginning of the Sound.
		/// </summary>
		public override Time Position
		{
			get;
			set
			{
				using (_lockObj.EnterScope())
				{
					field = value;
					_prevPosition = value;
				}
			}
		}

		/// <summary>
		/// Gets or sets the parameters for the audio filter that should be applied to this sound instance,
		/// or null to disable filtering.
		/// </summary>
		public override FilterParams? Filter { get; set; }

		/// <summary>
		/// Creates a new NullSoundInstance.
		/// </summary>
		public NullSoundInstance(NullAudioManager aud)
		{
			_aud = aud;
		}

		/// <summary>
		/// Initializes this unused NullSoundInstance and starts "playing" its silent audio.
		/// </summary>
		public void InitAndPlay(NullSound sound, float volume, float speed, Time start, bool loop, NullAudioGroup audioGroup, FilterParams? filter)
		{
			_sound = sound;
			_stopped = false;
			Position = start;
			Paused = false;
			Volume = volume;
			Speed = speed;
			Loop = loop;
			_audioGroup = audioGroup;
			Filter = filter;
			Position = Time.Zero;
			audioGroup.AddInstance(this);
		}

		/// <summary>
		/// Should be implemented by derived classes to handle stopping.
		/// </summary>
		protected override void StopImpl()
		{
			_stopped = true;
			_audioGroup.RemoveInstance(this);
		}

		/// <summary>
		/// Releases this NullSoundInstance to the AudioManager.
		/// </summary>
		protected override void ReleaseToManagerImpl()
		{
			_sound = null;
			_audioGroup = null;
			_aud.ReleaseNullSoundInstance(this);
		}

		/// <summary>
		/// Updates this NullSoundInstance, advancing its position and possibly stopping it.
		/// </summary>
		internal void Update(Time dt)
		{
			using (_lockObj.EnterScope())
			{
				if (Paused || IsStopped)
				{
					return;
				}
				Position += (Time)(Speed * _audioGroup.TotalSpeed * (float)dt);
				if (Position > Sound.Duration)
				{
					if (Loop)
					{
						Position = 0f;
					}
					else
					{
						Position = Sound.Duration;
						InvokePositionCallbacks(_prevPosition, Time.MaxValue);
						Stop();
					}
				}
				if (!IsStopped)
				{
					InvokePositionCallbacks(_prevPosition, Position);
					_prevPosition = Position;
				}
			}
		}
	}

	/// <summary>
	/// Implements an AudioGroup for the NullAudioManager.
	/// </summary>
	private class NullAudioGroup : AudioGroup
	{
		/// <summary>
		/// Gets or sets the volume of this AudioGroup.
		/// The total volume of this group will be this value multiplied by the volume of each of the parent groups up the tree.
		/// </summary>
		public override float Volume { get; set; }

		/// <summary>
		/// Gets or sets hte speed of this AudioGroup.
		/// The total speed of this group will be this value multiplied by the speed of each of the parent groups up the tree.
		/// </summary>
		public override float Speed
		{
			get;
			set
			{
				if (value < 0f)
				{
					throw new ArgumentOutOfRangeException("value", "Speed must not be less than zero.");
				}
				if (!value.Equals(field))
				{
					field = value;
					UpdateTotalSpeed();
				}
			}
		} = 1f;

		/// <summary>
		/// Gets or sets the parameters for the audio filter that should be applied to all audio played through this AudioGroup,
		/// or null to disable filtering. This will filter any child groups as well.
		/// </summary>
		public override FilterParams? Filter { get; set; }

		/// <summary>
		/// Gets the total speed multiplier of sound instances in this group, which is this group's Speed multiplied
		/// by the speed of each parent group up the tree.
		/// </summary>
		internal float TotalSpeed { get; private set; } = 1f;

		/// <summary>
		/// Creates a new NullAudioGroup.
		/// </summary>
		public NullAudioGroup(string? name, AudioGroup? parent)
			: base(name, parent)
		{
		}

		/// <summary>
		/// Adds a WDXSoundInstance to this group.
		/// Assumes that the inherited volume of the specified instance will be independently set.
		/// </summary>
		internal void AddInstance(NullSoundInstance instance)
		{
			AddInstance((SoundInstance)instance);
		}

		/// <summary>
		/// Removes a WDXSoundInstance from this group.
		/// </summary>
		internal void RemoveInstance(NullSoundInstance instance)
		{
			RemoveInstance((SoundInstance)instance);
		}

		/// <summary>
		/// Updates the total inherited speed of this group, its sub-groups, and all instances in this/those groups.
		/// </summary>
		private void UpdateTotalSpeed()
		{
			TotalSpeed = Speed;
			if (ParentGroup != null)
			{
				TotalSpeed *= ((NullAudioGroup)ParentGroup).TotalSpeed;
			}
			foreach (AudioGroup subGroup in SubGroups)
			{
				((NullAudioGroup)subGroup).UpdateTotalSpeed();
			}
		}
	}

	private readonly RealTimeClock _clock = new RealTimeClock();

	private readonly List<NullSoundInstance> _instancesThreaded = new List<NullSoundInstance>();

	private readonly ConcurrentQueue<NullSoundInstance> _unusedSoundInstances = new ConcurrentQueue<NullSoundInstance>();

	/// <summary>
	/// Gets the AudioGroup in which all sounds will be placed by default.
	/// </summary>
	public override AudioGroup DefaultAudioGroup { get; } = new NullAudioGroup("Default", null);

	/// <summary>
	/// Gets or sets the object used to create and load sound data.
	/// </summary>
	public override SoundFactory Sounds { get; } = new NullSoundFactory();

	/// <summary>
	/// Causes any sound-related events to fire.
	/// </summary>
	public override void HandleEvents()
	{
		_clock.AdvanceRealTime();
		lock (_instancesThreaded)
		{
			for (int i = 0; i < _instancesThreaded.Count; i++)
			{
				NullSoundInstance instance = _instancesThreaded[i];
				instance.Update(_clock.DeltaTime);
				if (instance.IsStopped)
				{
					_instancesThreaded.RemoveAt(i--);
				}
			}
		}
	}

	/// <summary>
	/// Creates a new AudioGroup.
	/// </summary>
	/// <param name="parentGroup">The AudioGroup from which the returned group will inherit adjustments, or null for it to be a root-level group.</param>
	public override AudioGroup CreateAudioGroup(string? name, AudioGroup? parentGroup)
	{
		return new NullAudioGroup(name, parentGroup);
	}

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
	public override SoundInstance? Play(Sound? sound, AudioGroup? audioGroup, float volume = 1f, float speed = 1f, Time start = default(Time), bool loop = false, FilterParams? filter = null)
	{
		if (sound == null)
		{
			return null;
		}
		NullSound s = (NullSound)sound;
		NullSoundInstance instance = s.Play(this, volume, speed, start, loop, (NullAudioGroup)(audioGroup ?? DefaultAudioGroup), filter);
		lock (_instancesThreaded)
		{
			_instancesThreaded.Add(instance);
			return instance;
		}
	}

	/// <summary>
	/// Fills the specified list with all of the currently-playing SoundInstance objects.
	/// </summary>
	public override void GetAllSoundInstances(IList<SoundInstance> instances)
	{
		if (instances == null)
		{
			throw new ArgumentNullException("instances");
		}
		lock (_instancesThreaded)
		{
			foreach (NullSoundInstance instance in _instancesThreaded)
			{
				instances.Add(instance);
			}
		}
	}

	/// <summary>
	/// Returns the debug text to be printed by the Director.
	/// </summary>
	public override string GetDebugText()
	{
		StringBuilder text = new StringBuilder("");
		StringBuilder stringBuilder = text;
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(1, 1, stringBuilder);
		handler.AppendFormatted(GetType().Name);
		handler.AppendLiteral("\n");
		stringBuilder2.Append(ref handler);
		lock (_instancesThreaded)
		{
			stringBuilder = text;
			StringBuilder stringBuilder3 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(20, 1, stringBuilder);
			handler.AppendLiteral("  Sound Instances: ");
			handler.AppendFormatted(_instancesThreaded.Count);
			handler.AppendLiteral("\n");
			stringBuilder3.Append(ref handler);
		}
		return text.ToString();
	}

	/// <summary>
	/// Returns an unused NullSoundInstance, taking one from the cache of unused instances if possible.
	/// </summary>
	private NullSoundInstance AllocNullSoundInstance()
	{
		if (_unusedSoundInstances.TryDequeue(out NullSoundInstance ret))
		{
			return ret;
		}
		return new NullSoundInstance(this);
	}

	/// <summary>
	/// Puts the specified NullSoundInstance back into the unused instance cache.
	/// </summary>
	private void ReleaseNullSoundInstance(NullSoundInstance instance)
	{
		_unusedSoundInstances.Enqueue(instance);
	}
}
