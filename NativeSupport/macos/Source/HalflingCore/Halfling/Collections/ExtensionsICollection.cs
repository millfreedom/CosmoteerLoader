using System;
using System.Collections.Generic;

namespace Halfling.Collections;

/// <summary>
/// Contains extension methods for the ICollection interface.
/// </summary>
public static class ExtensionsICollection
{
	/// <summary>
	/// Adds the specified range of items to the collection.
	/// </summary>
	public static void AddRange<T>(this ICollection<T> collection, IEnumerable<T> items)
	{
		if (collection == null)
		{
			throw new ArgumentNullException("collection");
		}
		if (items == null)
		{
			throw new ArgumentNullException("items");
		}
		foreach (T item in items)
		{
			collection.Add(item);
		}
	}

	/// <summary>
	/// Creates an array of the correct size and copies all the items in the collection into the array.
	/// </summary>
	public static T[] ToArray<T>(this ICollection<T> collection)
	{
		if (collection == null)
		{
			throw new ArgumentNullException("collection");
		}
		T[] ret = new T[collection.Count];
		collection.CopyTo(ret, 0);
		return ret;
	}
}
