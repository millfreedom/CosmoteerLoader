using System;
using System.Collections.Generic;
using Halfling.Collections;
using Halfling.Timing;

namespace Cosmoteer.Ships.Statuses.Subhandlers;

/// <summary>
/// Tracks status ticks, invoking an event each time the tick interval elapses for a status. 
/// </summary>
internal class StatusTicker<TLocation> where TLocation : notnull
{
	private class StatusTickComparer : IComparer<Status<TLocation>>
	{
		public int Compare(Status<TLocation>? x, Status<TLocation>? y)
		{
			if (x == y)
			{
				return 0;
			}
			if (y == null)
			{
				return 1;
			}
			return x?.LastTickTime.CompareTo(y.LastTickTime) ?? (-1);
		}
	}

	private struct TickOperation
	{
		public Status<TLocation>? CurrentStatus
		{
			get;
			set
			{
				IsCurrentRemoved = false;
				field = value;
			}
		}

		public bool IsCurrentRemoved { get; private set; }

		public bool OnStatusRemoved(Status<TLocation> removed)
		{
			if (removed != CurrentStatus)
			{
				return false;
			}
			IsCurrentRemoved = true;
			return true;
		}
	}

	/// <summary>
	/// Maximum delta between the next tick time and the current time
	/// </summary>
	private const float MAX_TIME_DEFICIT = 1f;

	private readonly MinQueue<Status<TLocation>> _statusTickQueue = new MinQueue<Status<TLocation>>(new StatusTickComparer());

	private TickOperation _operation;

	public StatusType StatusType { get; }

	/// <summary>
	/// The interval between one tick and the next.
	/// </summary>
	public Time TickInterval { get; }

	public int Count => _statusTickQueue.Count;

	/// <summary>
	/// Invoked when a status ticks.
	/// </summary>
	public event Action<Status<TLocation>>? StatusTicked;

	public StatusTicker(StatusType statusType, Time tickInterval)
	{
		StatusType = statusType;
		TickInterval = tickInterval;
	}

	/// <summary>
	/// Registers a <paramref name="status" /> for updating and ticking.
	/// </summary>
	public void AddStatus(Status<TLocation> status)
	{
		_statusTickQueue.Enqueue(status);
	}

	/// <summary>
	/// Removes a <paramref name="status" /> from this ticker, if it has been added.
	/// </summary>
	public void RemoveStatus(Status<TLocation> status)
	{
		if (!_operation.OnStatusRemoved(status))
		{
			bool removed = _statusTickQueue.Remove(status);
		}
	}

	/// <summary>
	/// Updates the ticker to <paramref name="logicalTime" />, ticking any applicable statuses.
	/// </summary>
	/// <param name="logicalTime">The logical time the ticker should update to.</param>
	public void Update(Time logicalTime)
	{
		Status<TLocation> status;
		while (_statusTickQueue.TryPeek(out status) && TryTick(status, logicalTime))
		{
		}
	}

	/// <summary>
	/// Removes all statuses from the ticker.
	/// </summary>
	public void Clear()
	{
		_statusTickQueue.Clear();
	}

	private bool TryTick(Status<TLocation> status, Time logicalTime)
	{
		Time nextTickTime = status.LastTickTime + TickInterval;
		if (nextTickTime > logicalTime)
		{
			return false;
		}
		Status<TLocation> dequeued = _statusTickQueue.Dequeue();
		_operation.CurrentStatus = dequeued;
		if (StatusType.CanTick(status.Value))
		{
			DoTicks(status, logicalTime, nextTickTime);
		}
		else
		{
			status.LastTickTime = logicalTime;
		}
		if (!_operation.IsCurrentRemoved)
		{
			_statusTickQueue.Enqueue(status);
		}
		_operation.CurrentStatus = null;
		return true;
	}

	private void DoTicks(Status<TLocation> status, Time logicalTime, Time nextTickTime)
	{
		if (logicalTime - nextTickTime > 1f)
		{
			nextTickTime = logicalTime - 1f;
		}
		while (logicalTime >= nextTickTime && !_operation.IsCurrentRemoved)
		{
			StatusTicked?.Invoke(status);
			nextTickTime += TickInterval;
		}
		status.LastTickTime = nextTickTime - TickInterval;
	}
}
