using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Halfling.Collections;

/// <summary>
/// Contains extension methods for the IEnumerable interface.
/// </summary>
public static class ExtensionsIEnumerable
{
	/// <summary>
	/// Returns whether the sequence is empty.
	/// </summary>
	public static bool None<T>(this IEnumerable<T> enumerable)
	{
		if (enumerable == null)
		{
			throw new ArgumentNullException("enumerable");
		}
		return !enumerable.GetEnumerator().MoveNext();
	}

	/// <summary>
	/// Returns whether the sequence has no elements that match the specified predicate.
	/// </summary>
	public static bool None<T>(this IEnumerable<T> enumerable, Func<T, bool> predicate)
	{
		if (enumerable == null)
		{
			throw new ArgumentNullException("enumerable");
		}
		if (predicate == null)
		{
			throw new ArgumentNullException("predicate");
		}
		return !enumerable.Any(predicate);
	}

	/// <summary>
	/// Returns whether the sequence has exactly one element.
	/// </summary>
	public static bool One<T>(this IEnumerable<T> enumerable)
	{
		if (enumerable == null)
		{
			throw new ArgumentNullException("enumerable");
		}
		bool found = false;
		foreach (T _ in enumerable)
		{
			if (!found)
			{
				found = true;
				continue;
			}
			return false;
		}
		return found;
	}

	/// <summary>
	/// Returns whether the sequence has exactly one element that matches the specified predicate.
	/// </summary>
	public static bool One<T>(this IEnumerable<T> enumerable, Func<T, bool> predicate)
	{
		if (enumerable == null)
		{
			throw new ArgumentNullException("enumerable");
		}
		if (predicate == null)
		{
			throw new ArgumentNullException("predicate");
		}
		bool found = false;
		foreach (T obj in enumerable)
		{
			if (predicate(obj))
			{
				if (found)
				{
					return false;
				}
				found = true;
			}
		}
		return found;
	}

	/// <summary>
	/// Returns whether the one element in the sequence if it has exactly one element; otherwise returns the default value.
	/// </summary>
	public static T? SoloOrDefault<T>(this IEnumerable<T> enumerable)
	{
		if (enumerable == null)
		{
			throw new ArgumentNullException("enumerable");
		}
		bool found = false;
		T ret = default;
		foreach (T obj in enumerable)
		{
			if (!found)
			{
				found = true;
				ret = obj;
				continue;
			}
			return default;
		}
		return ret;
	}

	/// <summary>
	/// Returns whether the one element in the sequence if it has exactly one element; otherwise returns the default value.
	/// </summary>
	public static T SoloOrDefault<T>(this IEnumerable<T> enumerable, T defaultValue)
	{
		if (enumerable == null)
		{
			throw new ArgumentNullException("enumerable");
		}
		bool found = false;
		T ret = defaultValue;
		foreach (T obj in enumerable)
		{
			if (!found)
			{
				found = true;
				ret = obj;
				continue;
			}
			return defaultValue;
		}
		return ret;
	}

	/// <summary>
	/// Returns whether the one element in the sequence if it has exactly one element that matches the specified predicate; otherwise returns the default value.
	/// </summary>
	public static T? SoloOrDefault<T>(this IEnumerable<T> enumerable, Func<T, bool> predicate)
	{
		if (enumerable == null)
		{
			throw new ArgumentNullException("enumerable");
		}
		if (predicate == null)
		{
			throw new ArgumentNullException("predicate");
		}
		bool found = false;
		T ret = default;
		foreach (T obj in enumerable)
		{
			if (predicate(obj))
			{
				if (found)
				{
					return default;
				}
				found = true;
				ret = obj;
			}
		}
		return ret;
	}

	/// <summary>
	/// Returns whether the one element in the sequence if it has exactly one element that matches the specified predicate; otherwise returns the default value.
	/// </summary>
	public static T SoloOrDefault<T>(this IEnumerable<T> enumerable, Func<T, bool> predicate, T defaultValue)
	{
		if (enumerable == null)
		{
			throw new ArgumentNullException("enumerable");
		}
		if (predicate == null)
		{
			throw new ArgumentNullException("predicate");
		}
		bool found = false;
		T ret = defaultValue;
		foreach (T obj in enumerable)
		{
			if (predicate(obj))
			{
				if (found)
				{
					return defaultValue;
				}
				found = true;
				ret = obj;
			}
		}
		return ret;
	}

	/// <summary>
	/// Returns a hash code computed from the sequence of elements.
	/// </summary>
	public static int GetSequenceHashCode(this IEnumerable enumerable)
	{
		if (enumerable == null)
		{
			throw new ArgumentNullException("enumerable");
		}
		int hash = 17;
		foreach (object item in enumerable)
		{
			int objHash = item?.GetHashCode() ?? 0;
			hash = hash * 23 + objHash;
		}
		return hash;
	}

	/// <summary>
	/// Returns whether the specified enumerables contain the same elements, regardless of order.
	/// </summary>
	/// <remarks>
	/// This method runs in N+M time (where N and M are the lengths of the enumerables),
	/// but allocates N+M memory space.
	/// </remarks>
	public static bool UnorderedEqual<T>(this IEnumerable<T> first, IEnumerable<T> second, IEqualityComparer<T>? comparer = null) where T : notnull
	{
		if (first == null)
		{
			throw new ArgumentNullException("first");
		}
		if (second == null)
		{
			throw new ArgumentNullException("second");
		}
		Dictionary<T, int> counts = new Dictionary<T, int>(comparer ?? EqualityComparer<T>.Default);
		foreach (T obj in first)
		{
			if (counts.TryGetValue(obj, out var count))
			{
				counts[obj] = count + 1;
			}
			else
			{
				counts.Add(obj, 1);
			}
		}
		foreach (T obj2 in second)
		{
			if (counts.TryGetValue(obj2, out var count2))
			{
				counts[obj2] = count2 - 1;
				continue;
			}
			return false;
		}
		return counts.Values.All((int num) => num == 0);
	}
}
