using System;
using System.Collections;
using System.Collections.Generic;

namespace Halfling.Pooling;

/// <summary>
/// A Stack that is used only for short durations and then recycled for reuse later.
/// Call TempStack.Alloc() to get a temporary Stack, and then call Dispose() to free it
/// for later reuse.
/// </summary>
public class TempStack<T> : Stack<T>, IDisposable, ICollection<T>, IEnumerable<T>, IEnumerable
{
	bool ICollection<T>.IsReadOnly => false;

	/// <summary>
	/// Initializes the ObjectPool.
	/// </summary>
	static TempStack()
	{
		ObjectPool<TempStack<T>>.Allocator = () => new TempStack<T>();
		ObjectPool<TempStack<T>>.Deinitializer = (TempStack<T> obj) =>
		{
			obj.Clear();
		};
	}

	/// <summary>
	/// Private constructor to enforce Alloc() call.
	/// </summary>
	private TempStack()
	{
	}

	/// <summary>
	/// Returns a new TempStack, allocating it if necessary.
	/// </summary>
	public static TempStack<T> Alloc()
	{
		return ObjectPool<TempStack<T>>.Alloc();
	}

	/// <summary>
	/// Clears this TempStack and then marks it for later reuse.
	/// </summary>
	public void Dispose()
	{
		ObjectPool<TempStack<T>>.Recycle(this);
	}

	void ICollection<T>.Add(T item)
	{
		Push(item);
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
