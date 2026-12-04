using System;
using System.Collections.Generic;

namespace Halfling.Pooling;

/// <summary>
/// A List that is used only for short durations and then recycled for reuse later.
/// Call TempList.Alloc() to get a temporary List, and then call Dispose() to free it
/// for later reuse.
/// </summary>
public class TempList<T> : List<T>, IDisposable
{
	/// <summary>
	/// Initializes the ObjectPool.
	/// </summary>
	static TempList()
	{
		ObjectPool<TempList<T>>.Allocator = () => new TempList<T>();
		ObjectPool<TempList<T>>.Deinitializer = (TempList<T> obj) =>
		{
			obj.Clear();
		};
	}

	/// <summary>
	/// Private constructor to enforce Alloc() call.
	/// </summary>
	private TempList()
	{
	}

	/// <summary>
	/// Returns a new TempList, allocating it if necessary.
	/// </summary>
	public static TempList<T> Alloc()
	{
		return ObjectPool<TempList<T>>.Alloc();
	}

	/// <summary>
	/// Returns a new TempList, allocating it if necessary and copying its contents
	/// from the specified range of the specified list.
	/// </summary>
	public static TempList<T> Alloc(IList<T> copyFrom, int copyFromStartIndex, int count)
	{
		if (copyFrom == null)
		{
			throw new ArgumentNullException("copyFrom");
		}
		TempList<T> ret = Alloc();
		ret.Capacity = Mathx.Max(count, ret.Capacity);
		for (int i = 0; i < count; i++)
		{
			ret.Add(copyFrom[i + copyFromStartIndex]);
		}
		return ret;
	}

	/// <summary>
	/// Returns a new TempList, allocating it if necessary and copying its contents
	/// from the specified list.
	/// </summary>
	public static TempList<T> Alloc(IList<T> copyFrom)
	{
		if (copyFrom == null)
		{
			throw new ArgumentNullException("copyFrom");
		}
		return Alloc(copyFrom, 0, copyFrom.Count);
	}

	/// <summary>
	/// Returns a new TempList, allocating it if necessary and copying its contents from the specified collection.
	/// </summary>
	public static TempList<T> Alloc(IEnumerable<T> copyFrom)
	{
		if (copyFrom == null)
		{
			throw new ArgumentNullException("copyFrom");
		}
		TempList<T> ret = Alloc();
		ret.AddRange(copyFrom);
		return ret;
	}

	/// <summary>
	/// Clears this TempList and then marks it for later reuse.
	/// </summary>
	public void Dispose()
	{
		ObjectPool<TempList<T>>.Recycle(this);
	}
}
