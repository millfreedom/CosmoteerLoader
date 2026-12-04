using System;
using System.ComponentModel;
using Halfling.Collections;

namespace Halfling.Graphics;

/// <summary>
/// A dynamically resizable collection of graphics primitives stored in video memory such that they can be efficiently drawn en masse.
/// </summary>
public class GraphicsList<T> : ListBase<T>, IRenderable, IDisposable where T : unmanaged
{
	private const int INIT_ARRAY_SIZE = 32;

	private const float ARRAY_RESIZE_RATIO = 2f;

	private readonly GraphicsArray<T> _array;

	private int _count;

	private bool _disposed;

	/// <summary>
	/// Reads or writes the primitive at the specified index.
	/// </summary>
	public override T this[int index]
	{
		get
		{
			return _array[index];
		}
		set
		{
			_array[index] = value;
		}
	}

	/// <summary>
	/// Gets the number of primitives that are currently in this GraphicsList.
	/// </summary>
	public override int Count => _count;

	/// <summary>
	/// Gets the internal GraphicsArray that stores the actual primitives.
	/// </summary>
	public GraphicsArray<T> InternalArray => _array;

	/// <summary>
	/// Gets or sets the debug name for this list. May be useful to identify the list in graphics debugging tools.
	/// </summary>
	public string? DebugName
	{
		get
		{
			return _array.DebugName;
		}
		set
		{
			_array.DebugName = value;
		}
	}

	/// <summary>
	/// Creates a new GraphicsList with the default initial capacity.
	/// </summary>
	/// <param name="gfx">GraphicsManager with which to create the internal GraphicsArray.</param>
	/// <param name="perfMode">Specifies how modifications to this GraphicsList should be optimized. This cannot be Immutable.</param>
	public GraphicsList(GraphicsManager gfx, PerformanceMode perfMode)
		: this(gfx, 32, perfMode)
	{
	}

	/// <summary>
	/// Creates a new GraphicsList with the specified initial capacity.
	/// </summary>
	/// <param name="gfx">GraphicsManager with which to create the internal GraphicsArray.</param>
	/// <param name="initialCapacity">The initial number of primitives that this GraphicsList may hold before it must resize itself.</param>
	/// <param name="perfMode">Specifies how modifications to this GraphicsList should be optimized. This cannot be Immutable.</param>
	public GraphicsList(GraphicsManager gfx, int initialCapacity, PerformanceMode perfMode)
	{
		if (gfx == null)
		{
			throw new ArgumentNullException("gfx");
		}
		if (!Enum.IsDefined(perfMode))
		{
			throw new InvalidEnumArgumentException("perfMode", (int)perfMode, typeof(PerformanceMode));
		}
		if (perfMode == PerformanceMode.Immutable)
		{
			throw new ArgumentException("Performance mode cannot be Immutable.", "perfMode");
		}
		_array = gfx.CreateGraphicsArray<T>(initialCapacity, perfMode);
	}

	/// <summary>
	/// Releases the video memory allocated by this GraphicsList.
	/// </summary>
	public void Dispose()
	{
		Dispose(disposing: true);
	}

	/// <summary>
	/// Releases the video memory allocated by this GraphicsList.
	/// </summary>
	protected virtual void Dispose(bool disposing)
	{
		if (!_disposed)
		{
			if (disposing)
			{
				_array.Dispose();
			}
			_disposed = true;
		}
	}

	/// <summary>
	/// Returns a modifiable reference to the primitive at the specified index.
	/// </summary>
	/// <param name="readOnly">If true, the caller promises not to modify the returned data.</param>
	public ref T GetRef(int index, bool readOnly = false)
	{
		return ref _array.GetRef(index, readOnly);
	}

	/// <summary>
	/// Adds a primitive to the end of this GraphicsList.
	/// </summary>
	public override void Add(T primitive)
	{
		if (_count + 1 > _array.Size)
		{
			_array.Resize((int)((float)(_count + 1) * 2f));
		}
		_array[_count] = primitive;
		_count++;
	}

	/// <summary>
	/// Adds a primitive to the end of this GraphicsList but does not initialize it.
	/// The allocated primitive will NOT be initialized and will contain undefined data.
	/// </summary>
	public void Add()
	{
		if (_count + 1 > _array.Size)
		{
			_array.Resize((int)((float)(_count + 1) * 2f));
		}
		_count++;
	}

	/// <summary>
	/// Adds a primitive to the end of this GraphicsList but does not initialize it, returning a reference to it.
	/// The allocated primitive will NOT be initialized and will contain undefined data.
	/// </summary>
	public ref T RefAdd()
	{
		if (_count + 1 > _array.Size)
		{
			_array.Resize((int)((float)(_count + 1) * 2f));
		}
		return ref _array.GetRef(_count++);
	}

	/// <summary>
	/// Adds the specified primitives to the end of this GraphicsList.
	/// </summary>
	public void AddRange(params T[] primitives)
	{
		if (primitives == null)
		{
			throw new ArgumentNullException("primitives");
		}
		int newCount = _count + primitives.Length;
		if (newCount > _array.Size)
		{
			_array.Resize((int)((float)newCount * 2f));
		}
		_array.CopyFrom(_count, primitives);
		_count = newCount;
	}

	/// <summary>
	/// Adds the specified number of primitives to the end of this GraphicsList but does not initialize them.
	/// The allocated primitives will NOT be initialized and will contain undefined data.
	/// </summary>
	public void AddRange(int count)
	{
		if (count < 0)
		{
			throw new ArgumentOutOfRangeException("count");
		}
		int newCount = _count + count;
		if (newCount > _array.Size)
		{
			_array.Resize((int)((float)newCount * 2f));
		}
		_count = newCount;
	}

	/// <summary>
	/// Removes the primitive at the specified index.
	/// </summary>
	public override void RemoveAt(int index)
	{
		RemoveRange(index, 1);
	}

	/// <summary>
	/// Removes the specified range of primitives.
	/// </summary>
	/// <param name="index">Index of first primitive to be removed.</param>
	/// <param name="count">Number of sequential primitives to be removed.</param>
	public override void RemoveRange(int index, int count)
	{
		if (index < 0)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		if (count < 1)
		{
			throw new ArgumentOutOfRangeException("count");
		}
		if (index + count > _count)
		{
			throw new ArgumentException("Index of last Quad must not be past end of batch.");
		}
		int fromIndex = index + count;
		int itemsAtEnd = Count - fromIndex;
		_array.CopyTo(fromIndex, _array, index, itemsAtEnd);
		_count -= count;
	}

	/// <summary>
	/// Removes the specified range of primitives by copying primitives from the end of the list over top
	/// of the removed range of primitives. This is typically faster than the regular RemoveRange() method,
	/// but it causes the order of primitives to be changed.
	/// </summary>
	/// <param name="index">Index of first primitive to be removed.</param>
	/// <param name="count">Number of sequential primitives to be removed.</param>
	public void FastRemoveRange(int index, int count)
	{
		if (index < 0)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		if (count < 1)
		{
			throw new ArgumentOutOfRangeException("count");
		}
		if (index + count > _count)
		{
			throw new ArgumentException("Index of last Quad must not be past end of batch.");
		}
		int toCopy = Mathx.Min(_count - index - count, count);
		int fromIndex = _count - toCopy;
		_array.CopyTo(fromIndex, _array, index, toCopy);
		_count -= count;
	}

	/// <summary>
	/// Inserts a primitive at the specified index.
	/// </summary>
	public override void Insert(int index, T primitive)
	{
		if (index < 0 || index > _count)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		int newCount = _count + 1;
		if (newCount > _array.Size)
		{
			_array.Resize((int)((float)newCount * 2f));
		}
		_array.CopyTo(index, _array, index + 1, _count - index);
		_array[index] = primitive;
		_count = newCount;
	}

	/// <summary>
	/// Inserts a primitive at the specified index but does not initialize it.
	/// The allocated primitive will NOT be initialized and will contain undefined data.
	/// </summary>
	public void Insert(int index)
	{
		if (index < 0 || index > _count)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		int newCount = _count + 1;
		if (newCount > _array.Size)
		{
			_array.Resize((int)((float)newCount * 2f));
		}
		_array.CopyTo(index, _array, index + 1, _count - index);
		_count = newCount;
	}

	/// <summary>
	/// Inserts a primitive at the specified index but does not initialize it, returning a reference to it.
	/// The allocated primitive will NOT be initialized and will contain undefined data.
	/// </summary>
	public ref T RefInsert(int index)
	{
		if (index < 0 || index > _count)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		int newCount = _count + 1;
		if (newCount > _array.Size)
		{
			_array.Resize((int)((float)newCount * 2f));
		}
		_array.CopyTo(index, _array, index + 1, _count - index);
		_count = newCount;
		return ref _array.GetRef(index);
	}

	/// <summary>
	/// Inserts the specified primitives at the specified index.
	/// </summary>
	public void InsertRange(int index, T[] primitives)
	{
		if (index < 0 || index > _count)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		if (primitives == null)
		{
			throw new ArgumentNullException("primitives");
		}
		int newCount = _count + primitives.Length;
		if (newCount > _array.Size)
		{
			_array.Resize((int)((float)newCount * 2f));
		}
		_array.CopyTo(index, _array, index + primitives.Length, _count - index);
		_array.CopyFrom(index, primitives);
		_count = newCount;
	}

	/// <summary>
	/// Inserts the specified number primitives at the specified index but does not initialize them.
	/// The allocated primitives will NOT be initialized and will contain undefined data.
	/// </summary>
	public void InsertRange(int index, int count)
	{
		if (index < 0 || index > _count)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		if (count < 0)
		{
			throw new ArgumentOutOfRangeException("count");
		}
		int newCount = _count + count;
		if (newCount > _array.Size)
		{
			_array.Resize((int)((float)newCount * 2f));
		}
		_array.CopyTo(index, _array, index + count, _count - index);
		_count = newCount;
	}

	/// <summary>
	/// Replaces the specified range of primitives with the specified array of primitives.
	/// </summary>
	public void ReplaceRange(int index, int count, T[] primitives)
	{
		if (primitives == null)
		{
			throw new ArgumentNullException("primitives");
		}
		if (index < 0 || index > _count)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		if (count < 0 || index + count > _count)
		{
			throw new ArgumentOutOfRangeException("count");
		}
		int newCount = _count + primitives.Length - count;
		if (newCount > _array.Size)
		{
			_array.Resize((int)((float)newCount * 2f));
		}
		_array.CopyTo(index + count, _array, index + primitives.Length, _count - index - count);
		_array.CopyFrom(index, primitives);
		_count = newCount;
	}

	/// <summary>
	/// Removes all of the primitives in this GraphicsList.
	/// </summary>
	public override void Clear()
	{
		_count = 0;
	}

	/// <summary>
	/// Provides a hint to the graphics subsystem that the data in this GraphicsList is done being modified and thus now would be a good time to upload it to the GPU.
	/// Calling this has no semantic effect, but calling it well before this GraphicsList is actually rendered may improve performance.
	/// </summary>
	public void UploadHint()
	{
		_array.UploadHint();
	}

	/// <summary>
	/// Copies all the primitives in this GraphicsList to the specified GraphicsArray.
	/// </summary>
	public void CopyTo(GraphicsArray<T> array)
	{
		if (array == null)
		{
			throw new ArgumentNullException("array");
		}
		_array.CopyTo(array);
	}

	/// <summary>
	/// Copies all the primitives in this GraphicsList to the specified GraphicsArray.
	/// </summary>
	/// <param name="arrayIndex">The starting index in the specified GraphicsArray.</param>
	public void CopyTo(GraphicsArray<T> array, int arrayIndex)
	{
		if (array == null)
		{
			throw new ArgumentNullException("array");
		}
		_array.CopyTo(array, arrayIndex);
	}

	/// <summary>
	/// Copies a range of primitives in this GraphicsList to the specified GraphicsArray.
	/// </summary>
	/// <param name="index">The starting index in this GraphicsList of the range to copy.</param>
	/// <param name="array">The GraphicsArray to copy to. It must have a size that is greater than
	/// or equal to to count + bufIndex.</param>
	/// <param name="arrayIndex">The starting index in the specified GraphicsArray.</param>
	/// <param name="count">The number of primitives to copy.</param>
	public void CopyTo(int index, GraphicsArray<T> array, int arrayIndex, int count)
	{
		if (array == null)
		{
			throw new ArgumentNullException("array");
		}
		_array.CopyTo(index, array, arrayIndex, count);
	}

	/// <summary>
	/// Draws all of the primitives in this GraphicsList.
	/// </summary>
	public void Draw(GraphicsManager gfx)
	{
		Draw(gfx, 0, _count);
	}

	/// <summary>
	/// Draws the specified range of primitives.
	/// </summary>
	public void Draw(GraphicsManager gfx, int index, int count)
	{
		if (index < 0)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		if (count < 0)
		{
			throw new ArgumentOutOfRangeException("count");
		}
		if (index + count > _count)
		{
			throw new ArgumentException("Index of last primitive must not be past end of batch.");
		}
		gfx.Draw(_array, index, count);
		if (_array.PerformanceMode == PerformanceMode.DynamicStreaming)
		{
			_count = 0;
		}
	}

	/// <summary>
	/// If possible, reduces the length of the internal graphics array so that it is no larger than the number of primitives stored in this list.
	/// </summary>
	public void Trim()
	{
		_array.Resize(_count);
	}
}
