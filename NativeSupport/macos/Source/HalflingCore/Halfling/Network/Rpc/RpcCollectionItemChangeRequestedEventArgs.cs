namespace Halfling.Network.Rpc;

/// <summary>
/// Stores data for an event fired when a change to an RPC-based collection has been requested.
/// </summary>
public class RpcCollectionItemChangeRequestedEventArgs<TItem> : RpcCollectionChangeRequestedEventArgs
{
	/// <summary>
	/// Gets or sets the item that to be added to or removed from the collection.
	/// If this property is set, then the item being added or removed will be modified for all clients and server.
	/// </summary>
	public TItem Item { get; set; }

	/// <summary>
	/// Creates a new RpcCollectionChangeRequestedEventArgs.
	/// </summary>
	public RpcCollectionItemChangeRequestedEventArgs(TItem item, RpcInfo rpcInfo, bool defaultAcceptRequest = true)
		: base(rpcInfo, defaultAcceptRequest)
	{
		Item = item;
	}
}
