using System;
using System.Collections.Generic;

namespace Halfling.Pooling;

/// <summary>
/// Contains an array that is only used for short durations and then recycled for reuse later.
/// Call TempArray.Alloc() to get a temporary array, and then call Dispose() to free it for later reuse.
/// Use the Array property to access the array itself.
/// </summary>
public class TempArray<T> : IDisposable
{
	private static readonly Dictionary<int, Stack<TempArray<T>>> s_exactPools = new Dictionary<int, Stack<TempArray<T>>>();

	private static readonly Stack<TempArray<T>> s_minPools = new Stack<TempArray<T>>();

	private T[] _array;

	private readonly bool _isExact;

	/// <summary>
	/// Gets the actual array wrapped by this TempArray.
	/// </summary>
	public T[] Array => _array;

	/// <summary>
	/// Creates a new TempArray whose internal array is the specified length.
	/// </summary>
	private TempArray(int length, bool isExact)
	{
		_array = new T[length];
		_isExact = isExact;
	}

	/// <summary>
	/// Returns a new temporary array of exactly the specified length, allocating it if necessary
	/// </summary>
	public static TempArray<T> AllocExact(int length, out T[] array)
	{
		Stack<TempArray<T>> stack;
		lock (s_exactPools)
		{
			if (!s_exactPools.TryGetValue(length, out stack))
			{
				s_exactPools.Add(length, stack = new Stack<TempArray<T>>());
			}
		}
		lock (stack)
		{
			if (stack.Count > 0)
			{
				TempArray<T> ret = stack.Pop();
				array = ret._array;
				return ret;
			}
		}
		TempArray<T> ret2 = new TempArray<T>(length, isExact: true);
		array = ret2._array;
		return ret2;
	}

	/// <summary>
	/// Returns a new temporary array of exactly the specified length, allocating it if necessary.
	/// The length and contents of the returned array will be copied from the specified range of the specified array.
	/// </summary>
	public static TempArray<T> AllocExact(T[] copyFrom, int copyFromStartIndex, int length, out T[] array)
	{
		if (copyFrom == null)
		{
			throw new ArgumentNullException("copyFrom");
		}
		TempArray<T> ret = AllocExact(length, out array);
		System.Array.Copy(copyFrom, copyFromStartIndex, ret.Array, 0, length);
		return ret;
	}

	/// <summary>
	/// Returns a new temporary array of exactly the length of the copied array, allocating it if necessary.
	/// The length and contents of the returned array will match that of the specified array.
	/// </summary>
	public static TempArray<T> AllocExact(T[] copyFrom, out T[] array)
	{
		if (copyFrom == null)
		{
			throw new ArgumentNullException("copyFrom");
		}
		TempArray<T> ret = AllocExact(copyFrom.Length, out array);
		copyFrom.CopyTo(ret.Array, 0);
		return ret;
	}

	/// <summary>
	/// Returns a new temporary array of exactly the specified length, allocating it if necessary
	/// </summary>
	public static TempArray<T> AllocExact(int length)
	{
		T[] array;
		return AllocExact(length, out array);
	}

	/// <summary>
	/// Returns a new temporary array of exactly the specified length, allocating it if necessary.
	/// The length and contents of the returned array will be copied from the specified range of the specified array.
	/// </summary>
	public static TempArray<T> AllocExact(T[] copyFrom, int copyFromStartIndex, int length)
	{
		T[] array;
		return AllocExact(copyFrom, copyFromStartIndex, length, out array);
	}

	/// <summary>
	/// Returns a new temporary array of exactly the length of the copied array, allocating it if necessary.
	/// The length and contents of the returned array will match that of the specified array.
	/// </summary>
	public static TempArray<T> AllocExact(T[] copyFrom)
	{
		T[] array;
		return AllocExact(copyFrom, out array);
	}

	/// <summary>
	/// Returns a new temporary array of at least the specified length, allocating it if necessary
	/// </summary>
	public static TempArray<T> AllocMin(int length, out T[] array)
	{
		TempArray<T> ret = null;
		lock (s_minPools)
		{
			if (s_minPools.Count > 0)
			{
				ret = s_minPools.Pop();
			}
		}
		if (ret == null)
		{
			ret = new TempArray<T>(length, isExact: false);
		}
		else
		{
			Util.EnsureCapacity(ref ret._array, length, keepData: false, 2f);
		}
		array = ret._array;
		return ret;
	}

	/// <summary>
	/// Returns a new temporary array of at least the specified length, allocating it if necessary.
	/// The contents of the returned array will be copied from the specified range of the specified array.
	/// </summary>
	public static TempArray<T> AllocMin(T[] copyFrom, int copyFromStartIndex, int length, out T[] array)
	{
		if (copyFrom == null)
		{
			throw new ArgumentNullException("copyFrom");
		}
		TempArray<T> ret = AllocMin(length, out array);
		System.Array.Copy(copyFrom, copyFromStartIndex, ret.Array, 0, length);
		return ret;
	}

	/// <summary>
	/// Returns a new temporary array of at least the length of the copied array, allocating it if necessary.
	/// The contents of the returned array will match that of the specified array.
	/// </summary>
	public static TempArray<T> AllocMin(T[] copyFrom, out T[] array)
	{
		if (copyFrom == null)
		{
			throw new ArgumentNullException("copyFrom");
		}
		TempArray<T> ret = AllocMin(copyFrom.Length, out array);
		copyFrom.CopyTo(ret.Array, 0);
		return ret;
	}

	/// <summary>
	/// Returns a new temporary array of at least the specified length, allocating it if necessary
	/// </summary>
	public static TempArray<T> AllocMin(int length)
	{
		T[] array;
		return AllocMin(length, out array);
	}

	/// <summary>
	/// Returns a new temporary array of at least the specified length, allocating it if necessary.
	/// The contents of the returned array will be copied from the specified range of the specified array.
	/// </summary>
	public static TempArray<T> AllocMin(T[] copyFrom, int copyFromStartIndex, int length)
	{
		T[] array;
		return AllocMin(copyFrom, copyFromStartIndex, length, out array);
	}

	/// <summary>
	/// Returns a new temporary array of at least the length of the copied array, allocating it if necessary.
	/// The contents of the returned array will match that of the specified array.
	/// </summary>
	public static TempArray<T> AllocMin(T[] copyFrom)
	{
		T[] array;
		return AllocMin(copyFrom, out array);
	}

	/// <summary>
	/// Clears the contained array and then marks it for later reuse.
	/// </summary>
	public void Dispose()
	{
		System.Array.Clear(_array, 0, _array.Length);
		if (_isExact)
		{
			Stack<TempArray<T>> stack;
			lock (s_exactPools)
			{
				if (!s_exactPools.TryGetValue(_array.Length, out stack))
				{
					s_exactPools.Add(_array.Length, stack = new Stack<TempArray<T>>());
				}
			}
			lock (stack)
			{
				stack.Push(this);
				return;
			}
		}
		lock (s_minPools)
		{
			s_minPools.Push(this);
		}
	}
}
