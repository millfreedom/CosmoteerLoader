using System;
using System.Threading.Tasks;
using Halfling.Async;

namespace Halfling.Timing;

/// <summary>
/// Tracks the passage of time.
/// </summary>
public class Clock : IDisposable
{
	private readonly UntilValueTaskQueue<Time> _tasks = new UntilValueTaskQueue<Time>();

	/// <summary>
	/// Gets the time between when this Clock was created and the last call to Poll().
	/// </summary>
	public Time Time { get; private set; }

	/// <summary>
	/// Gets the time between the last call to Poll() and the one before it.
	/// </summary>
	public Time DeltaTime { get; private set; }

	/// <summary>
	/// Gets or sets the maximum "virtual" time that can pass between calls to Poll().
	/// The default is positive infinity.
	/// </summary>
	public Time MaxDeltaTime { get; set; } = float.PositiveInfinity;

	/// <summary>
	/// Gets or sets the factor by which this clock's speed is multiplied
	/// The default is 1.0.
	/// </summary>
	public float ScaleFactor { get; set; } = 1f;

	/// <summary>
	/// Gets or sets whether advancement of time is currently paused. When paused, the DeltaTime will be 0 regardless of ScaleFactor.
	/// The default is false.
	/// </summary>
	public bool Paused { get; set; }

	/// <summary>
	/// Releases any unmanaged resources allocated by this Clock.
	/// </summary>
	public void Dispose()
	{
		Dispose(disposing: true);
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by this Clock.
	/// </summary>
	protected virtual void Dispose(bool disposing)
	{
	}

	/// <summary>
	/// Advances the clock by the specified amount of time.
	/// </summary>
	/// <param name="rawDeltaTime">The raw amount of time that has passed, not taking into considering the MaxDeltaTime, ScaleFactor, or Paused properties.</param>
	public void Advance(Time rawDeltaTime)
	{
		if (!Paused)
		{
			DeltaTime = Mathx.Min((double)rawDeltaTime * (double)ScaleFactor, MaxDeltaTime);
			Time += DeltaTime;
			_tasks.Value = Time;
		}
		else
		{
			DeltaTime = Time.Zero;
		}
	}

	/// <summary>
	/// Sets the Time property to the specified value. Automatically computes a DeltaTime based on the new and previous times.
	/// </summary>
	public void SetTime(Time time)
	{
		SetTime(time, time - Time);
	}

	/// <summary>
	/// Sets the Time and DeltaTime properties to the specified values.
	/// </summary>
	/// <param name="time"></param>
	/// <param name="deltaTime"></param>
	public void SetTime(Time time, Time deltaTime)
	{
		DeltaTime = deltaTime;
		Time = time;
		_tasks.Value = time;
	}

	/// <summary>
	/// Gets the debug text to be printed by the Director.
	/// </summary>
	public virtual string GetDebugText()
	{
		return $"{GetType().Name}\n  time: {Time}\n";
	}

	/// <summary>
	/// Returns a task that is completed on or after the specified time.
	/// </summary>
	public Task UntilTime(Time time)
	{
		return _tasks.UntilValue(time);
	}

	/// <summary>
	/// Returns a task that is completed after the specified amount of time elapses.
	/// </summary>
	public Task UntilElapsed(Time elapsed)
	{
		return _tasks.UntilDelta(elapsed);
	}
}
