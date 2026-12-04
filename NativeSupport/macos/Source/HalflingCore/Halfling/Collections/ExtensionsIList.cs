using System;
using System.Collections.Generic;

namespace Halfling.Collections;

/// <summary>
/// Contains extension methods for the IList interface.
/// </summary>
public static class ExtensionsIList
{
	/// <summary>
	/// Inserts the specified items at the specified index.
	/// </summary>
	public static void InsertRange<T>(this IList<T> list, int index, IEnumerable<T> items)
	{
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		if (items == null)
		{
			throw new ArgumentNullException("items");
		}
		foreach (T item in items)
		{
			list.Insert(index++, item);
		}
	}

	/// <summary>
	/// Copies all the items in the list, in order, to <paramref name="array" />,
	/// starting at index 0.
	/// </summary>
	/// <param name="array">The array to copy to. This array must have a size
	/// that is greater than or equal to Count.</param>
	public static void CopyTo<T>(this IList<T> list, T[] array)
	{
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		list.CopyTo(array, 0);
	}

	/// <summary>
	/// Copies a range of elements from the list to <paramref name="array" />,
	/// starting at <paramref name="arrayIndex" />.
	/// </summary>
	/// <param name="index">The starting index in the source list of the range to copy.</param>
	/// <param name="array">The array to copy to. This array must have a size
	/// that is greater than or equal to count + arrayIndex.</param>
	/// <param name="arrayIndex">The starting index in <paramref name="array" />
	/// to copy to.</param>
	/// <param name="count">The number of items to copy.</param>
	public static void CopyTo<T>(this IList<T> list, int index, T[] array, int arrayIndex, int count)
	{
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		list.Range(index, count).CopyTo(array, arrayIndex);
	}

	/// <summary>
	/// Copies the elements of this list to a new array.
	/// </summary>
	public static T[] ToArray<T>(this IList<T> list)
	{
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		T[] ret = new T[list.Count];
		list.CopyTo(ret, 0);
		return ret;
	}

	/// <summary>
	/// Returns an enumerable that allows enumeration of elements in this list in reverse order.
	/// </summary>
	public static IEnumerable<T> Backwards<T>(this IList<T> list)
	{
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		for (int i = list.Count - 1; i >= 0; i--)
		{
			yield return list[i];
		}
	}

	/// <summary>
	/// Finds the index of the first item, in the range of items extending from <paramref name="index" /> to the end, that satisfies the condition
	/// defined by <paramref name="predicate" />. If no item matches the condition, -1 is returned.
	/// </summary>
	/// <param name="predicate">A delegate that defined the condition to check for.</param>
	/// <param name="index">The starting index of the range to check.</param>
	/// <returns>The index of the first item in the given range that satisfies the condition <paramref name="predicate" />. If no item satisfies that
	/// condition, -1 is returned.</returns>
	public static int FindIndex<T>(this IList<T> list, int index, Predicate<T> predicate)
	{
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		int foundIndex = list.Range(index, list.Count - index).FindIndex(predicate);
		if (foundIndex < 0)
		{
			return -1;
		}
		return foundIndex + index;
	}

	/// <summary>
	/// Finds the index of the first item, in the range of <paramref name="count" /> items starting from <paramref name="index" />, that satisfies the condition
	/// defined by <paramref name="predicate" />. If no item matches the condition, -1 is returned.
	/// </summary>
	/// <param name="predicate">A delegate that defined the condition to check for.</param>
	/// <param name="index">The starting index of the range to check.</param>
	/// <param name="count">The number of items in range to check.</param>
	/// <returns>The index of the first item in the given range that satisfies the condition <paramref name="predicate" />. If no item satisfies that
	/// condition, -1 is returned.</returns>
	public static int FindIndex<T>(this IList<T> list, int index, int count, Predicate<T> predicate)
	{
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		int foundIndex = list.Range(index, count).FindIndex(predicate);
		if (foundIndex < 0)
		{
			return -1;
		}
		return foundIndex + index;
	}

	/// <summary>
	/// Finds the index of the last item, in the range of items extending from the beginning
	/// of the list to <paramref name="index" />, that satisfies the condition
	/// defined by <paramref name="predicate" />. If no item matches the condition, -1 is returned.
	/// </summary>
	/// <param name="predicate">A delegate that defined the condition to check for.</param>
	/// <param name="index">The ending index of the range to check.</param>
	/// <returns>The index of the last item in the given range that satisfies the condition <paramref name="predicate" />. If no item satisfies that
	/// condition, -1 is returned.</returns>
	public static int FindLastIndex<T>(this IList<T> list, int index, Predicate<T> predicate)
	{
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		return list.Range(0, index + 1).FindLastIndex(predicate);
	}

	/// <summary>
	/// Finds the index of the last item, in the range of <paramref name="count" /> items ending at <paramref name="index" />, that satisfies the condition
	/// defined by <paramref name="predicate" />. If no item matches the condition, -1 is returned.
	/// </summary>
	/// <param name="predicate">A delegate that defined the condition to check for.</param>
	/// <param name="index">The ending index of the range to check.</param>
	/// <param name="count">The number of items in range to check.</param>
	/// <returns>The index of the last item in the given range that satisfies the condition <paramref name="predicate" />. If no item satisfies that
	/// condition, -1 is returned.</returns>
	public static int FindLastIndex<T>(this IList<T> list, int index, int count, Predicate<T> predicate)
	{
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		int foundIndex = list.Range(index - count + 1, count).FindLastIndex(predicate);
		if (foundIndex >= 0)
		{
			return foundIndex + index - count + 1;
		}
		return -1;
	}

	/// <summary>
	/// Finds the index of the first item, in the range of items extending from <paramref name="index" /> to the end,
	/// that is equal to <paramref name="item" />.
	/// </summary>
	/// <remarks>The default implementation of equality for type T is used in the search. This is the
	/// equality defined by IComparable&lt;T&gt; or object.Equals.</remarks>
	/// <param name="item">The item to search fror.</param>
	/// <param name="index">The starting index of the range to check.</param>
	/// <returns>The index of the first item in the given range that that is equal to <paramref name="item" />.  If no item is equal
	/// to <paramref name="item" />, -1 is returned.</returns>
	public static int IndexOf<T>(this IList<T> list, T item, int index)
	{
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		int foundIndex = list.Range(index, list.Count - index).IndexOf(item);
		if (foundIndex >= 0)
		{
			return foundIndex + index;
		}
		return -1;
	}

	/// <summary>
	/// Finds the index of the first item, in the range of <paramref name="count" /> items starting from <paramref name="index" />,
	/// that is equal to <paramref name="item" />.
	/// </summary>
	/// <remarks>The default implementation of equality for type T is used in the search. This is the
	/// equality defined by IComparable&lt;T&gt; or object.Equals.</remarks>
	/// <param name="item">The item to search fror.</param>
	/// <param name="index">The starting index of the range to check.</param>
	/// <param name="count">The number of items in range to check.</param>
	/// <returns>The index of the first item in the given range that that is equal to <paramref name="item" />.  If no item is equal
	/// to <paramref name="item" />, -1 is returned.</returns>
	public static int IndexOf<T>(this IList<T> list, T item, int index, int count)
	{
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		int foundIndex = list.Range(index, count).IndexOf(item);
		if (foundIndex >= 0)
		{
			return foundIndex + index;
		}
		return -1;
	}

	/// <summary>
	/// Finds the index of the last item, in the range of items extending from the beginning
	/// of the list to <paramref name="index" />, that is equal to <paramref name="item" />.
	/// </summary>
	/// <remarks>The default implementation of equality for type T is used in the search. This is the
	/// equality defined by IComparable&lt;T&gt; or object.Equals.</remarks>
	/// <param name="item">The item to search fror.</param>
	/// <param name="index">The ending index of the range to check.</param>
	/// <returns>The index of the last item in the given range that that is equal to <paramref name="item" />.  If no item is equal
	/// to <paramref name="item" />, -1 is returned.</returns>
	public static int LastIndexOf<T>(this IList<T> list, T item, int index)
	{
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		return list.Range(0, index + 1).LastIndexOf(item);
	}

	/// <summary>
	/// Finds the index of the last item, in the range of <paramref name="count" /> items ending at <paramref name="index" />,
	/// that is equal to <paramref name="item" />.
	/// </summary>
	/// <remarks>The default implementation of equality for type T is used in the search. This is the
	/// equality defined by IComparable&lt;T&gt; or object.Equals.</remarks>
	/// <param name="item">The item to search for.</param>
	/// <param name="index">The ending index of the range to check.</param>
	/// <param name="count">The number of items in range to check.</param>
	/// <returns>The index of the last item in the given range that that is equal to <paramref name="item" />.  If no item is equal
	/// to <paramref name="item" />, -1 is returned.</returns>
	public static int LastIndexOf<T>(this IList<T> list, T item, int index, int count)
	{
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		int foundIndex = list.Range(index - count + 1, count).LastIndexOf(item);
		if (foundIndex >= 0)
		{
			return foundIndex + index - count + 1;
		}
		return -1;
	}

	/// <summary>
	/// Returns whether the values of the specified lists are equal and in the same order.
	/// </summary>
	public static bool SequenceEqual<T>(this IList<T> list1, IList<T> list2)
	{
		if (list1 == null)
		{
			throw new ArgumentNullException("list1");
		}
		if (list2 == null)
		{
			throw new ArgumentNullException("list2");
		}
		if (list1.Count != list2.Count)
		{
			return false;
		}
		for (int i = 0; i < list1.Count; i++)
		{
			if (!object.Equals(list1[i], list2[i]))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Returns the first item in this list.
	/// </summary>
	public static T First<T>(this IList<T> list)
	{
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		return list[0];
	}

	/// <summary>
	/// Returns the last item in this list.
	/// </summary>
	public static T Last<T>(this IList<T> list)
	{
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		return list[list.Count - 1];
	}

	/// <summary>
	/// Removes the first item in this list.
	/// </summary>
	public static void RemoveFirst<T>(this IList<T> list)
	{
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		list.RemoveAt(0);
	}

	/// <summary>
	/// Removes the last item in this list.
	/// </summary>
	public static void RemoveLast<T>(this IList<T> list)
	{
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		list.RemoveAt(list.Count - 1);
	}

	/// <summary>
	/// Removes the item at index <paramref name="removeAt" /> by first swapping it with the last item.
	/// </summary>
	public static void RemoveAtSwap<T>(this IList<T> list, int removeAt)
	{
		int lastIndex = list.Count - 1;
		if (removeAt == lastIndex)
		{
			list.RemoveAt(lastIndex);
			return;
		}
		list[removeAt] = list[lastIndex];
		list.RemoveAt(lastIndex);
	}

	/// <summary>
	/// Performs a stable sort of this list using the default comparer.
	/// </summary>
	public static void StableSort<T>(this IList<T> list)
	{
		list.StableSort(0, list.Count, Comparer<T>.Default);
	}

	/// <summary>
	/// Performs a stable sort of this list using the specified comparer.
	/// </summary>
	public static void StableSort<T>(this IList<T> list, IComparer<T> comparer)
	{
		list.StableSort(0, list.Count, comparer);
	}

	/// <summary>
	/// Performs a stable sort of this list using the specified comparison.
	/// </summary>
	public static void StableSort<T>(this IList<T> list, Comparison<T> comparison)
	{
		list.StableSort(0, list.Count, Comparer<T>.Create(comparison));
	}

	/// <summary>
	/// Performs a stable sort of this list using the specified comparer.
	/// </summary>
	public static void StableSort<T>(this IList<T> list, int index, int count, IComparer<T> comparer)
	{
		if (comparer == null)
		{
			throw new ArgumentNullException("comparer");
		}
		if (index < 0 || index + count > list.Count)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		if (count < 0)
		{
			throw new ArgumentOutOfRangeException("count");
		}
		int right = index + count - 1;
		_StableMergeSort(list, index, right, comparer);
		static void _Merge(IList<T> list2, int left, int mid, int num, IComparer<T> comparer2)
		{
			int n1 = mid - left + 1;
			int n2 = num - mid;
			List<T> leftList = new List<T>();
			List<T> rightList = new List<T>();
			for (int i = 0; i < n1; i++)
			{
				leftList.Add(list2[left + i]);
			}
			for (int j = 0; j < n2; j++)
			{
				rightList.Add(list2[mid + 1 + j]);
			}
			int iLeft = 0;
			int iRight = 0;
			int k = left;
			while (iLeft < n1 && iRight < n2)
			{
				if (comparer2.Compare(leftList[iLeft], rightList[iRight]) <= 0)
				{
					list2[k] = leftList[iLeft];
					iLeft++;
				}
				else
				{
					list2[k] = rightList[iRight];
					iRight++;
				}
				k++;
			}
			while (iLeft < n1)
			{
				list2[k] = leftList[iLeft];
				iLeft++;
				k++;
			}
			while (iRight < n2)
			{
				list2[k] = rightList[iRight];
				iRight++;
				k++;
			}
		}
		static void _StableMergeSort(IList<T> list2, int left, int num, IComparer<T> comparer2)
		{
			if (left < num)
			{
				int mid = (left + num) / 2;
				_StableMergeSort(list2, left, mid, comparer2);
				_StableMergeSort(list2, mid + 1, num, comparer2);
				_Merge(list2, left, mid, num, comparer2);
			}
		}
	}
}
