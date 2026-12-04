namespace Halfling.Events;

/// <summary>
/// Stores data for an event that is signalled when an item is added to or removed from an indexed collection.
/// </summary>
public class IndexedCollectionItemEventArgs<TItem> : CollectionItemEventArgs<TItem>
{
	/// <summary>
	/// Gets the index of the item that was added to or removed from the collection.
	/// </summary>
	public int Index { get; }

	/// <summary>
	/// Creates a new IndexedCollectionItemEventArgs.
	/// </summary>
	public IndexedCollectionItemEventArgs(TItem item, int index)
		: base(item)
	{
		Index = index;
	}
}
