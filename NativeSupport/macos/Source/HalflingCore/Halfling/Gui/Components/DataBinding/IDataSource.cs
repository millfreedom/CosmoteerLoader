using System;
using System.Collections;
using System.Collections.Generic;

namespace Halfling.Gui.Components.DataBinding;

/// <summary>
/// Exposes events and properties that allow a collection to be used as a dynamic data source for a DataBinder.
/// </summary>
public interface IDataSource<out TData> : IEnumerable<TData>, IEnumerable
{
	/// <summary>
	/// Gets the total number of data elements in the collection.
	/// </summary>
	int Count { get; }

	/// <summary>
	/// Gets the data element at the specified index.
	/// </summary>
	TData this[int index] { get; }

	/// <summary>
	/// Invoked just before a range of data elements is about to be added to the collection.
	/// </summary>
	event EventHandler<DataRangeEventArgs> DataRangeAdding;

	/// <summary>
	/// Invoked when a range of data elements has been added to the collection.
	/// </summary>
	event EventHandler<DataRangeEventArgs> DataRangeAdded;

	/// <summary>
	/// Invoked when a range of data elements is about to be updated.
	/// </summary>
	event EventHandler<DataRangeEventArgs> DataRangeUpdating;

	/// <summary>
	/// Invoked when a range of data elements have been updates.
	/// </summary>
	event EventHandler<DataRangeEventArgs> DataRangeUpdated;

	/// <summary>
	/// Invoked when a range of data elements is about to be removed from the collection.
	/// </summary>
	event EventHandler<DataRangeEventArgs> DataRangeRemoving;

	/// <summary>
	/// Invoked when a range of data elements have been removed.
	/// </summary>
	event EventHandler<DataRangeEventArgs> DataRangeRemoved;
}
