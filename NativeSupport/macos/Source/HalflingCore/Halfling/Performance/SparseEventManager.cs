using System;
using System.Collections.Generic;

namespace Halfling.Performance;

/// <summary>
/// Manages the subscription, un-subscription, and invocation of multiple events.
/// Memory usage will be optimized for the case where only a fraction of the events are suspected to be subscribed to at any point in time.
/// This is NOT thread-safe.
/// </summary>
public struct SparseEventManager
{
	private Dictionary<SparseEventKey, Delegate>? _handlers;

	/// <summary>
	/// Adds the specified delegate as a handler for the event corresponding to the specified key.
	/// </summary>
	public void Add<THandler>(SparseEventKey eventKey, THandler? handler, SparseEventUpdater<THandler> updater) where THandler : Delegate
	{
		if (updater == null)
		{
			throw new ArgumentNullException("updater");
		}
		if (!(handler == null))
		{
			if (_handlers == null)
			{
				_handlers = new Dictionary<SparseEventKey, Delegate>();
			}
			if (_handlers.TryGetValue(eventKey, out Delegate d))
			{
				THandler cur = (THandler)d;
				cur = updater(cur, handler);
				_handlers[eventKey] = cur;
			}
			else
			{
				_handlers.Add(eventKey, handler);
			}
		}
	}

	/// <summary>
	/// Removes the specified delegate as a handler for the event corresponding to the specified key.
	/// </summary>
	public void Remove<THandler>(SparseEventKey eventKey, THandler? handler, SparseEventUpdater<THandler> updater) where THandler : Delegate
	{
		if (updater == null)
		{
			throw new ArgumentNullException("updater");
		}
		if (!(handler == null) && _handlers != null && _handlers.TryGetValue(eventKey, out Delegate d))
		{
			THandler cur = (THandler)d;
			cur = updater(cur, handler);
			if (cur == null)
			{
				_handlers.Remove(eventKey);
			}
			else
			{
				_handlers[eventKey] = cur;
			}
		}
	}

	/// <summary>
	/// Returns the event handler, if any, registered for the event corresponding to the specified key.
	/// </summary>
	public THandler? Get<THandler>(SparseEventKey eventKey) where THandler : Delegate
	{
		if (_handlers != null && _handlers.TryGetValue(eventKey, out Delegate d))
		{
			return (THandler)d;
		}
		return null;
	}
}
