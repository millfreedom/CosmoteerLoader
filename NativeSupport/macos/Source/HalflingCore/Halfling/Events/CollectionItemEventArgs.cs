using System;

namespace Halfling.Events;

/// <summary>
/// Stores data for an event that is signalled when an item is added to or removed from a collection.
/// </summary>
public class CollectionItemEventArgs<TItem> : EventArgs
{
	/// <summary>
	/// Gets the item that was added to or removed from the collection.
	/// </summary>
	public TItem Item { get; }

	/// <summary>
	/// Creates a new CollectionItemEventArgs.
	/// </summary>
	public CollectionItemEventArgs(TItem item)
	{
		Item = item;
	}
}
