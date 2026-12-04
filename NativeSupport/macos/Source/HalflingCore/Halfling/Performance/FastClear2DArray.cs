using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Halfling.Performance;

/// <summary>
/// Stores a rectangular, 2-dimensional array of elements. This class is faster than using a regular 2D array, because it uses a 1D array internally.
/// Note that, unlike regular arrays, a FastClear2DArray stores data in column-major order, meaning that elements with adjacent x locations and identical
/// y locations are stored contiguously in memory. This variant of Fast2DArray uses an extra 4 bytes per element but has O(1) clear times.
/// If this array contains references to reference types, the referenced objects will *not* be garbage-collected after clearing.
/// </summary>
public class FastClear2DArray<T> : IEnumerable<T?>, IEnumerable, ICloneable<FastClear2DArray<T>>, ICloneable, IPortableHashable, IGenericSerializable, IGenericContentDeserializable
{
	/// <summary>
	/// Stores a single element in the array.
	/// </summary>
	public struct Element
	{
		public uint ClearCount;

		public T? Value;
	}

	private readonly int _width;

	private readonly int _height;

	private readonly Element[] _array;

	private uint _curClearCount;

	/// <summary>
	/// Gets the number of unique x indices.
	/// </summary>
	public int Width
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return _width;
		}
	}

	/// <summary>
	/// Gets the number of unique y indices.
	/// </summary>
	public int Height
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return _height;
		}
	}

	/// <summary>
	/// Gets or sets the element at the specified x and y indices.
	/// </summary>
	public T? this[int x, int y]
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			int index = y * _width + x;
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
			int index = y * _width + x;
			ref Element e = ref _array[index];
			e.Value = value;
			e.ClearCount = _curClearCount;
		}
	}

	/// <summary>
	/// Gets or sets the element at the specified cell.
	/// </summary>
	public T? this[IntVector2 cell]
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return this[cell.X, cell.Y];
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			this[cell.X, cell.Y] = value;
		}
	}

	/// <summary>
	/// Gets a reference to the underlying 1-dimensional array.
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
	/// Creates a new FastClear2DArray of the specified width and height.
	/// </summary>
	public FastClear2DArray(int width, int height)
	{
		if (width < 0)
		{
			throw new ArgumentOutOfRangeException("width");
		}
		if (height < 0)
		{
			throw new ArgumentOutOfRangeException("height");
		}
		checked
		{
			long totalLength = unchecked((long)width) * unchecked((long)height);
			_width = width;
			_height = height;
			_array = new Element[totalLength];
		}
	}

	/// <summary>
	/// Creates a new FastClear2DArray by copying the data from the specified array.
	/// </summary>
	/// <param name="swapMajorOrder">
	/// If false, then the contents of 'copyFrom' will be copied as they are laid out in memory, as if the first index into 'copyFrom' is y and the second is x.
	/// If true, then the contents of 'copyFrom' will be reordered in memory to keep the index order the same, as if the first index into 'copyFrom' is x and the second is y.
	/// </param>
	public FastClear2DArray(T[,] copyFrom, bool swapMajorOrder)
	{
		if (copyFrom == null)
		{
			throw new ArgumentNullException("copyFrom");
		}
		if (swapMajorOrder)
		{
			_width = copyFrom.GetLength(0);
			_height = copyFrom.GetLength(1);
			checked
			{
				long totalLength = unchecked((long)_width) * unchecked((long)_height);
				_array = new Element[totalLength];
			}
			for (int y = 0; y < _height; y++)
			{
				for (int x = 0; x < _width; x++)
				{
					this[x, y] = copyFrom[x, y];
				}
			}
			return;
		}
		_width = copyFrom.GetLength(1);
		_height = copyFrom.GetLength(0);
		checked
		{
			long totalLength2 = unchecked((long)_width) * unchecked((long)_height);
			_array = new Element[totalLength2];
		}
		for (int i = 0; i < _height; i++)
		{
			for (int j = 0; j < _width; j++)
			{
				this[j, i] = copyFrom[i, j];
			}
		}
	}

	/// <summary>
	/// Creates a new FastClear2DArray by copying the data from the specified other FastClear2DArray.
	/// </summary>
	public FastClear2DArray(FastClear2DArray<T> copyFrom)
	{
		if (copyFrom == null)
		{
			throw new ArgumentNullException("copyFrom");
		}
		_width = copyFrom._width;
		_height = copyFrom._height;
		_array = new Element[copyFrom._array.Length];
		copyFrom._array.CopyTo(_array, 0);
		_curClearCount = copyFrom._curClearCount;
	}

	/// <summary>
	/// Deserializes a new FastClear2DArray from a GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected FastClear2DArray(GenericSerialReader reader, MemberInfo member, ProgressTracker? pt)
		: this(reader.Read<T[,]>(ReadFlags.None, pt, member), false)
	{
	}

	/// <summary>
	/// Zeroes the memory in this FastClear2DArray.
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
	/// Returns an enumerator that iterates through the elements in this FastClear2DArray in column-major order.
	/// </summary>
	public IEnumerator<T?> GetEnumerator()
	{
		for (int y = 0; y < _height; y++)
		{
			for (int x = 0; x < _width; x++)
			{
				yield return this[x, y];
			}
		}
	}

	/// <summary>
	/// Returns an enumerator that iterates through the elements in this FastClear2DArray in column-major order.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Copies the elements from the specified array into this array.
	/// The width and height of the specified array must be identical to that of this array.
	/// </summary>
	public void CopyFrom(FastClear2DArray<T> sourceArray)
	{
		if (sourceArray == null)
		{
			throw new ArgumentNullException("sourceArray");
		}
		if (sourceArray._width != _width || sourceArray._height != _height)
		{
			throw new ArgumentException("The width and height of the specified array must be identical to this FastClear2DArray.");
		}
		sourceArray._array.CopyTo(_array, 0);
	}

	/// <summary>
	/// Copies a rectangular block of data from the specified array into this array.
	/// </summary>
	public void CopyFrom(FastClear2DArray<T> sourceArray, int sourceX, int sourceY, int destX, int destY, int width, int height)
	{
		if (sourceArray == null)
		{
			throw new ArgumentNullException("sourceArray");
		}
		if (sourceX == 0 && sourceY == 0 && destX == 0 && destY == 0 && width == _width && width == sourceArray._width && height == _height && height == sourceArray._height)
		{
			sourceArray._array.CopyTo(_array, 0);
			_curClearCount = sourceArray._curClearCount;
			return;
		}
		if (destX < 0 || destY < 0 || destX + width > _width || destY + height > _height)
		{
			throw new ArgumentException("Dest coordinates are out of bounds.");
		}
		if (sourceX < 0 || sourceY < 0 || sourceX + width > sourceArray._width || sourceY + height > sourceArray._height)
		{
			throw new ArgumentException("Source coordinates are out of bounds.");
		}
		for (int y = 0; y < height; y++)
		{
			for (int x = 0; x < width; x++)
			{
				this[x + destX, y + destY] = sourceArray[x + sourceX, y + sourceY];
			}
		}
	}

	/// <summary>
	/// Copies the elements from the specified array into this array.
	/// The width and height of the specified array must be identical to that of this array.
	/// </summary>
	/// <param name="swapMajorOrder">
	/// If false, then the contents of 'sourceArray' will be copied as they are laid out in memory, as if the first index into 'sourceArray' is y and the second is x.
	/// If true, then the contents of 'sourceArray' will be reordered in memory to keep the index order the same, as if the first index into 'sourceArray' is x and the second is y.
	/// </param>
	public void CopyFrom(T?[,] sourceArray, bool swapMajorOrder)
	{
		if (sourceArray == null)
		{
			throw new ArgumentNullException("sourceArray");
		}
		if (swapMajorOrder)
		{
			int width = sourceArray.GetLength(0);
			int height = sourceArray.GetLength(1);
			if (width != _width || height != _height)
			{
				throw new ArgumentException("The width and height of the specified array must be identical to this FastClear2DArray.");
			}
			for (int y = 0; y < _height; y++)
			{
				for (int x = 0; x < _width; x++)
				{
					this[x, y] = sourceArray[x, y];
				}
			}
			return;
		}
		int width2 = sourceArray.GetLength(1);
		int height2 = sourceArray.GetLength(0);
		if (width2 != _width || height2 != _height)
		{
			throw new ArgumentException("The width and height of the specified array must be identical to this FastClear2DArray.");
		}
		for (int i = 0; i < _height; i++)
		{
			for (int j = 0; j < _width; j++)
			{
				this[j, i] = sourceArray[i, j];
			}
		}
	}

	/// <summary>
	/// Copies a rectangular block of data from the specified array into this array.
	/// </summary>
	/// <param name="swapMajorOrder">
	/// If false, then the contents of 'sourceArray' will be copied as they are laid out in memory, as if the first index into 'sourceArray' is y and the second is x.
	/// If true, then the contents of 'sourceArray' will be reordered in memory to keep the index order the same, as if the first index into 'sourceArray' is x and the second is y.
	/// </param>
	public void CopyFrom(T?[,] sourceArray, int sourceX, int sourceY, int destX, int destY, int width, int height, bool swapMajorOrder)
	{
		if (sourceArray == null)
		{
			throw new ArgumentNullException("sourceArray");
		}
		if (destX < 0 || destY < 0 || destX + width > _width || destY + height > _height)
		{
			throw new ArgumentException("Dest coordinates are out of bounds.");
		}
		if (swapMajorOrder)
		{
			int sourceWidth = sourceArray.GetLength(0);
			int sourceHeight = sourceArray.GetLength(1);
			if (sourceX < 0 || sourceY < 0 || sourceX + width > sourceWidth || sourceY + height > sourceHeight)
			{
				throw new ArgumentException("Source coordinates are out of bounds.");
			}
			for (int y = 0; y < height; y++)
			{
				int sourceYIndex = y + sourceY;
				int destYIndex = y + destY;
				for (int x = 0; x < width; x++)
				{
					int sourceXIndex = x + sourceX;
					int destXIndex = x + destX;
					this[destXIndex, destYIndex] = sourceArray[sourceXIndex, sourceYIndex];
				}
			}
			return;
		}
		int sourceWidth2 = sourceArray.GetLength(1);
		int sourceHeight2 = sourceArray.GetLength(0);
		if (sourceX < 0 || sourceY < 0 || sourceX + width > sourceWidth2 || sourceY + height > sourceHeight2)
		{
			throw new ArgumentException("Source coordinates are out of bounds.");
		}
		for (int i = 0; i < height; i++)
		{
			int sourceYIndex2 = i + sourceY;
			int destYIndex2 = i + destY;
			for (int j = 0; j < width; j++)
			{
				int sourceXIndex2 = j + sourceX;
				int destXIndex2 = j + destX;
				this[destXIndex2, destYIndex2] = sourceArray[sourceYIndex2, sourceXIndex2];
			}
		}
	}

	/// <summary>
	/// Copies the elements from this array into the specified array.
	/// The width and height of the specified array must be identical to that of this array.
	/// </summary>
	/// <param name="swapMajorOrder">
	/// If false, then the contents of 'destArray' will be copied as they are laid out in memory, as if the first index into 'destArray' is y and the second is x.
	/// If true, then the contents of 'destArray' will be reordered in memory to keep the index order the same, as if the first index into 'destArray' is x and the second is y.
	/// </param>
	public void CopyTo(T?[,] destArray, bool swapMajorOrder)
	{
		if (destArray == null)
		{
			throw new ArgumentNullException("destArray");
		}
		if (swapMajorOrder)
		{
			int width = destArray.GetLength(0);
			int height = destArray.GetLength(1);
			if (width != _width || height != _height)
			{
				throw new ArgumentException("The width and height of the specified array must be identical to this FastClear2DArray.");
			}
			for (int y = 0; y < _height; y++)
			{
				for (int x = 0; x < _width; x++)
				{
					destArray[x, y] = this[x, y];
				}
			}
			return;
		}
		int width2 = destArray.GetLength(1);
		int height2 = destArray.GetLength(0);
		if (width2 != _width || height2 != _height)
		{
			throw new ArgumentException("The width and height of the specified array must be identical to this FastClear2DArray.");
		}
		for (int i = 0; i < _height; i++)
		{
			for (int j = 0; j < _width; j++)
			{
				destArray[i, j] = this[j, i];
			}
		}
	}

	/// <summary>
	/// Copies a rectangular block of data from this array into the specified array.
	/// </summary>
	/// <param name="swapMajorOrder">
	/// If false, then the contents of 'destArray' will be copied as they are laid out in memory, as if the first index into 'destArray' is y and the second is x.
	/// If true, then the contents of 'destArray' will be reordered in memory to keep the index order the same, as if the first index into 'destArray' is x and the second is y.
	/// </param>
	public void CopyTo(T?[,] destArray, int sourceX, int sourceY, int destX, int destY, int width, int height, bool swapMajorOrder)
	{
		if (destArray == null)
		{
			throw new ArgumentNullException("destArray");
		}
		if (sourceX < 0 || sourceY < 0 || sourceX + width > _width || sourceY + height > _height)
		{
			throw new ArgumentException("Source coordinates are out of bounds.");
		}
		if (swapMajorOrder)
		{
			int destWidth = destArray.GetLength(0);
			int destHeight = destArray.GetLength(1);
			if (destX < 0 || destY < 0 || destX + width > destWidth || destY + height > destHeight)
			{
				throw new ArgumentException("Dest coordinates are out of bounds.");
			}
			for (int y = 0; y < height; y++)
			{
				int sourceYIndex = y + sourceY;
				int destYIndex = y + destY;
				for (int x = 0; x < width; x++)
				{
					int sourceXIndex = x + sourceX;
					int destXIndex = x + destX;
					destArray[destXIndex, destYIndex] = this[sourceXIndex, sourceYIndex];
				}
			}
			return;
		}
		int destWidth2 = destArray.GetLength(1);
		int destHeight2 = destArray.GetLength(0);
		if (destX < 0 || destY < 0 || destX + width > destWidth2 || destY + height > destHeight2)
		{
			throw new ArgumentException("Dest coordinates are out of bounds.");
		}
		for (int i = 0; i < height; i++)
		{
			int sourceYIndex2 = i + sourceY;
			int destYIndex2 = i + destY;
			for (int j = 0; j < width; j++)
			{
				int sourceXIndex2 = j + sourceX;
				int destXIndex2 = j + destX;
				destArray[destYIndex2, destXIndex2] = this[sourceXIndex2, sourceYIndex2];
			}
		}
	}

	/// <summary>
	/// Returns a regular 2-dimensional array of the exact size and elements as this FastClear2DArray.
	/// </summary>
	/// <param name="swapMajorOrder">
	/// If false, then the contents of the returned array will be copied as they are laid out in memory, as if the first index into the returned array is y and the second is x.
	/// If true, then the contents of the returned array will be reordered in memory to keep the index order the same, as if the first index into the returned array is x and the second is y.
	/// </param>
	public T?[,] ToSlowArray(bool swapMajorOrder)
	{
		if (swapMajorOrder)
		{
			T[,] ret = new T[_width, _height];
			for (int y = 0; y < _height; y++)
			{
				for (int x = 0; x < _width; x++)
				{
					ret[x, y] = this[x, y];
				}
			}
			return ret;
		}
		T[,] ret2 = new T[_height, _width];
		for (int i = 0; i < _height; i++)
		{
			for (int j = 0; j < _width; j++)
			{
				ret2[i, j] = this[j, i];
			}
		}
		return ret2;
	}

	/// <summary>
	/// Returns an exact shallow-copied clone of this FastClear2DArray.
	/// </summary>
	public FastClear2DArray<T> Clone()
	{
		return new FastClear2DArray<T>(this);
	}

	/// <summary>
	/// Returns an exact shallow-copied clone of this FastClear2DArray.
	/// </summary>
	object ICloneable.Clone()
	{
		return Clone();
	}

	/// <summary>
	/// Given the specified x and y 2D indices, returns the 1D index that can be used to access that element via the InternalArray property.
	/// </summary>
	public int XYToInternalIndex(int x, int y)
	{
		return y * _width + x;
	}

	/// <summary>
	/// Given the specified index into the InternalArray property, outputs the corresponding x and y 2D indices that can be used to access that element via the indexer.
	/// </summary>
	public void InternalIndexToXY(int internalIndex, out int x, out int y)
	{
		y = internalIndex / _width;
		x = internalIndex % _width;
	}

	/// <summary>
	/// Outputs the x and y indices of the first occurrence in column-major order of the specified value.
	/// If the specified value was not found, then x and y will be set to -1.
	/// </summary>
	/// <returns>True if the value was found, otherwise false.</returns>
	public bool XYOf(T? value, out int x, out int y)
	{
		int index = _IndexOfValue();
		if (index >= 0)
		{
			InternalIndexToXY(index, out x, out y);
			return true;
		}
		x = -1;
		y = -1;
		return false;
		int _IndexOfValue()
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
	}

	/// <summary>
	/// Outputs the x and y indices of the last occurrence in column-major order of the specified value.
	/// If the specified value was not found, then x and y will be set to -1.
	/// </summary>
	/// <returns>True if the value was found, otherwise false.</returns>
	public bool LastXYOf(T? value, out int x, out int y)
	{
		int index = _LastIndexOfValue();
		if (index >= 0)
		{
			InternalIndexToXY(index, out x, out y);
			return true;
		}
		x = -1;
		y = -1;
		return false;
		int _LastIndexOfValue()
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
	}

	/// <summary>
	/// Outputs the x and y indices of the first occurrence in column-major order of the element that matches the specified predicate.
	/// If the specified match was not found, then x and y will be set to -1.
	/// </summary>
	/// <returns>True if the match was found, otherwise false.</returns>
	public bool FindXY(Predicate<T?> match, out int x, out int y)
	{
		int index = _IndexOfMatch();
		if (index >= 0)
		{
			InternalIndexToXY(index, out x, out y);
			return true;
		}
		x = -1;
		y = -1;
		return false;
		int _IndexOfMatch()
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
	}

	/// <summary>
	/// Outputs the x and y indices of the last occurrence in column-major order of the element that matches the specified predicate.
	/// If the specified match was not found, then x and y will be set to -1.
	/// </summary>
	/// <returns>True if the match was found, otherwise false.</returns>
	public bool FindLastXY(Predicate<T?> match, out int x, out int y)
	{
		int index = _LastIndexOfMatch();
		if (index >= 0)
		{
			InternalIndexToXY(index, out x, out y);
			return true;
		}
		x = -1;
		y = -1;
		return false;
		int _LastIndexOfMatch()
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
		for (int y = 0; y < _height; y++)
		{
			for (int x = 0; x < _width; x++)
			{
				hash = hash * 23 + hasher.GetPortableHash(this[x, y], member);
			}
		}
		return hash;
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? pt, MemberInfo? member)
	{
		writer.Write(ToSlowArray(swapMajorOrder: false), WriteFlags.None, pt, member);
	}

	/// <summary>
	/// Reads this object's content from the specified ObjectText node.
	/// </summary>
	void IGenericContentDeserializable.ReadContentFrom(GenericSerialReader reader, ProgressTracker? progressTracker, MemberInfo? member)
	{
		T[,] array = new T[_width, _height];
		reader.ReadContent(array, ReadFlags.None, progressTracker, member);
		CopyFrom(array, swapMajorOrder: false);
	}
}
