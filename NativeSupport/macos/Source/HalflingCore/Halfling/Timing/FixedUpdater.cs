using System;
using System.Threading.Tasks;
using Halfling.Async;

namespace Halfling.Timing;

/// <summary>
/// Fires an event at a fixed interval.
/// </summary>
public class FixedUpdater
{
	private readonly UntilValueTaskQueue<int> _fixedUpdateTasks = new UntilValueTaskQueue<int>();

	/// <summary>
	/// Gets or sets the interval between fixed updates.
	/// </summary>
	public Time Interval { get; set; }

	/// <summary>
	/// Gets the number of completed fixed updates that have occurred so far.
	/// This can also be set manually to implement custom recordkeeping.
	/// </summary>
	public int FixedUpdateCount { get; set; }

	/// <summary>
	/// Gets the total accumulated deltaTime passed into Update.
	/// This can also be manually set to implement custom timing.
	/// </summary>
	public Time AccumulatedTime { get; set; }

	/// <summary>
	/// Gets the logical time of the current or last fixed update.
	/// This can also be manually set to implement custom timing.
	/// </summary>
	public Time LogicalTime { get; set; }

	/// <summary>
	/// Gets the logical time of the next fixed update.
	/// </summary>
	public Time NextLogicalTime => LogicalTime + Interval;

	/// <summary>
	/// Gets an inverse lerp "T" value that represents the progress of AccumulatedTime from LogicalTime to NextLogicalTime.
	/// </summary>
	public float TValue => Mathx.InverseLerp(LogicalTime, NextLogicalTime, AccumulatedTime);

	/// <summary>
	/// Gets or sets a predicate that, if not null, will be called for every fixed update to determine whether it should be allowed.
	/// </summary>
	public Predicate<FixedUpdater>? UpdateFilter { get; set; }

	/// <summary>
	/// The current fixed update bucket being processed.
	/// </summary>
	public int CurrentBucket { get; set; }

	/// <summary>
	/// Invoked when a fixed-interval update should occur.
	/// </summary>
	public event EventHandler<EventArgs>? FixedUpdate;

	/// <summary>
	/// Creates a new FixedUpdater that fires FixedUpdate events at the specified interval.
	/// </summary>
	/// <param name="interval">The interval between fixed updates</param>
	public FixedUpdater(Time interval)
	{
		Interval = interval;
	}

	/// <summary>
	/// Adds the specified deltaTime to the current AccumulatedTime and then performs zero or more fixed updates depending on the elapsed time.
	/// </summary>
	/// <param name="action">If not null, will be invoked on each fixed update.</param>
	/// <returns>The number of fixed updates that occurred.</returns>
	public int Advance(Time deltaTime, Action? action = null)
	{
		AccumulatedTime += deltaTime;
		return Advance(action);
	}

	/// <summary>
	/// Performs zero or more fixed updates to advance the current LogicalTime up to the current AccumulatedTime.
	/// </summary>
	/// <param name="action">If not null, will be invoked on each fixed update.</param>
	/// <returns>The number of fixed updates that occurred.</returns>
	public int Advance(Action? action = null)
	{
		int count = 0;
		while (NextLogicalTime <= AccumulatedTime)
		{
			LogicalTime += Interval;
			if (UpdateFilter == null || UpdateFilter(this))
			{
				action?.Invoke();
				_fixedUpdateTasks.Value++;
				FixedUpdate?.Invoke(this, EventArgs.Empty);
				count++;
				FixedUpdateCount++;
			}
		}
		return count;
	}

	/// <summary>
	/// Resets the current LogicalTime to match the current AccumulatedTime.
	/// </summary>
	public void Reset()
	{
		LogicalTime = AccumulatedTime;
	}

	/// <summary>
	/// Returns a Task that is completed when the specified number of FixedUpdate() calls are made.
	/// </summary>
	public Task UntilFixedUpdate(int count = 1)
	{
		return _fixedUpdateTasks.UntilDelta(count);
	}
}
