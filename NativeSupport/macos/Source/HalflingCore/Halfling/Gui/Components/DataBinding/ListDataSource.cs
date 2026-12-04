using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Halfling.Collections;

namespace Halfling.Gui.Components.DataBinding;

/// <summary>
/// A generic list type that implements the IDataSource interface so that it is usable as a GUI data binding source.
/// </summary>
public class ListDataSource<T> : ListBase<T>, IDataSource<T>, IEnumerable<T>, IEnumerable
{
	private readonly List<T> _list;

	private readonly bool _enableUpdateEvents;

	/// <summary>
	/// The property must be overridden by the derived class to return the number of
	/// items in the list.
	/// </summary>
	/// <value>The number of items in the list.</value>
	public override int Count => _list.Count;

	/// <summary>
	/// The indexer must be overridden by the derived class to get and set
	/// values of the list at a particular index.
	/// </summary>
	/// <param name="index">The index in the list to get or set an item at. The
	/// first item in the list has index 0, and the last has index Count-1.</param>
	/// <returns>The item at the given index.</returns>
	/// <exception cref="T:System.ArgumentOutOfRangeException"><paramref name="index" /> is
	/// less than zero or greater than or equal to Count.</exception>
	public override T this[int index]
	{
		get
		{
			return _list[index];
		}
		set
		{
			if (!object.Equals(value, _list[index]))
			{
				if (_enableUpdateEvents)
				{
					DataRangeUpdating?.Invoke(this, new DataRangeEventArgs(index, 1));
					_list[index] = value;
					DataRangeUpdated?.Invoke(this, new DataRangeEventArgs(index, 1));
				}
				else
				{
					RemoveAt(index);
					Insert(index, value);
				}
			}
		}
	}

	/// <summary>
	/// Invoked just before a range of data elements is about to be added to the collection.
	/// </summary>
	public event EventHandler<DataRangeEventArgs>? DataRangeAdding;

	/// <summary>
	/// Invoked when a range of data elements has been added to the collection.
	/// </summary>
	public event EventHandler<DataRangeEventArgs>? DataRangeAdded;

	/// <summary>
	/// Invoked when a range of data elements is about to be updated.
	/// </summary>
	public event EventHandler<DataRangeEventArgs>? DataRangeUpdating;

	/// <summary>
	/// Invoked when a range of data elements have been updates.
	/// </summary>
	public event EventHandler<DataRangeEventArgs>? DataRangeUpdated;

	/// <summary>
	/// Invoked when a range of data elements is about to be removed from the collection.
	/// </summary>
	public event EventHandler<DataRangeEventArgs>? DataRangeRemoving;

	/// <summary>
	/// Invoked when a range of data elements have been removed.
	/// </summary>
	public event EventHandler<DataRangeEventArgs>? DataRangeRemoved;

	/// <summary>
	/// Creates a new empty ListDataSource.
	/// </summary>
	/// <param name="enableUpdateEvents">
	/// If true, then changing an element with the indexor will invoke the DataRangeUpdating and DataRangeUpdated events.
	/// If false, then changing an element with the indexor will effectively remove the existing element and add the new element in its place.
	/// </param>
	public ListDataSource(bool enableUpdateEvents = true)
	{
		_list = new List<T>();
		_enableUpdateEvents = enableUpdateEvents;
	}

	/// <summary>
	/// Creates a new ListDataSource initialized with items from the specified collection.
	/// </summary>
	/// <param name="enableUpdateEvents">
	/// If true, then changing an element with the indexor will invoke the DataRangeUpdating and DataRangeUpdated events.
	/// If false, then changing an element with the indexor will effectively remove the existing element and add the new element in its place.
	/// </param>
	public ListDataSource(IEnumerable<T> collection, bool enableUpdateEvents = true)
	{
		_list = new List<T>(collection);
		_enableUpdateEvents = enableUpdateEvents;
	}

	/// <summary>
	/// Creates a new empty ListDataSource with the specified initial capacity.
	/// </summary>
	/// <param name="enableUpdateEvents">
	/// If true, then changing an element with the indexor will invoke the DataRangeUpdating and DataRangeUpdated events.
	/// If false, then changing an element with the indexor will effectively remove the existing element and add the new element in its place.
	/// </param>
	public ListDataSource(int capacity, bool enableUpdateEvents = true)
	{
		_list = new List<T>(capacity);
		_enableUpdateEvents = enableUpdateEvents;
	}

	/// <summary>
	/// Adds an item to the end of the list. This method is equivalent to calling:
	/// <code>Insert(Count, item)</code>
	/// </summary>
	/// <param name="item">The item to add to the list.</param>
	public override void Add(T item)
	{
		Insert(Count, item);
	}

	/// <summary>
	/// Adds the specified range of items to this collection.
	/// </summary>
	public override void AddRange(IEnumerable<T> items)
	{
		InsertRange(Count, items);
	}

	/// <summary>
	/// This method must be overridden by the derived class to insert a new
	/// item at the given index.
	/// </summary>
	/// <param name="index">The index in the list to insert the item at. After the
	/// insertion, the inserted item is located at this index. The
	/// first item in the list has index 0.</param>
	/// <param name="item">The item to insert at the given index.</param>
	/// <exception cref="T:System.ArgumentOutOfRangeException"><paramref name="index" /> is
	/// less than zero or greater than Count.</exception>
	public override void Insert(int index, T item)
	{
		DataRangeAdding?.Invoke(this, new DataRangeEventArgs(index, 1));
		_list.Insert(index, item);
		DataRangeAdded?.Invoke(this, new DataRangeEventArgs(index, 1));
	}

	/// <summary>
	/// Inserts the specified items at the specified index.
	/// </summary>
	public override void InsertRange(int index, IEnumerable<T> items)
	{
		int count = (items as ICollection<T>)?.Count ?? items.Count();
		if (count > 0)
		{
			DataRangeAdding?.Invoke(this, new DataRangeEventArgs(index, count));
			_list.InsertRange(index, items);
			DataRangeAdded?.Invoke(this, new DataRangeEventArgs(index, count));
		}
	}

	/// <summary>
	/// Searches the list for the first item that compares equal to <paramref name="item" />.
	/// If one is found, it is removed. Otherwise, the list is unchanged.
	/// </summary>
	/// <remarks>Equality in the list is determined by the default sense of
	/// equality for T. If T implements IComparable&lt;T&gt;, the
	/// Equals method of that interface is used to determine equality. Otherwise,
	/// Object.Equals is used to determine equality.</remarks>
	/// <param name="item">The item to remove from the list.</param>
	/// <returns>True if an item was found and removed that compared equal to
	/// <paramref name="item" />. False if no such item was in the list.</returns>
	public override bool Remove(T item)
	{
		int index = _list.IndexOf(item);
		if (index >= 0)
		{
			RemoveAt(index);
			return true;
		}
		return false;
	}

	/// <summary>
	/// This method must be overridden by the derived class to remove the
	/// item at the given index.
	/// </summary>
	/// <param name="index">The index in the list to remove the item at. The
	/// first item in the list has index 0.</param>
	/// <exception cref="T:System.ArgumentOutOfRangeException"><paramref name="index" /> is
	/// less than zero or greater than or equal to Count.</exception>
	public override void RemoveAt(int index)
	{
		DataRangeRemoving?.Invoke(this, new DataRangeEventArgs(index, 1));
		_list.RemoveAt(index);
		DataRangeRemoved?.Invoke(this, new DataRangeEventArgs(index, 1));
	}

	/// <summary>
	/// Removes the items within the specified range.
	/// </summary>
	/// <param name="index">The index of the first item to remove.</param>
	/// <param name="count">The number of items to remove.</param>
	public override void RemoveRange(int index, int count)
	{
		if (count < 0)
		{
			throw new ArgumentOutOfRangeException("count");
		}
		if (count > 0)
		{
			DataRangeRemoved?.Invoke(this, new DataRangeEventArgs(index, count));
			_list.RemoveRange(index, count);
			DataRangeRemoving?.Invoke(this, new DataRangeEventArgs(index, count));
		}
	}

	/// <summary>
	/// This method must be overridden by the derived class to empty the list
	/// of all items.
	/// </summary>
	public override void Clear()
	{
		int prevCount = _list.Count;
		DataRangeRemoving?.Invoke(this, new DataRangeEventArgs(0, prevCount));
		_list.Clear();
		DataRangeRemoved?.Invoke(this, new DataRangeEventArgs(0, prevCount));
	}

	/// <summary>
	/// Unsubscribes all subscribers to this ListDataSource's events.
	/// </summary>
	public void ClearSubscribers()
	{
		DataRangeAdding = null;
		DataRangeAdded = null;
		DataRangeUpdating = null;
		DataRangeUpdated = null;
		DataRangeRemoving = null;
		DataRangeRemoved = null;
	}

	/// <summary>
	/// Provides a read-only view of this list.
	/// </summary>
	public new virtual ReadOnlyCollection<T> AsReadOnly()
	{
		return _list.AsReadOnly();
	}

	/// <summary>
	/// Triggers the DataRangeUpdating and DataRangeUpdated events for the specified index.
	/// </summary>
	public void TriggerUpdate(int index)
	{
		if (index < 0 || index >= Count)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		DataRangeUpdating?.Invoke(this, new DataRangeEventArgs(index, 1));
		DataRangeUpdated?.Invoke(this, new DataRangeEventArgs(index, 1));
	}

	/// <summary>
	/// Triggers the DataRangeUpdating and DataRangeUpdated events for the specified index range.
	/// </summary>
	public void TriggerUpdate(int startIndex, int count)
	{
		if (startIndex < 0 || startIndex >= Count)
		{
			throw new ArgumentOutOfRangeException("startIndex");
		}
		if (count < 0 || startIndex + count > Count)
		{
			throw new ArgumentOutOfRangeException("count");
		}
		if (count > 0)
		{
			DataRangeUpdating?.Invoke(this, new DataRangeEventArgs(startIndex, count));
			DataRangeUpdated?.Invoke(this, new DataRangeEventArgs(startIndex, count));
		}
	}
}
