using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Halfling.Collections;

/// <summary>
/// Stores a collection of weakly-referenced objects, allowing the objects
/// in this collection to be garbage-collected. Garbage-collected objects
/// will be immediately removed from the collection.
/// </summary>
public class WeakCollection<T> : ICollection<T>, IEnumerable<T>, IEnumerable, IDisposable where T : class
{
	/// <summary>
	/// Enumerates through the living objects in a WeakCollection.s
	/// </summary>
	public struct Enumerator : IEnumerator<T>, IEnumerator, IDisposable
	{
		private readonly WeakCollection<T> _collection;

		private int _index;

		private uint _version;

		private T? _current;

		/// <summary>
		/// Gets the element in the collection at the current position of the enumerator.
		/// </summary>
		/// <returns>The element in the collection at the current position of the enumerator.</returns>
		public readonly T Current
		{
			get
			{
				if (_current == null)
				{
					throw new InvalidOperationException("No current element.");
				}
				return _current;
			}
		}

		/// <summary>
		/// Gets the current element in the collection.
		/// </summary>
		/// <returns>The current element in the collection.</returns>
		object IEnumerator.Current => Current;

		/// <summary>
		/// Creates a new Enumerator that enumerates the living objects in the specified WeakCollection.
		/// </summary>
		public Enumerator(WeakCollection<T> collection)
		{
			if (collection == null)
			{
				throw new ArgumentNullException("collection");
			}
			_collection = collection;
			_index = 0;
			_version = collection._version;
			_current = null;
		}

		/// <summary>
		/// Does nothing.
		/// </summary>
		public void Dispose()
		{
		}

		/// <summary>
		/// Advances the enumerator to the next element of the collection.
		/// </summary>
		/// <returns>true if the enumerator was successfully advanced to the next element; false if the enumerator has passed the end of the collection.</returns>
		/// <exception cref="T:System.InvalidOperationException">The collection was modified after the enumerator was created. </exception>
		public bool MoveNext()
		{
			if (_version != _collection._version)
			{
				throw new InvalidOperationException("WeakCollection was modified while it was being enumerated. This can happen when calling almost any method on the WeakCollection due to purging.");
			}
			if (_collection._disposed)
			{
				throw new ObjectDisposedException("WeakCollection");
			}
			while (_index < _collection._handles.Count)
			{
				GCHandle handle = _collection._handles[_index];
				object target = handle.Target;
				if (target == null)
				{
					handle.Free();
					_collection._handles.RemoveAt(_index);
					_collection._countAfterLastPurge--;
					_collection._version++;
					_version++;
					continue;
				}
				_index++;
				_current = (T)target;
				return true;
			}
			_current = null;
			return false;
		}

		/// <summary>
		/// Sets the enumerator to its initial position, which is before the first element in the collection.
		/// </summary>
		/// <exception cref="T:System.InvalidOperationException">The collection was modified after the enumerator was created. </exception>
		public void Reset()
		{
			if (_collection._disposed)
			{
				throw new ObjectDisposedException("WeakCollection");
			}
			_index = 0;
			_version = _collection._version;
			_current = null;
		}
	}

	private readonly List<GCHandle> _handles;

	private readonly bool _trackResurrection;

	private int _countAfterLastPurge;

	private uint _version;

	private bool _disposed;

	int ICollection<T>.Count
	{
		get
		{
			throw new NotSupportedException("The exact number of living objects in a WeakCollection can never be ascertained. Call GetCount() to get an approximate count of objects.");
		}
	}

	bool ICollection<T>.IsReadOnly => false;

	/// <summary>
	/// Creates a new WeakCollection.
	/// </summary>
	/// <param name="capacity">The initial number of objects that the WeakCollection can hold before resizing.</param>
	/// <param name="trackResurrection">If true, the object continues to be tracked even after it is finalized.</param>
	public WeakCollection(int capacity = 8, bool trackResurrection = false)
	{
		if (capacity <= 0)
		{
			throw new ArgumentOutOfRangeException("capacity");
		}
		_handles = new List<GCHandle>(capacity);
		_trackResurrection = trackResurrection;
	}

	/// <summary>
	/// Frees the handles allocated for this WeakCollection.
	/// </summary>
	~WeakCollection()
	{
		Dispose();
	}

	/// <summary>
	/// Releases the GCHandles used to weakly track the contained objects.
	/// </summary>
	public void Dispose()
	{
		if (!_disposed)
		{
			for (int i = 0; i < _handles.Count; i++)
			{
				_handles[i].Free();
			}
			_disposed = true;
			GC.SuppressFinalize(this);
		}
	}

	/// <summary>
	/// Returns the approximate number of objects stored in this WeakCollection.
	/// This will never be less than the actual number of living objects, but may
	/// be larger if some objects have been garbage-collected.
	/// </summary>
	/// <param name="purge">
	/// If true, any garbage-collected objects will be purged before returning a value.
	/// Even if this is true, this method may still return a higher-than-living value
	/// if any objects are garbage-collected while this method is executing.
	/// </param>
	public int GetCount(bool purge)
	{
		if (_disposed)
		{
			throw new ObjectDisposedException("WeakCollection");
		}
		if (purge)
		{
			Purge();
		}
		return _handles.Count;
	}

	/// <summary>
	/// Adds the specified object to this WeakCollection.
	/// </summary>
	/// <remarks>
	/// This will occasionally purge the tracking memory for any garbage-collected objects.
	/// </remarks>
	public void Add(T obj)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		if (_disposed)
		{
			throw new ObjectDisposedException("WeakCollection");
		}
		if (_handles.Count == _handles.Capacity || _handles.Count + 1 > _countAfterLastPurge * 2)
		{
			Purge();
		}
		GCHandleType handleType = (_trackResurrection ? GCHandleType.WeakTrackResurrection : GCHandleType.Weak);
		GCHandle handle = GCHandle.Alloc(obj, handleType);
		_handles.Add(handle);
		_version++;
	}

	/// <summary>
	/// Removes one occurrence of the specified object from this WeakCollection.
	/// </summary>
	/// <returns>True if the specified object was found and thus was removed.</returns>
	/// <remarks>
	/// This will automatically purge some objects as the collection is iterated while searching for the passed object.
	/// </remarks>
	public bool Remove(T obj)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		if (_disposed)
		{
			throw new ObjectDisposedException("WeakCollection");
		}
		int index = IndexOf(obj);
		if (index >= 0)
		{
			_handles[index].Free();
			_handles.RemoveAt(index);
			_countAfterLastPurge--;
			_version++;
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes all objects from this WeakCollection.
	/// </summary>
	public void Clear()
	{
		if (_disposed)
		{
			throw new ObjectDisposedException("WeakCollection");
		}
		for (int i = 0; i < _handles.Count; i++)
		{
			_handles[i].Free();
		}
		_handles.Clear();
		_countAfterLastPurge = 0;
		_version++;
	}

	/// <summary>
	/// Returns whether this WeakCollection contains the specified object.
	/// </summary>
	/// <remarks>
	/// This will automatically purge some objects as the collection is iterated while searching for the passed object.
	/// </remarks>
	public bool Contains(T obj)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		if (_disposed)
		{
			throw new ObjectDisposedException("WeakCollection");
		}
		return IndexOf(obj) >= 0;
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the living objects in this WeakCollection.
	/// </summary>
	/// <remarks>
	/// This will purge the tracking memory for any garbage-collected objects as they are iterated.
	/// </remarks>
	public Enumerator GetEnumerator()
	{
		if (_disposed)
		{
			throw new ObjectDisposedException("WeakCollection");
		}
		return new Enumerator(this);
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the living objects in this WeakCollection.
	/// </summary>
	/// <remarks>
	/// This will purge the tracking memory for any garbage-collected objects as they are iterated.
	/// </remarks>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the living objects in this WeakCollection.
	/// </summary>
	/// <remarks>
	/// This will purge the tracking memory for any garbage-collected objects as they are iterated.
	/// </remarks>
	IEnumerator<T> IEnumerable<T>.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Copies the living objects stored in this WeakCollection to the specified array.
	/// </summary>
	/// <remarks>
	/// This will purge the tracking memory for any garbage-collected objects.
	/// </remarks>
	/// <returns>The number of living objects that were copied into the array.</returns>
	public int CopyTo(T[] array, int arrayIndex)
	{
		if (array == null)
		{
			throw new ArgumentNullException("array");
		}
		if (arrayIndex < 0)
		{
			throw new ArgumentOutOfRangeException("arrayIndex");
		}
		if (_disposed)
		{
			throw new ObjectDisposedException("WeakCollection");
		}
		bool purged = false;
		int i = 0;
		while (i < _handles.Count)
		{
			GCHandle handle = _handles[i];
			object target = handle.Target;
			if (target == null)
			{
				handle.Free();
				_handles.RemoveAt(i);
				purged = true;
				continue;
			}
			if (arrayIndex >= array.Length)
			{
				if (purged)
				{
					_version++;
				}
				throw new ArgumentOutOfRangeException("arrayIndex");
			}
			array[arrayIndex++] = (T)target;
			i++;
		}
		_countAfterLastPurge = _handles.Count;
		if (purged)
		{
			_version++;
		}
		return _handles.Count;
	}

	/// <summary>
	/// Copies the living objects stored in this WeakCollection to the specified array.
	/// </summary>
	/// <remarks>
	/// This will purge the tracking memory for any garbage-collected objects.
	/// </remarks>
	void ICollection<T>.CopyTo(T[] array, int arrayIndex)
	{
		CopyTo(array, arrayIndex);
	}

	/// <summary>
	/// Removes any memory allocated for tracking objects that have been collected and are no longer alive.
	/// </summary>
	public void Purge()
	{
		if (_disposed)
		{
			throw new ObjectDisposedException("WeakCollection");
		}
		bool purged = false;
		int i = 0;
		while (i < _handles.Count)
		{
			GCHandle handle = _handles[i];
			if (handle.Target == null)
			{
				handle.Free();
				_handles.RemoveAt(i);
				purged = true;
			}
			else
			{
				i++;
			}
		}
		_countAfterLastPurge = _handles.Count;
		if (purged)
		{
			_version++;
		}
	}

	/// <summary>
	/// Returns the index of the specified object in the _handles list.
	/// Returns -1 if the object wasn't found.
	/// Purges the handles as they are iterated, until the object is found.
	/// </summary>
	private int IndexOf(T obj)
	{
		bool purged = false;
		int i = 0;
		while (i < _handles.Count)
		{
			GCHandle handle = _handles[i];
			object target = handle.Target;
			if (object.Equals(target, obj))
			{
				return i;
			}
			if (target == null)
			{
				handle.Free();
				_handles.RemoveAt(i);
				_countAfterLastPurge--;
				purged = true;
			}
			else
			{
				i++;
			}
		}
		if (purged)
		{
			_version++;
		}
		return -1;
	}
}
