using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Halfling.Collections;

/// <summary>
/// Contains extension methods for HashSet.
/// </summary>
public static class ExtensionsHashSet
{
	/// <summary>
	/// Returns an arbitrary item from this HashSet without causing any boxing or other allocations.
	/// Will throw an exception is this HashSet is empty.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static T GetAnyItem<T>(this HashSet<T> hashSet)
	{
		if (hashSet == null)
		{
			throw new ArgumentNullException("hashSet");
		}
		using HashSet<T>.Enumerator enumerator = hashSet.GetEnumerator();
		if (!enumerator.MoveNext())
		{
			throw new InvalidOperationException("HashSet is empty.");
		}
		return enumerator.Current;
	}

	/// <summary>
	/// Adds the specified collection of items to this HashSet.
	/// </summary>
	/// <returns>The number of items that didn't already exist in this HashSet and thus were added.</returns>
	public static int AddRange<T>(this HashSet<T> hashSet, IEnumerable<T> items)
	{
		if (hashSet == null)
		{
			throw new ArgumentNullException("hashSet");
		}
		if (items == null)
		{
			throw new ArgumentNullException("items");
		}
		int ret = 0;
		foreach (T item in items)
		{
			if (hashSet.Add(item))
			{
				ret++;
			}
		}
		return ret;
	}

	/// <summary>
	/// Removes the specified collection of items from this HashSet.
	/// </summary>
	/// <returns>the number of items that existed in this HashSet and thus were removed.</returns>
	public static int RemoveRange<T>(this HashSet<T> hashSet, IEnumerable<T> items)
	{
		int ret = 0;
		foreach (T item in items)
		{
			if (hashSet.Remove(item))
			{
				ret++;
			}
		}
		return ret;
	}
}
