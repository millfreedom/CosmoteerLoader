using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Halfling.Collections;

/// <summary>
/// Contains extension methods for Dictionary.
/// </summary>
public static class ExtensionsDictionary
{
	/// <summary>
	/// Returns an arbitrary item from this Dictionary without causing any boxing or other allocations.
	/// Will throw an exception is this Dictionary is empty.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static KeyValuePair<TKey, TValue> GetAnyItem<TKey, TValue>(this Dictionary<TKey, TValue> dict) where TKey : notnull
	{
		if (dict == null)
		{
			throw new ArgumentNullException("dict");
		}
		using Dictionary<TKey, TValue>.Enumerator enumerator = dict.GetEnumerator();
		if (!enumerator.MoveNext())
		{
			throw new InvalidOperationException("Dictionary is empty.");
		}
		return enumerator.Current;
	}

	/// <summary>
	/// Returns an arbitrary item from this Dictionary without causing any boxing or other allocations.
	/// Will throw an exception is this Dictionary is empty.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static TKey GetAnyItem<TKey, TValue>(this Dictionary<TKey, TValue>.KeyCollection dict) where TKey : notnull
	{
		if (dict == null)
		{
			throw new ArgumentNullException("dict");
		}
		using Dictionary<TKey, TValue>.KeyCollection.Enumerator enumerator = dict.GetEnumerator();
		if (!enumerator.MoveNext())
		{
			throw new InvalidOperationException("Dictionary is empty.");
		}
		return enumerator.Current;
	}

	/// <summary>
	/// Returns an arbitrary item from this Dictionary without causing any boxing or other allocations.
	/// Will throw an exception is this Dictionary is empty.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static TValue GetAnyItem<TKey, TValue>(this Dictionary<TKey, TValue>.ValueCollection dict) where TKey : notnull
	{
		if (dict == null)
		{
			throw new ArgumentNullException("dict");
		}
		using Dictionary<TKey, TValue>.ValueCollection.Enumerator enumerator = dict.GetEnumerator();
		if (!enumerator.MoveNext())
		{
			throw new InvalidOperationException("Dictionary is empty.");
		}
		return enumerator.Current;
	}

	/// <summary>
	/// Returns whether this Dictionary contains the specified matching key and value pair.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool Contains<TKey, TValue>(this Dictionary<TKey, TValue> dict, TKey key, TValue value) where TKey : notnull where TValue : IEquatable<TValue>
	{
		if (dict == null)
		{
			throw new ArgumentNullException("dict");
		}
		if (dict.TryGetValue(key, out TValue found))
		{
			return found.Equals(value);
		}
		return false;
	}
}
