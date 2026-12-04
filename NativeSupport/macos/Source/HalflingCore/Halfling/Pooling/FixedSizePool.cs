using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;

namespace Halfling.Pooling;

/// <summary>
/// Stores a fixed-size pool of objects. Once the pool is full, no more objects can be added.
/// </summary>
public class FixedSizePool<T> where T : class
{
	private readonly T?[] _objects;

	private volatile int _nextAvailableIndex = -1;

	private int _count;

	/// <summary>
	/// Gets the number of objects this pool can hold.
	/// </summary>
	public int Capacity => _objects.Length;

	/// <summary>
	/// Gets the number of objects current in this pool.
	/// </summary>
	public int Count => _count;

	/// <summary>
	/// Creates a new FixedSizePool with the specified capacity.
	/// </summary>
	public FixedSizePool(int capacity)
	{
		_objects = new T[capacity];
	}

	/// <summary>
	/// Creates a new FixedSizePool with the specified capacity and initialized by taking all available objects from the specified pool.
	/// </summary>
	public FixedSizePool(FixedSizePool<T> takeFrom)
		: this(takeFrom.Capacity * 2)
	{
		T obj;
		while (takeFrom.TryTake(out obj))
		{
			int index = ++_nextAvailableIndex;
			if (index >= _objects.Length)
			{
				Array.Resize(ref _objects, _objects.Length * 2);
			}
			_objects[index] = obj;
			_count++;
		}
	}

	/// <summary>
	/// Attempts to retrieve an object from the pool without removing it.
	/// </summary>
	/// <returns>True if the pool had an object in it, otherwise false.</returns>
	public bool TryPeek([MaybeNullWhen(false)] out T obj)
	{
		SpinWait sw = default;
		while (true)
		{
			int index = _nextAvailableIndex;
			if (index < 0)
			{
				obj = null;
				return false;
			}
			if ((obj = _objects[index]) != null)
			{
				break;
			}
			sw.SpinOnce(-1);
		}
		return true;
	}

	/// <summary>
	/// Attempts to take an object from the pool.
	/// </summary>
	/// <returns>True if the pool had an object to take, otherwise false.</returns>
	public bool TryTake([MaybeNullWhen(false)] out T obj)
	{
		int index;
		do
		{
			index = _nextAvailableIndex;
		}
		while (index >= 0 && Interlocked.CompareExchange(ref _nextAvailableIndex, index - 1, index) != index);
		if (index >= 0)
		{
			SpinWait sw = default;
			while ((obj = Interlocked.Exchange(ref _objects[index], null)) == null)
			{
				sw.SpinOnce(-1);
			}
			Interlocked.Decrement(ref _count);
			return true;
		}
		obj = null;
		return false;
	}

	/// <summary>
	/// Attempts to put the specified object into the pool.
	/// </summary>
	/// <returns>True if the pool had capacity for the specified object.</returns>
	public bool TryPut(T obj)
	{
		int index;
		do
		{
			index = _nextAvailableIndex;
		}
		while (index < _objects.Length - 1 && Interlocked.CompareExchange(ref _nextAvailableIndex, index + 1, index) != index);
		index++;
		if (index < _objects.Length)
		{
			SpinWait sw = default;
			while (Interlocked.CompareExchange(ref _objects[index], obj, null) != null)
			{
				sw.SpinOnce(-1);
			}
			Interlocked.Increment(ref _count);
			return true;
		}
		return false;
	}
}
