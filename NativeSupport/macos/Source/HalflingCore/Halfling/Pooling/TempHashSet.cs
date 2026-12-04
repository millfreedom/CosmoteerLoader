using System;
using System.Collections.Generic;
using Halfling.Collections;

namespace Halfling.Pooling;

/// <summary>
/// A HashSet that is used only for short durations and then recycled for reuse later.
/// Call HashSet.Alloc() to get a temporary HashSet, and then call Dispose() to free it
/// for later reuse.
/// </summary>
public class TempHashSet<T> : HashSet<T>, IDisposable
{
	/// <summary>
	/// Initializes the ObjectPool.
	/// </summary>
	static TempHashSet()
	{
		ObjectPool<TempHashSet<T>>.Allocator = () => new TempHashSet<T>();
		ObjectPool<TempHashSet<T>>.Deinitializer = (TempHashSet<T> obj) =>
		{
			obj.Clear();
		};
	}

	/// <summary>
	/// Private constructor to enforce Alloc() call.
	/// </summary>
	private TempHashSet()
	{
	}

	/// <summary>
	/// Returns a new TempHashSet, allocating it if necessary.
	/// </summary>
	public static TempHashSet<T> Alloc()
	{
		return ObjectPool<TempHashSet<T>>.Alloc();
	}

	/// <summary>
	/// Returns a new TempHashSet, allocating it if necessary and copying its initial elements from the specified collection.
	/// </summary>
	public static TempHashSet<T> Alloc(IEnumerable<T> copyFrom)
	{
		if (copyFrom == null)
		{
			throw new ArgumentNullException("copyFrom");
		}
		TempHashSet<T> ret = Alloc();
		ret.AddRange(copyFrom);
		return ret;
	}

	/// <summary>
	/// Clears this HashSet and then marks it for later reuse.
	/// </summary>
	public void Dispose()
	{
		ObjectPool<TempHashSet<T>>.Recycle(this);
	}
}
