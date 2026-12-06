using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Halfling.Graphics;

/// <summary>
/// Stores a resizable buffer of graphics primitives in video memory such that they can be efficiently drawn en masse.
/// </summary>
public abstract class GraphicsArray<T> : IDisposable, IEnumerable<T>, IEnumerable where T : unmanaged
{
	/// <summary>
	/// Reads or writes the primitive at the specified index.
	/// </summary>
	public abstract T this[int i] { get; set; }

	/// <summary>
	/// Gets the number of primitives that this GraphicsArray can hold without resizing.
	/// </summary>
	public abstract int Size { get; }

	/// <summary>
	/// Gets whether this GraphicsArray is modifiable and, if so, how modifications to it are optimized.
	/// </summary>
	public PerformanceMode PerformanceMode { get; }

	/// <summary>
	/// Gets or sets the debug name for this array. May be useful to identify the array in graphics debugging tools.
	/// </summary>
	public abstract string? DebugName { get; set; }

	/// <summary>
	/// Initializes a new GraphicsArray.
	/// </summary>
	protected GraphicsArray(PerformanceMode perfMode)
	{
		if (!Enum.IsDefined(perfMode))
		{
			throw new InvalidEnumArgumentException("perfMode", (int)perfMode, typeof(PerformanceMode));
		}
		PerformanceMode = perfMode;
	}

	/// <summary>
	/// Releases the video memory allocated by this GraphicsArray.
	/// </summary>
	public void Dispose()
	{
		Dispose(disposing: true);
	}

	/// <summary>
	/// Releases the video memory allocated by this GraphicsArray.
	/// </summary>
	protected virtual void Dispose(bool disposing)
	{
	}

	/// <summary>
	/// Returns a modifiable reference to the primitive at the specified index.
	/// </summary>
	/// <param name="readOnly">If true, the caller promises not to modify the returned data.</param>
	public abstract ref T GetRef(int index, bool readOnly = false);

	/// <summary>
	/// Resizes this GraphicsArray to the specified size.
	/// If the new size is greater than the current, then the new primitives will be initialized to their default values.
	/// If the new size is smaller than the current, then the primitives on the end of this QuadArray will be removed.
	/// </summary>
	/// <param name="keepData">If true, the existing data will be kept. If false, the existing data will be thrown away, which can improve performance.</param>
	public abstract void Resize(int size, bool keepData = true);

	/// <summary>
	/// Provides a hint to the graphics subsystem that the data in this GraphicsArray is done being modified and thus now would be a good time to upload it to the GPU.
	/// Calling this has no semantic effect, but calling it well before this GraphicsArray is actually rendered may improve performance.
	/// </summary>
	public virtual void UploadHint()
	{
	}

	/// <summary>
	/// Returns an enumerator that iterates through the primitives in this GraphicsArray.
	/// </summary>
	public IEnumerator<T> GetEnumerator()
	{
		for (int i = 0; i < Size; i++)
		{
			yield return this[i];
		}
	}

	/// <summary>
	/// Returns an enumerator that iterates through the primitives in this GraphicsArray.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns a pointer that can be used to read and/or write the contents of this GraphicsArray.
	/// The returned pointer is only guaranteed to be valid until the next time this GraphicsArray
	/// is used to render geometry.
	/// </summary>
	/// <param name="readOnly">If true, the caller promises not to modify the returned data.</param>
	public unsafe abstract T* GetUnsafeTempPointer(bool readOnly);

	/// <summary>
	/// Copies all the primitives in this GraphicsArray to the specified GraphicsArray.
	/// </summary>
	public void CopyTo(GraphicsArray<T> array)
	{
		CopyTo(0, array, 0, Size);
	}

	/// <summary>
	/// Copies all the primitives in this GraphicsArray to the specified GraphicsArray.
	/// </summary>
	/// <param name="arrayIndex">The starting index in the specified GraphicsArray.</param>
	public void CopyTo(GraphicsArray<T> array, int arrayIndex)
	{
		CopyTo(0, array, arrayIndex, Size);
	}

	/// <summary>
	/// Copies a range of primitives in this GraphicsArray to the specified GraphicsArray.
	/// </summary>
	/// <param name="index">The starting index in this GraphicsArray of the range to copy.</param>
	/// <param name="array">The GraphicsArray to copy to. It must have a size that is greater than
	/// or equal to to count + bufIndex.</param>
	/// <param name="arrayIndex">The starting index in the specified GraphicsArray.</param>
	/// <param name="count">The number of primitives to copy.</param>
	public unsafe void CopyTo(int index, GraphicsArray<T> array, int arrayIndex, int count)
	{
		if (array == null)
		{
			throw new ArgumentNullException("array");
		}
		if (index < 0 || count < 0 || index + count > Size)
		{
			throw new ArgumentException("The source range of items to copy must be within the source GraphicsArray.");
		}
		if (arrayIndex < 0 || arrayIndex + count > array.Size)
		{
			throw new ArgumentException("The destination range of items to copy must be within the destination GraphicsArray.");
		}
		T* sourcePtr = GetUnsafeTempPointer(readOnly: true);
		T* destPtr = array.GetUnsafeTempPointer(readOnly: false);
		uint bytes = (uint)(sizeof(T) * count);
		Unsafe.CopyBlock(destPtr + arrayIndex, sourcePtr + index, bytes);
	}

	/// <summary>
	/// Copies all the primitives in this GraphicsArray to the specified array.
	/// </summary>
	public void CopyTo(T[] array)
	{
		CopyTo(0, array, 0, Size);
	}

	/// <summary>
	/// Copies all the primitives in this GraphicsArray to the specified array.
	/// </summary>
	/// <param name="arrayIndex">The starting index in the specified array.</param>
	public void CopyTo(T[] array, int arrayIndex)
	{
		CopyTo(0, array, arrayIndex, Size);
	}

	/// <summary>
	/// Copies a range of primitives in this GraphicsArray to the specified array.
	/// </summary>
	/// <param name="index">The starting index in this GraphicsArray of the range to copy.</param>
	/// <param name="array">The array to copy to. It must have a size that is greater than
	/// or equal to to count + arrayIndex.</param>
	/// <param name="arrayIndex">The starting index in the specified array.</param>
	/// <param name="count">The number of primitives to copy.</param>
	public unsafe void CopyTo(int index, T[] array, int arrayIndex, int count)
	{
		if (array == null)
		{
			throw new ArgumentNullException("array");
		}
		if (index < 0 || count < 0 || index + count > Size)
		{
			throw new ArgumentException("The source range of items to copy must be within the source GraphicsArray.");
		}
		if (arrayIndex < 0 || arrayIndex + count > array.Length)
		{
			throw new ArgumentException("The destination range of items to copy must be within the destination GraphicsArray.");
		}
		T* sourcePtr = GetUnsafeTempPointer(readOnly: true);
		fixed (T* destPtr = array)
		{
			uint bytes = (uint)(count * sizeof(T));
			Unsafe.CopyBlock(destPtr + arrayIndex, sourcePtr + index, bytes);
		}
	}

	/// <summary>
	/// Copies all the primitives in the specified array to this GraphicsArray.
	/// </summary>
	public void CopyFrom(T[] array)
	{
		CopyFrom(0, array, 0, array.Length);
	}

	/// <summary>
	/// Copies all of the primitives in the specified array to this GraphicsArray.
	/// </summary>
	/// <param name="index">The starting index in this GraphicsArray to which primitives will be copied.</param>
	public void CopyFrom(int index, T[] array)
	{
		CopyFrom(index, array, 0, array.Length);
	}

	/// <summary>
	/// Copies a range of primitives in the specified array to this GraphicsArray.
	/// </summary>
	/// <param name="index">The starting index in this GraphicsArray to which primitives will be copied.</param>
	/// <param name="array">The array to copy from. It must have a size that is greater than
	/// or equal to to count + arrayIndex.</param>
	/// <param name="arrayIndex">The starting index in the specified array.</param>
	/// <param name="count">The number of primitives to copy.</param>
	public unsafe void CopyFrom(int index, T[] array, int arrayIndex, int count)
	{
		if (array == null)
		{
			throw new ArgumentNullException("array");
		}
		if (index < 0 || count < 0 || index + count > Size)
		{
			throw new ArgumentException("The source range of items to copy must be within the source GraphicsArray.");
		}
		if (arrayIndex < 0 || arrayIndex + count > array.Length)
		{
			throw new ArgumentException("The destination range of items to copy must be within the destination GraphicsArray.");
		}
		T* destPtr = GetUnsafeTempPointer(readOnly: false);
		fixed (T* sourcePtr = array)
		{
			uint bytes = (uint)(sizeof(T) * count);
			Unsafe.CopyBlock(destPtr + index, sourcePtr + arrayIndex, bytes);
		}
	}

	/// <summary>
	/// Creates and returns an array containing the primitives in this GraphicsArray.
	/// </summary>
	public T[] ToArray()
	{
		T[] ret = new T[Size];
		CopyTo(ret);
		return ret;
	}
}
