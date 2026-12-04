using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace Halfling.PortableHashing;

/// <summary>
/// Stores the current state of a PortableHashing operation.
/// </summary>
public class PortableHashState : IDisposable
{
	private class OperationHandle(PortableHashState state, object hashObj) : IDisposable
	{
		private readonly PortableHashState _state = state;

		private readonly object _hashObj = hashObj;

		public void Dispose()
		{
			_state.EndOperation(_hashObj);
		}
	}

	private readonly Stack<object> _stack = new Stack<object>();

	private readonly ConcurrentDictionary<object, int> _hashCache = new ConcurrentDictionary<object, int>();

	[field: ThreadStatic]
	public static PortableHashState? Current { get; private set; }

	private PortableHashState()
	{
	}

	/// <summary>
	/// Attempts to start a hashing operation on <paramref name="hashObj" />, returning a disposable handle.
	/// The returned handle will be null if the <paramref name="hashObj" /> is a circular reference.
	/// </summary>
	public IDisposable? TryStartOperation(object hashObj)
	{
		if (_stack.Contains(hashObj))
		{
			return null;
		}
		_stack.Push(hashObj);
		return new OperationHandle(this, hashObj);
	}

	/// <summary>
	/// Caches the hash for the specified object so that it can be retrieved later without recomputing.
	/// </summary>
	public void CacheObjectHash(object obj, int hash)
	{
		_hashCache.TryAdd(obj, hash);
	}

	/// <summary>
	/// Attempts to retrieve the hash cached for the specified object, if any.
	/// </summary>
	public bool TryGetCachedHash(object obj, out int hash)
	{
		return _hashCache.TryGetValue(obj, out hash);
	}

	public void Dispose()
	{
		Current = null;
	}

	/// <summary>
	/// Creates a new state and sets it as the current, until it is disposed.
	/// </summary>
	/// <exception cref="T:System.InvalidOperationException"><see cref="P:Halfling.PortableHashing.PortableHashState.Current" /> is not null</exception>
	public static PortableHashState CreateState()
	{
		if (Current != null)
		{
			throw new InvalidOperationException("A previously created state is still active.");
		}
		return Current = new PortableHashState();
	}

	/// <summary>
	/// Creates and sets a new current state if it is currently null, returning its dispose handle.
	/// </summary>
	public static IDisposable? EnsureStateCreated()
	{
		if (Current != null)
		{
			return null;
		}
		return Current = new PortableHashState();
	}

	private void EndOperation(object hashObj)
	{
		object popped = _stack.Pop();
		if (popped != hashObj)
		{
			throw new InvalidOperationException("Hashing operation was ended with child operations still running");
		}
	}
}
