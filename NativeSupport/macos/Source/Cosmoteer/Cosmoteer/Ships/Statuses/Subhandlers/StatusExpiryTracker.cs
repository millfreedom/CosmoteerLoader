using System;
using System.Collections.Generic;
using Halfling.Collections;
using Halfling.Timing;

namespace Cosmoteer.Ships.Statuses.Subhandlers;

/// <summary>
/// Tracks status lifetimes, invoking an event when a status expires.
/// </summary>
internal class StatusExpiryTracker<TLocation> where TLocation : notnull
{
	private class StatusExpiryComparer : IComparer<Status<TLocation>>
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
			return x?.ExpiryTime.CompareTo(y.ExpiryTime) ?? (-1);
		}
	}

	private readonly MinQueue<Status<TLocation>> _expiryQueue = new MinQueue<Status<TLocation>>(new StatusExpiryComparer());

	/// <summary>
	/// Invoked when a status expires.
	/// </summary>
	public event Action<Status<TLocation>>? StatusExpired;

	/// <summary>
	/// Registers a <paramref name="status" /> for tracking, if applicable.
	/// </summary>
	public void HandleAddedStatus(Status<TLocation> status)
	{
		if (status.Expires)
		{
			_expiryQueue.Enqueue(status);
		}
	}

	/// <summary>
	/// Removes a <paramref name="status" /> from the tracker, if applicable.
	/// </summary>
	public void HandleRemovedStatus(Status<TLocation> status)
	{
		if (status.Expires)
		{
			_expiryQueue.Remove(status);
		}
	}

	/// <summary>
	/// Notifies the tracker of a change to the expiry time of a <paramref name="status" />.
	/// </summary>
	/// <param name="status"></param>
	public void HandleModifiedStatusExpiry(Status<TLocation> status)
	{
		_expiryQueue.Remove(status);
		HandleAddedStatus(status);
	}

	/// <summary>
	/// Updates the tracker to <paramref name="logicalTime" />, expiring any applicable statuses.
	/// </summary>
	/// <param name="logicalTime">The logical time the tracker should update to.</param>
	public void Update(Time logicalTime)
	{
		Status<TLocation> current;
		while (_expiryQueue.TryPeek(out current) && TryExpire(current, logicalTime))
		{
		}
	}

	/// <summary>
	/// Remove all statuses from the tracker.
	/// </summary>
	public void Clear()
	{
		_expiryQueue.Clear();
	}

	private bool TryExpire(Status<TLocation> status, Time logicalTime)
	{
		if (status.ExpiryTime > logicalTime)
		{
			return false;
		}
		_expiryQueue.Dequeue();
		StatusExpired?.Invoke(status);
		return true;
	}
}
