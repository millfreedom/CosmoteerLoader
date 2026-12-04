using System;
using Halfling.Collections;

namespace Halfling.Pooling;

/// <summary>
/// A ReversibleDictionary that is used only for short durations and then recycled for reuse later.
/// Call TempReversibleDictionary.Alloc() to get a temporary dictionary, and then call Dispose() to free it
/// for later reuse.
/// </summary>
public class TempReversibleDictionary<TKey, TValue> : ReversibleDictionary<TKey, TValue>, IDisposable where TKey : notnull where TValue : notnull
{
	/// <summary>
	/// Initializes the ObjectPool.
	/// </summary>
	static TempReversibleDictionary()
	{
		ObjectPool<TempReversibleDictionary<TKey, TValue>>.Allocator = () => new TempReversibleDictionary<TKey, TValue>();
		ObjectPool<TempReversibleDictionary<TKey, TValue>>.Deinitializer = (TempReversibleDictionary<TKey, TValue> obj) =>
		{
			obj.Clear();
		};
	}

	/// <summary>
	/// Private constructor to enforce Alloc() call.
	/// </summary>
	private TempReversibleDictionary()
	{
	}

	/// <summary>
	/// Returns a new TempReversibleDictionary, allocating it if necessary.
	/// </summary>
	public static TempReversibleDictionary<TKey, TValue> Alloc()
	{
		return ObjectPool<TempReversibleDictionary<TKey, TValue>>.Alloc();
	}

	/// <summary>
	/// Clears this TempReversibleDictionary and then marks it for later reuse.
	/// </summary>
	public void Dispose()
	{
		ObjectPool<TempReversibleDictionary<TKey, TValue>>.Recycle(this);
	}
}
