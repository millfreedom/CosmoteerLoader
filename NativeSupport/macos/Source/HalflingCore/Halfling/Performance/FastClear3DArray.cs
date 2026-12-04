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
/// Stores a rectangular, 3-dimensional array of elements. This class is faster than using a regular 3D array, because it uses a 1D array internally.
/// Note that, unlike regular arrays, a FastClear3DArray stores data in column-major order, meaning that elements with adjacent x locations and identical
/// y and z locations are stored contiguously in memory. This variant of Fast3DArray uses an extra 4 bytes per element but has O(1) clear times.
/// If this array contains references to reference types, the referenced objects will *not* be garbage-collected after clearing.
/// </summary>
public class FastClear3DArray<T> : IEnumerable<T?>, IEnumerable, ICloneable<FastClear3DArray<T>>, ICloneable, IPortableHashable, IGenericSerializable, IGenericContentDeserializable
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

	private readonly int _depth;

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
	/// Gets the number of unique z indices.
	/// </summary>
	public int Depth
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return _depth;
		}
	}

	/// <summary>
	/// Gets or sets the element at the specified x, y, and z indices.
	/// </summary>
	public T? this[int x, int y, int z]
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			int index = (z * _height + y) * _width + x;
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
			int index = (z * _height + y) * _width + x;
			ref Element e = ref _array[index];
			e.Value = value;
			e.ClearCount = _curClearCount;
		}
	}

	/// <summary>
	/// Gets or sets the element at the specified cell.
	/// </summary>
	public T? this[IntVector3 cell]
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return this[cell.X, cell.Y, cell.Z];
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			this[cell.X, cell.Y, cell.Z] = value;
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
	/// Creates a new FastClear3DArray of the specified width, height, and.
	/// </summary>
	public FastClear3DArray(int width, int height, int depth)
	{
		if (width < 0)
		{
			throw new ArgumentOutOfRangeException("width");
		}
		if (height < 0)
		{
			throw new ArgumentOutOfRangeException("height");
		}
		if (depth < 0)
		{
			throw new ArgumentOutOfRangeException("depth");
		}
		checked
		{
			long totalLength = unchecked((long)width) * unchecked((long)height) * depth;
			_width = width;
			_height = height;
			_depth = depth;
			_array = new Element[totalLength];
		}
	}

	/// <summary>
	/// Creates a new FastClear3DArray by copying the data from the specified array.
	/// </summary>
	/// <param name="swapMajorOrder">
	/// If false, then the contents of 'copyFrom' will be copied as they are laid out in memory, as if the first index into 'copyFrom' is z, the second is y, and the third is x.
	/// If true, then the contents of 'copyFrom' will be reordered in memory to keep the index order the same, as if the first index into 'copyFrom' is x, the second is y, and the third is z.
	/// </param>
	public FastClear3DArray(T[,,] copyFrom, bool swapMajorOrder)
	{
		if (copyFrom == null)
		{
			throw new ArgumentNullException("copyFrom");
		}
		if (swapMajorOrder)
		{
			_width = copyFrom.GetLength(0);
			_height = copyFrom.GetLength(1);
			_depth = copyFrom.GetLength(2);
			checked
			{
				long totalLength = unchecked((long)_width) * unchecked((long)_height) * _depth;
				_array = new Element[totalLength];
			}
			for (int z = 0; z < _depth; z++)
			{
				for (int y = 0; y < _height; y++)
				{
					for (int x = 0; x < _width; x++)
					{
						this[x, y, z] = copyFrom[x, y, z];
					}
				}
			}
			return;
		}
		_width = copyFrom.GetLength(2);
		_height = copyFrom.GetLength(1);
		_depth = copyFrom.GetLength(0);
		checked
		{
			long totalLength2 = unchecked((long)_width) * unchecked((long)_height) * _depth;
			_array = new Element[totalLength2];
		}
		for (int i = 0; i < _depth; i++)
		{
			for (int j = 0; j < _height; j++)
			{
				for (int k = 0; k < _width; k++)
				{
					this[k, j, i] = copyFrom[i, j, k];
				}
			}
		}
	}

	/// <summary>
	/// Creates a new FastClear3DArray by copying the data from the specified other FastClear3DArray.
	/// </summary>
	public FastClear3DArray(FastClear3DArray<T> copyFrom)
	{
		if (copyFrom == null)
		{
			throw new ArgumentNullException("copyFrom");
		}
		_width = copyFrom._width;
		_height = copyFrom._height;
		_depth = copyFrom._depth;
		_array = new Element[copyFrom._array.Length];
		copyFrom._array.CopyTo(_array, 0);
		_curClearCount = copyFrom._curClearCount;
	}

	/// <summary>
	/// Deserializes a new FastClear3DArray from a GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected FastClear3DArray(GenericSerialReader reader, MemberInfo member, ProgressTracker? pt)
		: this(reader.Read<T[,,]>(ReadFlags.None, pt, member), false)
	{
	}

	/// <summary>
	/// Zeroes the memory in this FastClear3DArray.
	/// </summary>
	public void Clear()
	{
		Array.Clear(_array, 0, _array.Length);
	}

	/// <summary>
	/// Returns an enumerator that iterates through the elements in this FastClear3DArray in column-major order.
	/// </summary>
	public IEnumerator<T?> GetEnumerator()
	{
		for (int z = 0; z < _depth; z++)
		{
			for (int y = 0; y < _height; y++)
			{
				for (int x = 0; x < _width; x++)
				{
					yield return this[x, y, z];
				}
			}
		}
	}

	/// <summary>
	/// Returns an enumerator that iterates through the elements in this FastClear3DArray in column-major order.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Copies the elements from the specified array into this array.
	/// The width, height, and depth of the specified array must be identical to that of this array.
	/// </summary>
	public void CopyFrom(FastClear3DArray<T> sourceArray)
	{
		if (sourceArray == null)
		{
			throw new ArgumentNullException("sourceArray");
		}
		if (sourceArray._width != _width || sourceArray._height != _height || sourceArray._depth != _depth)
		{
			throw new ArgumentException("The width, height, and depth of the specified array must be identical to this Fast2DArray.");
		}
		sourceArray._array.CopyTo(_array, 0);
	}

	/// <summary>
	/// Copies a cubic block of data from the specified array into this array.
	/// </summary>
	public void CopyFrom(FastClear3DArray<T> sourceArray, int sourceX, int sourceY, int sourceZ, int destX, int destY, int destZ, int width, int height, int depth)
	{
		if (sourceArray == null)
		{
			throw new ArgumentNullException("sourceArray");
		}
		if (sourceX == 0 && sourceY == 0 && sourceZ == 0 && destX == 0 && destY == 0 && destZ == 0 && width == _width && width == sourceArray._width && height == _height && height == sourceArray._height && depth == _depth && depth == sourceArray._depth)
		{
			sourceArray._array.CopyTo(_array, 0);
			_curClearCount = sourceArray._curClearCount;
			return;
		}
		if (destX < 0 || destY < 0 || destZ < 0 || destX + width > _width || destY + height > _height || destZ + depth > _depth)
		{
			throw new ArgumentException("Dest coordinates are out of bounds.");
		}
		if (sourceX < 0 || sourceY < 0 || sourceZ < 0 || sourceX + width > sourceArray._width || sourceY + height > sourceArray._height || sourceZ + depth > sourceArray._depth)
		{
			throw new ArgumentException("Source coordinates are out of bounds.");
		}
		for (int z = 0; z < depth; z++)
		{
			for (int y = 0; y < height; y++)
			{
				for (int x = 0; x < width; x++)
				{
					this[x + destX, y + destY, z + destZ] = sourceArray[x + sourceX, y + sourceY, z + sourceZ];
				}
			}
		}
	}

	/// <summary>
	/// Copies the elements from the specified array into this array.
	/// The width, height, and depth of the specified array must be identical to that of this array.
	/// </summary>
	/// <param name="swapMajorOrder">
	/// If false, then the contents of 'sourceArray' will be copied as they are laid out in memory, as if the first index into 'sourceArray' is z, the second is y, and the third is x.
	/// If true, then the contents of 'sourceArray' will be reordered in memory to keep the index order the same, as if the first index into 'sourceArray' is x, the second is y, and the third is z.
	/// </param>
	public void CopyFrom(T?[,,] sourceArray, bool swapMajorOrder)
	{
		if (sourceArray == null)
		{
			throw new ArgumentNullException("sourceArray");
		}
		if (swapMajorOrder)
		{
			int width = sourceArray.GetLength(0);
			int height = sourceArray.GetLength(1);
			int depth = sourceArray.GetLength(2);
			if (width != _width || height != _height || depth != _depth)
			{
				throw new ArgumentException("The width, height, and depth of the specified array must be identical to this Fast2DArray.");
			}
			for (int z = 0; z < _depth; z++)
			{
				for (int y = 0; y < _height; y++)
				{
					for (int x = 0; x < _width; x++)
					{
						this[x, y, z] = sourceArray[x, y, z];
					}
				}
			}
			return;
		}
		int width2 = sourceArray.GetLength(2);
		int height2 = sourceArray.GetLength(1);
		int depth2 = sourceArray.GetLength(0);
		if (width2 != _width || height2 != _height || depth2 != _depth)
		{
			throw new ArgumentException("The width, height, and depth of the specified array must be identical to this Fast2DArray.");
		}
		for (int i = 0; i < _depth; i++)
		{
			for (int j = 0; j < _height; j++)
			{
				for (int k = 0; k < _width; k++)
				{
					this[k, j, i] = sourceArray[i, j, k];
				}
			}
		}
	}

	/// <summary>
	/// Copies a cubic block of data from the specified array into this array.
	/// </summary>
	/// <param name="swapMajorOrder">
	/// If false, then the contents of 'sourceArray' will be copied as they are laid out in memory, as if the first index into 'sourceArray' is z, the second is y, and the third is x.
	/// If true, then the contents of 'sourceArray' will be reordered in memory to keep the index order the same, as if the first index into 'sourceArray' is x, the second is y, and the third is z.
	/// </param>
	public void CopyFrom(T?[,,] sourceArray, int sourceX, int sourceY, int sourceZ, int destX, int destY, int destZ, int width, int height, int depth, bool swapMajorOrder)
	{
		if (sourceArray == null)
		{
			throw new ArgumentNullException("sourceArray");
		}
		if (destX < 0 || destY < 0 || destZ < 0 || destX + width > _width || destY + height > _height || destZ + depth > _depth)
		{
			throw new ArgumentException("Dest coordinates are out of bounds.");
		}
		if (swapMajorOrder)
		{
			int sourceWidth = sourceArray.GetLength(0);
			int sourceHeight = sourceArray.GetLength(1);
			int sourceDepth = sourceArray.GetLength(2);
			if (sourceX < 0 || sourceY < 0 || sourceZ < 0 || sourceX + width > sourceWidth || sourceY + height > sourceHeight || sourceZ + depth > sourceDepth)
			{
				throw new ArgumentException("Source coordinates are out of bounds.");
			}
			for (int z = 0; z < depth; z++)
			{
				int sourceZIndex = z + sourceZ;
				int destZIndex = z + destZ;
				for (int y = 0; y < height; y++)
				{
					int sourceYIndex = y + sourceY;
					int destYIndex = y + destY;
					for (int x = 0; x < width; x++)
					{
						int sourceXIndex = x + sourceX;
						int destXIndex = x + destX;
						this[destXIndex, destYIndex, destZIndex] = sourceArray[sourceXIndex, sourceYIndex, sourceZIndex];
					}
				}
			}
			return;
		}
		int sourceWidth2 = sourceArray.GetLength(2);
		int sourceHeight2 = sourceArray.GetLength(1);
		int sourceDepth2 = sourceArray.GetLength(0);
		if (sourceX < 0 || sourceY < 0 || sourceZ < 0 || sourceX + width > sourceWidth2 || sourceY + height > sourceHeight2 || sourceZ + depth > sourceDepth2)
		{
			throw new ArgumentException("Source coordinates are out of bounds.");
		}
		for (int i = 0; i < depth; i++)
		{
			int sourceZIndex2 = i + sourceZ;
			int destZIndex2 = i + destZ;
			for (int j = 0; j < height; j++)
			{
				int sourceYIndex2 = j + sourceY;
				int destYIndex2 = j + destY;
				for (int k = 0; k < width; k++)
				{
					int sourceXIndex2 = k + sourceX;
					int destXIndex2 = k + destX;
					this[destXIndex2, destYIndex2, destZIndex2] = sourceArray[sourceZIndex2, sourceYIndex2, sourceXIndex2];
				}
			}
		}
	}

	/// <summary>
	/// Copies the elements from this array into the specified array.
	/// The width, height, and depth of the specified array must be identical to that of this array.
	/// </summary>
	/// <param name="swapMajorOrder">
	/// If false, then the contents of 'destArray' will be copied as they are laid out in memory, as if the first index into 'destArray' is z, the second is y, and the third is x.
	/// If true, then the contents of 'destArray' will be reordered in memory to keep the index order the same, as if the first index into 'destArray' is x, the second is y, and the third is z.
	/// </param>
	public void CopyTo(T?[,,] destArray, bool swapMajorOrder)
	{
		if (destArray == null)
		{
			throw new ArgumentNullException("destArray");
		}
		if (swapMajorOrder)
		{
			int width = destArray.GetLength(0);
			int height = destArray.GetLength(1);
			int depth = destArray.GetLength(2);
			if (width != _width || height != _height || depth != _depth)
			{
				throw new ArgumentException("The width, height, and depth of the specified array must be identical to this Fast2DArray.");
			}
			for (int z = 0; z < _depth; z++)
			{
				for (int y = 0; y < _height; y++)
				{
					for (int x = 0; x < _width; x++)
					{
						destArray[x, y, z] = this[x, y, z];
					}
				}
			}
			return;
		}
		int width2 = destArray.GetLength(2);
		int height2 = destArray.GetLength(1);
		int depth2 = destArray.GetLength(0);
		if (width2 != _width || height2 != _height || depth2 != _depth)
		{
			throw new ArgumentException("The width, height, and depth of the specified array must be identical to this Fast2DArray.");
		}
		for (int i = 0; i < _depth; i++)
		{
			for (int j = 0; j < _height; j++)
			{
				for (int k = 0; k < _width; k++)
				{
					destArray[i, j, k] = this[k, j, i];
				}
			}
		}
	}

	/// <summary>
	/// Copies a cubic block of data from this array into the specified array.
	/// </summary>
	/// <param name="swapMajorOrder">
	/// If false, then the contents of 'destArray' will be copied as they are laid out in memory, as if the first index into 'destArray' is z, the second is y, and the third is x.
	/// If true, then the contents of 'destArray' will be reordered in memory to keep the index order the same, as if the first index into 'destArray' is x, the second is y, and the third is z.
	/// </param>
	public void CopyTo(T?[,,] destArray, int sourceX, int sourceY, int sourceZ, int destX, int destY, int destZ, int width, int height, int depth, bool swapMajorOrder)
	{
		if (destArray == null)
		{
			throw new ArgumentNullException("destArray");
		}
		if (sourceX < 0 || sourceY < 0 || sourceZ < 0 || sourceX + width > _width || sourceY + height > _height || sourceZ + depth > _depth)
		{
			throw new ArgumentException("Source coordinates are out of bounds.");
		}
		if (swapMajorOrder)
		{
			int destWidth = destArray.GetLength(0);
			int destHeight = destArray.GetLength(1);
			int destDepth = destArray.GetLength(2);
			if (destX < 0 || destY < 0 || destZ < 0 || destX + width > destWidth || destY + height > destHeight || destZ + depth > destDepth)
			{
				throw new ArgumentException("Dest coordinates are out of bounds.");
			}
			for (int z = 0; z < depth; z++)
			{
				int sourceZIndex = z + sourceZ;
				int destZIndex = z + destZ;
				for (int y = 0; y < height; y++)
				{
					int sourceYIndex = y + sourceY;
					int destYIndex = y + destY;
					for (int x = 0; x < width; x++)
					{
						int sourceXIndex = x + sourceX;
						int destXIndex = x + destX;
						destArray[destXIndex, destYIndex, destZIndex] = this[sourceXIndex, sourceYIndex, sourceZIndex];
					}
				}
			}
			return;
		}
		int destWidth2 = destArray.GetLength(2);
		int destHeight2 = destArray.GetLength(1);
		int destDepth2 = destArray.GetLength(0);
		if (destX < 0 || destY < 0 || destZ < 0 || destX + width > destWidth2 || destY + height > destHeight2 || destZ + depth > destDepth2)
		{
			throw new ArgumentException("Dest coordinates are out of bounds.");
		}
		for (int i = 0; i < depth; i++)
		{
			int sourceZIndex2 = i + sourceZ;
			int destZIndex2 = i + destZ;
			for (int j = 0; j < height; j++)
			{
				int sourceYIndex2 = j + sourceY;
				int destYIndex2 = j + destY;
				for (int k = 0; k < width; k++)
				{
					int sourceXIndex2 = k + sourceX;
					int destXIndex2 = k + destX;
					destArray[destZIndex2, destYIndex2, destXIndex2] = this[sourceXIndex2, sourceYIndex2, sourceZIndex2];
				}
			}
		}
	}

	/// <summary>
	/// Returns a regular 3-dimensional array of the exact size and elements as this Fast2DArray.
	/// </summary>
	/// <param name="swapMajorOrder">
	/// If false, then the contents of the returned array will be copied as they are laid out in memory, as if the first index into the returned array is z, the second is y, and the third is x.
	/// If true, then the contents of the returned array will be reordered in memory to keep the index order the same, as if the first index into the returned array is x, the second is y, and the third is z.
	/// </param>
	public T?[,,] ToSlowArray(bool swapMajorOrder)
	{
		if (swapMajorOrder)
		{
			T[,,] ret = new T[_width, _height, _depth];
			for (int z = 0; z < _depth; z++)
			{
				for (int y = 0; y < _height; y++)
				{
					for (int x = 0; x < _width; x++)
					{
						ret[x, y, z] = this[x, y, z];
					}
				}
			}
			return ret;
		}
		T[,,] ret2 = new T[_depth, _height, _width];
		for (int i = 0; i < _depth; i++)
		{
			for (int j = 0; j < _height; j++)
			{
				for (int k = 0; k < _width; k++)
				{
					ret2[i, j, k] = this[k, j, i];
				}
			}
		}
		return ret2;
	}

	/// <summary>
	/// Returns an exact shallow-copied clone of this FastClear3DArray.
	/// </summary>
	public FastClear3DArray<T> Clone()
	{
		return new FastClear3DArray<T>(this);
	}

	/// <summary>
	/// Returns an exact shallow-copied clone of this FastClear3DArray.
	/// </summary>
	object ICloneable.Clone()
	{
		return Clone();
	}

	/// <summary>
	/// Given the specified x, y and z 3D indices, returns the 1D index that can be used to access that element via the InternalArray property.
	/// </summary>
	public int XYZToInternalIndex(int x, int y, int z)
	{
		return (z * _height + y) * _width + x;
	}

	/// <summary>
	/// Given the specified index into the InternalArray property, outputs the corresponding x, y, and z 3D indices that can be used to access that element via the indexer.
	/// </summary>
	public void InternalIndexToXYZ(int internalIndex, out int x, out int y, out int z)
	{
		x = internalIndex % _width;
		internalIndex /= _width;
		y = internalIndex % _height;
		z = internalIndex / _height;
	}

	/// <summary>
	/// Outputs the x, y, and z indices of the first occurrence in column-major order of the specified value.
	/// If the specified value was not found, then x, y, and z will be set to -1.
	/// </summary>
	/// <returns>True if the value was found, otherwise false.</returns>
	public bool XYZOf(T? value, out int x, out int y, out int z)
	{
		int index = _IndexOfValue();
		if (index >= 0)
		{
			InternalIndexToXYZ(index, out x, out y, out z);
			return true;
		}
		x = -1;
		y = -1;
		z = -1;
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
	/// Outputs the x, y, and z indices of the last occurrence in column-major order of the specified value.
	/// If the specified value was not found, then x, y, and z will be set to -1.
	/// </summary>
	/// <returns>True if the value was found, otherwise false.</returns>
	public bool LastXYZOf(T? value, out int x, out int y, out int z)
	{
		int index = _LastIndexOfValue();
		if (index >= 0)
		{
			InternalIndexToXYZ(index, out x, out y, out z);
			return true;
		}
		x = -1;
		y = -1;
		z = -1;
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
	/// Outputs the x, y, and z indices of the first occurrence in column-major order of the element that matches the specified predicate.
	/// If the specified match was not found, then x, y, and z will be set to -1.
	/// </summary>
	/// <returns>True if the match was found, otherwise false.</returns>
	public bool FindXYZ(Predicate<T?> match, out int x, out int y, out int z)
	{
		int index = _IndexOfMatch();
		if (index >= 0)
		{
			InternalIndexToXYZ(index, out x, out y, out z);
			return true;
		}
		x = -1;
		y = -1;
		z = -1;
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
	/// Outputs the x, y, and z indices of the last occurrence in column-major order of the element that matches the specified predicate.
	/// If the specified match was not found, then x, y, and z will be set to -1.
	/// </summary>
	/// <returns>True if the match was found, otherwise false.</returns>
	public bool FindLastXYZ(Predicate<T?> match, out int x, out int y, out int z)
	{
		int index = _LastIndexOfMatch();
		if (index >= 0)
		{
			InternalIndexToXYZ(index, out x, out y, out z);
			return true;
		}
		x = -1;
		y = -1;
		z = -1;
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
		for (int z = 0; z < _depth; z++)
		{
			for (int y = 0; y < _height; y++)
			{
				for (int x = 0; x < _width; x++)
				{
					hash = hash * 23 + hasher.GetPortableHash(this[x, y, z], member);
				}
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
		T[,,] array = new T[_width, _height, _depth];
		reader.ReadContent(array, ReadFlags.None, progressTracker, member);
		CopyFrom(array, swapMajorOrder: false);
	}
}
