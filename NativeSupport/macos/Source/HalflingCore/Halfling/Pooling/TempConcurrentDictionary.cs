using System;
using System.Collections.Concurrent;

namespace Halfling.Pooling;

/// <summary>
/// A ConcurrentDictionary that is used only for short durations and then recycled for reuse later.
/// Call TempConcurrentDictionary.Alloc() to get a temporary ConcurrentDictionary, and then call Dispose() to free it
/// for later reuse.
/// </summary>
public class TempConcurrentDictionary<TKey, TValue> : ConcurrentDictionary<TKey, TValue>, IDisposable where TKey : notnull
{
	/// <summary>
	/// Initializes the ObjectPool.
	/// </summary>
	static TempConcurrentDictionary()
	{
		ObjectPool<TempConcurrentDictionary<TKey, TValue>>.Allocator = () => new TempConcurrentDictionary<TKey, TValue>();
		ObjectPool<TempConcurrentDictionary<TKey, TValue>>.Deinitializer = (TempConcurrentDictionary<TKey, TValue> obj) =>
		{
			obj.Clear();
		};
	}

	/// <summary>
	/// Private constructor to enforce Alloc() call.
	/// </summary>
	private TempConcurrentDictionary()
	{
	}

	/// <summary>
	/// Returns a new TempConcurrentDictionary, allocating it if necessary.
	/// </summary>
	public static TempConcurrentDictionary<TKey, TValue> Alloc()
	{
		return ObjectPool<TempConcurrentDictionary<TKey, TValue>>.Alloc();
	}

	/// <summary>
	/// Clears this TempConcurrentDictionary and then marks it for later reuse.
	/// </summary>
	public void Dispose()
	{
		ObjectPool<TempConcurrentDictionary<TKey, TValue>>.Recycle(this);
	}
}
