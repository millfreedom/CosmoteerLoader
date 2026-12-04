using System;
using System.Collections.Generic;
using Halfling;
using Halfling.Audio;
using Halfling.Logging;
using Halfling.Pooling;
using Halfling.Timing;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Manages a single playing sound effect that is controlled by multiple audio effects.
/// </summary>
internal class SharedSoundEffect
{
	/// <summary>
	/// The interface implemented by sound instances that have a filter factor.
	/// </summary>
	public interface IHasFilterFactor
	{
		/// <summary>
		/// Gets or sets the strength that this instance contributes to the actual instance's filter.
		/// </summary>
		float FilterFactor { get; set; }
	}

	/// <summary>
	/// Implements the SoundInstance abstract class so that each AudioEffect can manage its own contribution to the instance without regard of the other effects.
	/// </summary>
	private class VirtualSoundInstance : BaseSoundInstance, IHasFilterFactor
	{
		private SharedSoundEffect? _sse;

		private float _volume;

		private float _filterFactor;

		/// <summary>
		/// Gets the Sound associated with this instance.
		/// </summary>
		public override Sound Sound => _sse._actualInstance.Sound;

		/// <summary>
		/// Gets the AudioGroup in which this instance is playing and inheriting adjustments.
		/// </summary>
		public override AudioGroup AudioGroup => _sse._actualInstance.AudioGroup;

		/// <summary>
		/// Gets whether this instance has been permanently stopped.
		/// </summary>
		public override bool IsStopped => _sse == null;

		/// <summary>
		/// Gets or sets whether this instance is temporarily paused.
		/// An instance that is paused but not stopped will remain in memory.
		/// </summary>
		public override bool Paused
		{
			get
			{
				return false;
			}
			set
			{
				throw new InvalidOperationException("Cannot pause a shared sound effect.");
			}
		}

		/// <summary>
		/// Gets or sets whether this instance should reset to the beginning when it reaches the end of the Sound.
		/// </summary>
		public override bool Loop
		{
			get
			{
				return _sse._actualInstance.Loop;
			}
			set
			{
				throw new InvalidOperationException("Cannot modify the looping of a shared sound effect.");
			}
		}

		/// <summary>
		/// Gets or sets the volume of this instance as a fraction of the original volume of the Sound.
		/// </summary>
		public override float Volume
		{
			get
			{
				return _volume;
			}
			set
			{
				if (value < 0f)
				{
					throw new ArgumentOutOfRangeException("value");
				}
				if (float.IsNaN(value))
				{
					throw new ArgumentOutOfRangeException("value", "Is NaN.");
				}
				if (!value.Equals(_volume))
				{
					_volume = value;
					lock (_sse)
					{
						_sse.UpdateVolume();
					}
				}
			}
		}

		/// <summary>
		/// Gets or sets the speed of this instance as a fraction of the original speed of the Sound.
		/// </summary>
		public override float Speed
		{
			get
			{
				return _sse._actualInstance.Speed;
			}
			set
			{
			}
		}

		/// <summary>
		/// Gets or sets the position of this instance from the beginning of the Sound.
		/// </summary>
		public override Time Position
		{
			get
			{
				return _sse._actualInstance.Position;
			}
			set
			{
				throw new InvalidOperationException("Cannot change the position of a shared sound effect.");
			}
		}

		/// <summary>
		/// Gets or sets the parameters for the audio filter that should be applied to this sound instance,
		/// or null to disable filtering.
		/// </summary>
		public override FilterParams? Filter
		{
			get
			{
				return _sse._actualInstance.Filter;
			}
			set
			{
				if (!value.Equals(Filter))
				{
					throw new InvalidOperationException("Cannot change the filter of a shared sound effect.");
				}
			}
		}

		/// <summary>
		/// Gets or sets the strength that this instance contributes to the actual instance's filter.
		/// </summary>
		public float FilterFactor
		{
			get
			{
				return _filterFactor;
			}
			set
			{
				if (value < 0f || value > 1f)
				{
					throw new ArgumentOutOfRangeException("value");
				}
				if (float.IsNaN(value))
				{
					throw new ArgumentOutOfRangeException("value", "Is NaN.");
				}
				if (!value.Equals(_filterFactor))
				{
					_filterFactor = value;
					lock (_sse)
					{
						_sse.UpdateFilter();
					}
				}
			}
		}

		/// <summary>
		/// Initializes the ObjectPool.
		/// </summary>
		static VirtualSoundInstance()
		{
			ObjectPool<VirtualSoundInstance>.Allocator = () => new VirtualSoundInstance();
		}

		/// <summary>
		/// Returns an unused VirtualSoundInstance, taking it from the cache of unused instances if possible.
		/// </summary>
		public static VirtualSoundInstance Alloc()
		{
			return ObjectPool<VirtualSoundInstance>.Alloc();
		}

		/// <summary>
		/// Private constructor to prevent uncached instantiation.
		/// </summary>
		private VirtualSoundInstance()
		{
		}

		/// <summary>
		/// Initializes VirtualSoundInstance for the specified SharedSoundEffect.
		/// </summary>
		public void Init(SharedSoundEffect sse, float volume, float speed, float filterFactor)
		{
			if (sse == null)
			{
				throw new ArgumentNullException("sse");
			}
			if (float.IsNaN(volume))
			{
				throw new ArgumentOutOfRangeException("volume", "Is NaN.");
			}
			_sse = sse;
			_volume = volume;
			_filterFactor = filterFactor;
			_sse._actualInstance.Stopped += OnActualInstanceStopped;
		}

		/// <summary>
		/// Should be implemented by derived classes to handle stopping.
		/// </summary>
		protected override void StopImpl()
		{
			if (_sse == null)
			{
				return;
			}
			lock (_sse)
			{
				_sse._actualInstance.Stopped -= OnActualInstanceStopped;
				_sse._virtualInstances.Remove(this);
				if (_sse._virtualInstances.Count == 0)
				{
					_sse._actualInstance.Stop();
				}
				else if (!_sse._actualInstance.IsStopped)
				{
					_sse.UpdateVolume();
					_sse.UpdateFilter();
				}
			}
			_sse = null;
		}

		/// <summary>
		/// Releases this NullSoundInstance to the AudioManager.
		/// </summary>
		protected override void ReleaseToManagerImpl()
		{
			ObjectPool<VirtualSoundInstance>.Recycle(this);
		}

		/// <summary>
		/// Called when the actual sound instance has stopped playing.
		/// </summary>
		private void OnActualInstanceStopped(object? sender, EventArgs e)
		{
			Stop();
		}
	}

	private readonly SoundInstance _actualInstance;

	private readonly List<VirtualSoundInstance> _virtualInstances = new List<VirtualSoundInstance>();

	private readonly float _maxConcurrentVolume;

	private readonly DynamicFilterParams? _baseFilter;

	/// <summary>
	/// Gets the current total combined volume of all virtual sound instances. This may be greater than 1.
	/// </summary>
	public float TotalVolume { get; private set; }

	/// <summary>
	/// Invoked when all virtual instances of the shared sound effect have stopped.
	/// </summary>
	public event EventHandler<EventArgs> Stopped
	{
		add
		{
			_actualInstance.Stopped += value;
		}
		remove
		{
			_actualInstance.Stopped -= value;
		}
	}

	/// <summary>
	/// Creates a new SharedSoundEffect and starts playing the specified sound.
	/// </summary>
	public SharedSoundEffect(Sound sound, AudioGroup audioGroup, float volume, float speed, Time start, bool loop, float maxConcurrentVolume, DynamicFilterParams? filter, float filterFactor, out SoundInstance virtualInstance)
	{
		_maxConcurrentVolume = maxConcurrentVolume;
		_baseFilter = filter;
		_actualInstance = App.Audio.Play(sound, audioGroup, Mathx.Min(volume, _maxConcurrentVolume), speed, start, loop, filter?.ToFilterParams(filterFactor));
		virtualInstance = VirtualSoundInstance.Alloc();
		((VirtualSoundInstance)virtualInstance).Init(this, volume, speed, filterFactor);
		_virtualInstances.Add((VirtualSoundInstance)virtualInstance);
	}

	/// <summary>
	/// Adds a new virtual sound instance of the specified volume to this shared sound effect.
	/// </summary>
	public SoundInstance AddVirtualInstance(float volume, float speed, float filterFactor)
	{
		VirtualSoundInstance ret = VirtualSoundInstance.Alloc();
		ret.Init(this, volume, speed, filterFactor);
		_virtualInstances.Add(ret);
		UpdateVolume();
		UpdateFilter();
		return ret;
	}

	/// <summary>
	/// Updates the current volume of the actual sound instance according to the total volumes of all of the virtual instances.
	/// </summary>
	private void UpdateVolume()
	{
		float total = 0f;
		for (int i = 0; i < _virtualInstances.Count; i++)
		{
			total += _virtualInstances[i].Volume;
		}
		TotalVolume = total;
		total = Mathx.Min(total, _maxConcurrentVolume);
		try
		{
			_actualInstance.Volume = total;
		}
		catch
		{
			Logger.Log("Failed setting volume to: " + total);
			throw;
		}
	}

	/// <summary>
	/// Updates the current filter of the actual sound instance according to the total filter factors (weighted by volumes) of all of the virtual instances.
	/// </summary>
	private void UpdateFilter()
	{
		if (_baseFilter == null)
		{
			return;
		}
		float minFilterFactor = 1f;
		for (int i = 0; i < _virtualInstances.Count; i++)
		{
			VirtualSoundInstance vsi = _virtualInstances[i];
			minFilterFactor = Mathx.Min(minFilterFactor, vsi.FilterFactor);
		}
		try
		{
			_actualInstance.Filter = _baseFilter?.ToFilterParams(minFilterFactor);
		}
		catch
		{
			Logger.Log("Failed setting filter factor to: " + minFilterFactor);
			throw;
		}
	}
}
