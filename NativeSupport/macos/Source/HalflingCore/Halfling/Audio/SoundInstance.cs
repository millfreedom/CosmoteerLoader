using System;
using System.Threading.Tasks;
using Halfling.Timing;

namespace Halfling.Audio;

/// <summary>
/// Represents an instance of a playing or played sound.
/// </summary>
public abstract class SoundInstance : IAudioFilterable
{
	/// <summary>
	/// An exception thrown when a sound instance is not valid for use because it has been released for reuse.
	/// </summary>
	public class SoundInstanceInvalidException : InvalidOperationException
	{
		public SoundInstanceInvalidException()
			: base("The sound instance cannot be used because it has been finished and released.")
		{
		}
	}

	/// <summary>
	/// Gets the Sound associated with this instance.
	/// </summary>
	public abstract Sound Sound { get; }

	/// <summary>
	/// Gets the AudioGroup in which this instance is playing and inheriting adjustments.
	/// </summary>
	public abstract AudioGroup AudioGroup { get; }

	/// <summary>
	/// Gets whether this instance has been permanently stopped.
	/// </summary>
	public abstract bool IsStopped { get; }

	/// <summary>
	/// Gets or sets whether this instance is temporarily paused.
	/// An instance that is paused but not stopped will remain in memory.
	/// </summary>
	public abstract bool Paused { get; set; }

	/// <summary>
	/// Gets or sets whether this instance should reset to the beginning when it reaches the end of the Sound.
	/// </summary>
	public abstract bool Loop { get; set; }

	/// <summary>
	/// Gets or sets the volume of this instance as a fraction of the original volume of the Sound.
	/// </summary>
	public abstract float Volume { get; set; }

	/// <summary>
	/// Gets or sets the speed of this instance as a fraction of the original speed of the Sound.
	/// </summary>
	public abstract float Speed { get; set; }

	/// <summary>
	/// Gets or sets the position of this instance from the beginning of the Sound.
	/// </summary>
	public abstract Time Position { get; set; }

	/// <summary>
	/// Gets or sets the parameters for the audio filter that should be applied to this sound instance,
	/// or null to disable filtering.
	/// </summary>
	public abstract FilterParams? Filter { get; set; }

	/// <summary>
	/// Invoked when this SoundInstance has been stopped, either because the Stop() method was manually called,
	/// or because it played to completion.
	/// </summary>
	public abstract event EventHandler<EventArgs> Stopped;

	/// <summary>
	/// Permanently stops this instance from playing.
	/// </summary>
	public abstract void Stop();

	/// <summary>
	/// Increases the retain count of this instance by one. If the retain count is greater than zero
	/// when this instance stops, then it will immediately become available for reuse to represent future
	/// played sounds.
	/// </summary>
	public abstract void Retain();

	/// <summary>
	/// Decreases the retain count of this instance by one. If the retain count is lowered to zero
	/// after this instance stops, then it will immediately become available for reuse to represent future
	/// played sounds. The retain count cannot be lowered to less than zero.
	/// </summary>
	public abstract void Release();

	/// <summary>
	/// Returns a Task that is completed when this instance has stopped playing.
	/// </summary>
	public abstract Task UntilStopped();

	/// <summary>
	/// Adds a callback that will be invoked when this sound instance's position meets or passes the specified time.
	/// </summary>
	/// <param name="fireOnce">If true, then the callback will be invoked only once, even if this instance is looping or its position is moved to before the specified position.</param>
	public abstract void AddPositionCallback(Time pos, EventHandler<EventArgs> callback, bool fireOnce = false);

	/// <summary>
	/// Returns a Task that is completed when this sound instance's position meets or passes the specified time.
	/// </summary>
	public abstract Task UntilPosition(Time pos);
}
