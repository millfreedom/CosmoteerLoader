namespace Halfling.Network.Rpc;

/// <summary>
/// Stores data for an event fired when a change to an index of an RPC-based collection has been requested.
/// </summary>
public class RpcIndexedCollectionChangeRequestedEventArgs<TItem> : RpcCollectionItemChangeRequestedEventArgs<TItem>
{
	/// <summary>
	/// Gets or sets the index of the item that will be modified.
	/// If this property is set, then the index will be modified for all clients and server.
	/// </summary>
	public int Index { get; set; }

	/// <summary>
	/// Creates a new RpcIndexedCollectionChangeRequestedEventArgs.
	/// </summary>
	public RpcIndexedCollectionChangeRequestedEventArgs(TItem item, RpcInfo info, int index, bool defaultAcceptRequest = true)
		: base(item, info, defaultAcceptRequest)
	{
		Index = index;
	}
}
