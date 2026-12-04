using System;

namespace Halfling.Network.Rpc;

/// <summary>
/// Stores data for an event fired when a change to an RPC-based collection has been requested.
/// </summary>
public class RpcCollectionChangeRequestedEventArgs : EventArgs
{
	/// <summary>
	/// Gets or sets whether the request to modify the collection should be accepted. The default is true.
	/// </summary>
	public bool AcceptRequest { get; set; }

	/// <summary>
	/// Contains metadata about the RPC call made to add or remove the item.
	/// </summary>
	public RpcInfo RpcInfo { get; }

	/// <summary>
	/// Creates a new RpcCollectionChangeRequestedEventArgs.
	/// </summary>
	public RpcCollectionChangeRequestedEventArgs(RpcInfo rpcInfo, bool defaultAcceptRequest = true)
	{
		AcceptRequest = defaultAcceptRequest;
		RpcInfo = rpcInfo;
	}
}
