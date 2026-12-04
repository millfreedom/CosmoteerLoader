using System;
using System.Collections;
using System.Collections.Generic;

namespace Halfling.Pooling;

/// <summary>
/// A Queue that is used only for short durations and then recycled for reuse later.
/// Call TempQueue.Alloc() to get a temporary Queue, and then call Dispose() to free it
/// for later reuse.
/// </summary>
public class TempQueue<T> : Queue<T>, IDisposable, ICollection<T>, IEnumerable<T>, IEnumerable
{
	bool ICollection<T>.IsReadOnly => false;

	/// <summary>
	/// Initializes the ObjectPool.
	/// </summary>
	static TempQueue()
	{
		ObjectPool<TempQueue<T>>.Allocator = () => new TempQueue<T>();
		ObjectPool<TempQueue<T>>.Deinitializer = (TempQueue<T> obj) =>
		{
			obj.Clear();
		};
	}

	/// <summary>
	/// Private constructor to enforce Alloc() call.
	/// </summary>
	private TempQueue()
	{
	}

	/// <summary>
	/// Returns a new TempQueue, allocating it if necessary.
	/// </summary>
	public static TempQueue<T> Alloc()
	{
		return ObjectPool<TempQueue<T>>.Alloc();
	}

	/// <summary>
	/// Clears this TempQueue and then marks it for later reuse.
	/// </summary>
	public void Dispose()
	{
		ObjectPool<TempQueue<T>>.Recycle(this);
	}

	void ICollection<T>.Add(T item)
	{
		Enqueue(item);
	}

	bool ICollection<T>.Remove(T item)
	{
		throw new NotSupportedException();
	}

	void ICollection<T>.Clear()
	{
		Clear();
	}

	bool ICollection<T>.Contains(T item)
	{
		return Contains(item);
	}

	void ICollection<T>.CopyTo(T[] array, int arrayIndex)
	{
		CopyTo(array, arrayIndex);
	}
}
