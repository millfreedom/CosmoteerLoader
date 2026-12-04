using System;
using System.Collections.Generic;

namespace Halfling.Collections;

/// <summary>
/// Contains extension methods for arrays.
/// </summary>
public static class ExtensionsArray
{
	/// <summary>
	/// Returns an enumerable that allows enumeration of elements in this array in reverse order.
	/// </summary>
	public static IEnumerable<T> Backwards<T>(this T[] array)
	{
		if (array == null)
		{
			throw new ArgumentNullException("array");
		}
		for (int i = array.Length - 1; i >= 0; i--)
		{
			yield return array[i];
		}
	}

	/// <summary>
	/// Returns whether the values specified arrays are equal and in the same order.
	/// </summary>
	public static bool SequenceEqual<T>(this T[] array1, T[] array2)
	{
		if (array1 == null)
		{
			throw new ArgumentNullException("array1");
		}
		if (array2 == null)
		{
			throw new ArgumentNullException("array2");
		}
		if (array1.Length != array2.Length)
		{
			return false;
		}
		for (int i = 0; i < array1.Length; i++)
		{
			if (!object.Equals(array1[i], array2[i]))
			{
				return false;
			}
		}
		return true;
	}
}
