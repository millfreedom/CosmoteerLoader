using System;
using System.Collections.Generic;

namespace Halfling.Pooling;

/// <summary>
/// A Dictionary that is used only for short durations and then recycled for reuse later.
/// Call TempDictionary.Alloc() to get a temporary Dictionary, and then call Dispose() to free it
/// for later reuse.
/// </summary>
public class TempDictionary<TKey, TValue> : Dictionary<TKey, TValue>, IDisposable where TKey : notnull
{
	/// <summary>
	/// Initializes the ObjectPool.
	/// </summary>
	static TempDictionary()
	{
		ObjectPool<TempDictionary<TKey, TValue>>.Allocator = () => new TempDictionary<TKey, TValue>();
		ObjectPool<TempDictionary<TKey, TValue>>.Deinitializer = (TempDictionary<TKey, TValue> obj) =>
		{
			obj.Clear();
		};
	}

	/// <summary>
	/// Private constructor to enforce Alloc() call.
	/// </summary>
	private TempDictionary()
	{
	}

	/// <summary>
	/// Returns a new TempDictionary, allocating it if necessary.
	/// </summary>
	public static TempDictionary<TKey, TValue> Alloc()
	{
		return ObjectPool<TempDictionary<TKey, TValue>>.Alloc();
	}

	/// <summary>
	/// Clears this TempDictionary and then marks it for later reuse.
	/// </summary>
	public void Dispose()
	{
		ObjectPool<TempDictionary<TKey, TValue>>.Recycle(this);
	}
}
