using System;
using System.Collections.Generic;
using Halfling.Collections;

namespace Halfling.Pooling;

/// <summary>
/// A MinQueue that is used only for short durations and then reycled for reuse later.
/// Call TempMinQueue.Alloc() to get a temporary MinQueue, and then call Dispose() to free it
/// for later reuse.
/// </summary>
public class TempMinQueue<T> : MinQueue<T>, IDisposable
{
	/// <summary>
	/// Initializes the ObjectPool
	/// </summary>
	static TempMinQueue()
	{
		ObjectPool<TempMinQueue<T>>.Allocator = () => new TempMinQueue<T>();
		ObjectPool<TempMinQueue<T>>.Deinitializer = (TempMinQueue<T> obj) =>
		{
			obj.Comparer = Comparer<T>.Default;
			obj.Clear();
		};
	}

	/// <summary>
	/// Private constructor to enforce Alloc() call.
	/// </summary>
	private TempMinQueue()
	{
	}

	/// <summary>
	/// Returns a new TempMinQueue, allocating it if necessary.
	/// </summary>
	public static TempMinQueue<T> Alloc()
	{
		return ObjectPool<TempMinQueue<T>>.Alloc();
	}

	/// <summary>
	/// Returns a new TempMinQueue that uses the specified IComparer to compare values.
	/// </summary>
	public static TempMinQueue<T> Alloc(IComparer<T> comparer)
	{
		if (comparer == null)
		{
			throw new ArgumentNullException("comparer");
		}
		TempMinQueue<T> ret = Alloc();
		ret.Comparer = comparer;
		return ret;
	}

	/// <summary>
	/// Clears this TempMinQueue and then marks it for later reuse.
	/// </summary>
	public void Dispose()
	{
		ObjectPool<TempMinQueue<T>>.Recycle(this);
	}
}
