using System;
using System.Collections;
using System.Collections.Generic;

namespace Halfling.Gui.Components.DataBinding;

/// <summary>
/// Wraps an existing IList collection to implement the IDataSource interface usable by a DataBinder.
/// The IDataSource events must be invoked manually, or the wrapped collection must never change.
/// </summary>
public class DataSourceWrapper<TData> : IDataSource<TData>, IEnumerable<TData>, IEnumerable
{
	private readonly IList<TData> _list;

	/// <summary>
	/// Gets the total number of data elements in the collection.
	/// </summary>
	public int Count => _list.Count;

	/// <summary>
	/// Gets the data element at the specified index.
	/// </summary>
	public TData this[int index] => _list[index];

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
	/// Wraps the specified IList collection into an IDataSource usable by a DataBinder.
	/// </summary>
	public DataSourceWrapper(IList<TData> list)
	{
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		_list = list;
	}

	/// <summary>
	/// Must be called before elements are added to the wrapped IList.
	/// </summary>
	public void OnDataRangeAdding(int startIndex, int count)
	{
		DataRangeAdding?.Invoke(this, new DataRangeEventArgs(startIndex, count));
	}

	/// <summary>
	/// Must be called after elements are added to the wrapped IList.
	/// </summary>
	public void OnDataRangeAdded(int startIndex, int count)
	{
		DataRangeAdded?.Invoke(this, new DataRangeEventArgs(startIndex, count));
	}

	/// <summary>
	/// Must be called before elements in the wrapped IList are updated.
	/// </summary>
	public void OnDataRangeUpdating(int startIndex, int count)
	{
		DataRangeUpdating?.Invoke(this, new DataRangeEventArgs(startIndex, count));
	}

	/// <summary>
	/// Must be called after elements in the wrapped IList are updated.
	/// </summary>
	public void OnDataRangeUpdated(int startIndex, int count)
	{
		DataRangeUpdated?.Invoke(this, new DataRangeEventArgs(startIndex, count));
	}

	/// <summary>
	/// Must be called before elements in the wrapped IList are removed.
	/// </summary>
	public void OnDataRangeRemoving(int startIndex, int count)
	{
		DataRangeRemoving?.Invoke(this, new DataRangeEventArgs(startIndex, count));
	}

	/// <summary>
	/// Must be called after elements in the wrapped IList are removed.
	/// </summary>
	public void OnDataRangeRemoved(int startIndex, int count)
	{
		DataRangeRemoved?.Invoke(this, new DataRangeEventArgs(startIndex, count));
	}

	/// <summary>
	/// Returns an enumerator that iterates through the collection.
	/// </summary>
	/// <returns>An enumerator that can be used to iterate through the collection.</returns>
	public IEnumerator<TData> GetEnumerator()
	{
		return _list.GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through a collection.
	/// </summary>
	/// <returns>An <see cref="T:System.Collections.IEnumerator" /> object that can be used to iterate through the collection.</returns>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return ((IEnumerable)_list).GetEnumerator();
	}
}
