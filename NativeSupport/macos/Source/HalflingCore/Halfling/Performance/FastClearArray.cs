using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Halfling.Performance;

/// <summary>
/// This array variant uses an extra 4 bytes per element but has O(1) clear times.
/// If this array contains references to reference types, the referenced objects will *not* be garbage-collected after clearing.
/// </summary>
public class FastClearArray<T> : IEnumerable<T?>, IEnumerable, ICloneable<FastClearArray<T>>, ICloneable, IPortableHashable, IGenericSerializable, IGenericContentDeserializable
{
	/// <summary>
	/// Stores a single element in the array.
	/// </summary>
	public struct Element
	{
		public uint ClearCount;

		public T? Value;
	}

	private readonly Element[] _array;

	private uint _curClearCount;

	/// <summary>
	/// Gets the number of elements in the array.
	/// </summary>
	public int Length
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return _array.Length;
		}
	}

	/// <summary>
	/// Gets or sets the element at the specified index.
	/// </summary>
	public T? this[int index]
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			ref Element e = ref _array[index];
			if (e.ClearCount < _curClearCount)
			{
				return default;
			}
			return e.Value;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			ref Element e = ref _array[index];
			e.Value = value;
			e.ClearCount = _curClearCount;
		}
	}

	/// <summary>
	/// Gets a reference to the underlying array.
	/// This reference can be used if, for example, you need to pin it and get a pointer to the pinned memory,
	/// or you can further optimize access to the contained elements.
	/// </summary>
	public Element[] InternalArray
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return _array;
		}
	}

	/// <summary>
	/// Creates a new FastClearArray of the specified length.
	/// </summary>
	public FastClearArray(int length)
	{
		if (length < 0)
		{
			throw new ArgumentOutOfRangeException("length");
		}
		_array = new Element[length];
	}

	/// <summary>
	/// Creates a new FastClearArray by copying the data from the specified array.
	/// </summary>
	public FastClearArray(T[] copyFrom)
	{
		if (copyFrom == null)
		{
			throw new ArgumentNullException("copyFrom");
		}
		_array = new Element[copyFrom.Length];
		for (int i = 0; i < copyFrom.Length; i++)
		{
			this[i] = copyFrom[i];
		}
	}

	/// <summary>
	/// Creates a new FastClearArray by copying the data from the specified other FastClearArray.
	/// </summary>
	public FastClearArray(FastClearArray<T> copyFrom)
	{
		if (copyFrom == null)
		{
			throw new ArgumentNullException("copyFrom");
		}
		_array = new Element[copyFrom._array.Length];
		copyFrom._array.CopyTo(_array, 0);
		_curClearCount = copyFrom._curClearCount;
	}

	/// <summary>
	/// Deserializes a new FastClearArray from a GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected FastClearArray(GenericSerialReader reader, MemberInfo member, ProgressTracker? pt)
		: this(reader.Read<T[]>(ReadFlags.None, pt, member))
	{
	}

	/// <summary>
	/// Zeroes the memory in this FastClearArray.
	/// </summary>
	public void Clear()
	{
		if (_curClearCount < uint.MaxValue)
		{
			_curClearCount++;
			return;
		}
		Array.Clear(_array, 0, _array.Length);
		_curClearCount = 0u;
	}

	/// <summary>
	/// Returns an enumerator that iterates through the elements in this FastClearArray.
	/// </summary>
	public IEnumerator<T?> GetEnumerator()
	{
		for (int i = 0; i < _array.Length; i++)
		{
			yield return this[i];
		}
	}

	/// <summary>
	/// Returns an enumerator that iterates through the elements in this FastClearArray.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Copies the elements from the specified array into this array.
	/// The length of the specified array must be identical to that of this array.
	/// </summary>
	public void CopyFrom(FastClearArray<T> sourceArray)
	{
		if (sourceArray == null)
		{
			throw new ArgumentNullException("sourceArray");
		}
		if (sourceArray.Length != Length)
		{
			throw new ArgumentException("The length of the specified array must be identical to this FastClearArray.");
		}
		sourceArray._array.CopyTo(_array, 0);
	}

	/// <summary>
	/// Copies a block of data from the specified array into this array.
	/// </summary>
	public void CopyFrom(FastClearArray<T> sourceArray, int sourceIndex, int destIndex, int length)
	{
		if (sourceArray == null)
		{
			throw new ArgumentNullException("sourceArray");
		}
		if (sourceIndex == 0 && destIndex == 0 && length == Length && length == sourceArray.Length)
		{
			sourceArray._array.CopyTo(_array, 0);
			_curClearCount = sourceArray._curClearCount;
			return;
		}
		if (destIndex < 0 || destIndex + length > Length)
		{
			throw new ArgumentException("Dest coordinates are out of bounds.");
		}
		if (sourceIndex < 0 || sourceIndex + length > sourceArray.Length)
		{
			throw new ArgumentException("Source coordinates are out of bounds.");
		}
		for (int i = 0; i < length; i++)
		{
			this[i + destIndex] = sourceArray[i + sourceIndex];
		}
	}

	/// <summary>
	/// Copies the elements from the specified array into this array.
	/// The length of the specified array must be identical to that of this array.
	/// </summary>
	public void CopyFrom(T?[] sourceArray)
	{
		if (sourceArray == null)
		{
			throw new ArgumentNullException("sourceArray");
		}
		if (sourceArray.Length != Length)
		{
			throw new ArgumentException("The length of the specified array must be identical to this FastClearArray.");
		}
		for (int i = 0; i < Length; i++)
		{
			this[i] = sourceArray[i];
		}
	}

	/// <summary>
	/// Copies a block of data from the specified array into this array.
	/// </summary>
	public void CopyFrom(T?[] sourceArray, int sourceIndex, int destIndex, int length)
	{
		if (sourceArray == null)
		{
			throw new ArgumentNullException("sourceArray");
		}
		if (destIndex < 0 || destIndex + length > Length)
		{
			throw new ArgumentException("Dest coordinates are out of bounds.");
		}
		if (sourceIndex < 0 || sourceIndex + length > sourceArray.Length)
		{
			throw new ArgumentException("Source coordinates are out of bounds.");
		}
		for (int i = 0; i < length; i++)
		{
			this[i + destIndex] = sourceArray[i + sourceIndex];
		}
	}

	/// <summary>
	/// Copies the elements from this array into the specified array.
	/// The length of the specified array must be identical to that of this array.
	/// </summary>
	public void CopyTo(T?[] destArray)
	{
		if (destArray == null)
		{
			throw new ArgumentNullException("destArray");
		}
		if (destArray.Length != Length)
		{
			throw new ArgumentException("The length of the specified array must be identical to this FastClearArray.");
		}
		for (int i = 0; i < Length; i++)
		{
			destArray[i] = this[i];
		}
	}

	/// <summary>
	/// Copies a block of data from this array into the specified array.
	/// </summary>
	public void CopyTo(T?[] destArray, int sourceIndex, int destIndex, int length)
	{
		if (destArray == null)
		{
			throw new ArgumentNullException("destArray");
		}
		if (sourceIndex < 0 || sourceIndex + length > Length)
		{
			throw new ArgumentException("Source coordinates are out of bounds.");
		}
		if (destIndex < 0 || destIndex + length > destArray.Length)
		{
			throw new ArgumentException("Dest coordinates are out of bounds.");
		}
		for (int i = 0; i < length; i++)
		{
			destArray[i + destIndex] = this[i + sourceIndex];
		}
	}

	/// <summary>
	/// Returns a regular array of the exact size and elements as this FastClearArray.
	/// </summary>
	public T?[] ToSlowArray()
	{
		T[] ret = new T[Length];
		for (int i = 0; i < Length; i++)
		{
			ret[i] = this[i];
		}
		return ret;
	}

	/// <summary>
	/// Returns an exact shallow-copied clone of this FastClearArray.
	/// </summary>
	public FastClearArray<T> Clone()
	{
		return new FastClearArray<T>(this);
	}

	/// <summary>
	/// Returns an exact shallow-copied clone of this FastClearArray.
	/// </summary>
	object ICloneable.Clone()
	{
		return Clone();
	}

	/// <summary>
	/// Returns the index of the first occurrence of the specified value, or -1 if that value does not occur.
	/// </summary>
	public int IndexOf(T? value)
	{
		for (int i = 0; i < _array.Length; i++)
		{
			ref Element e = ref _array[i];
			T v = ((e.ClearCount < _curClearCount) ? default(T) : e.Value);
			if (object.Equals(v, value))
			{
				return i;
			}
		}
		return -1;
	}

	/// <summary>
	/// Returns the index of the last occurrence of the specified value, or -1 if that value does not occur.
	/// </summary>
	public int LastIndexOf(T? value)
	{
		for (int i = _array.Length - 1; i >= 0; i--)
		{
			ref Element e = ref _array[i];
			T v = ((e.ClearCount < _curClearCount) ? default(T) : e.Value);
			if (object.Equals(v, value))
			{
				return i;
			}
		}
		return -1;
	}

	/// <summary>
	/// Returns the index of the first element that matches the specified predicate, or -1 if no element matches.
	/// </summary>
	public int FindIndex(Predicate<T?> match)
	{
		for (int i = 0; i < _array.Length; i++)
		{
			ref Element e = ref _array[i];
			T v = ((e.ClearCount < _curClearCount) ? default(T) : e.Value);
			if (match(v))
			{
				return i;
			}
		}
		return -1;
	}

	/// <summary>
	/// Returns the index of the last element that matches the specified predicate, or -1 if no element matches.
	/// </summary>
	public int FindLastIndex(Predicate<T?> match)
	{
		for (int i = _array.Length - 1; i >= 0; i--)
		{
			ref Element e = ref _array[i];
			T v = ((e.ClearCount < _curClearCount) ? default(T) : e.Value);
			if (match(v))
			{
				return i;
			}
		}
		return -1;
	}

	/// <summary>
	/// Returns a hash value of this object that is portable across platforms.
	/// </summary>
	int IPortableHashable.GetPortableHash(PortableHasher hasher, MemberInfo? member)
	{
		if (hasher == null)
		{
			throw new ArgumentNullException("hasher");
		}
		int hash = 17;
		for (int i = 0; i < Length; i++)
		{
			hash = hash * 23 + hasher.GetPortableHash(this[i], member);
		}
		return hash;
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? pt, MemberInfo? member)
	{
		writer.Write(ToSlowArray(), WriteFlags.None, pt, member);
	}

	/// <summary>
	/// Reads this object's content from the specified ObjectText node.
	/// </summary>
	void IGenericContentDeserializable.ReadContentFrom(GenericSerialReader reader, ProgressTracker? progressTracker, MemberInfo? member)
	{
		T[] array = new T[Length];
		reader.ReadContent(array, ReadFlags.None, progressTracker, member);
		CopyFrom(array);
	}
}
