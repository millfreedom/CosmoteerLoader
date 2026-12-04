using System.Collections.Generic;

namespace Halfling.Network.Rpc;

/// <summary>
/// A list whose contents and order are persisted using RPC calls.
/// </summary>
public class RpcList<TItem> : RpcListWrapper<TItem, List<TItem>>
{
	/// <summary>
	/// Creates a new RpcList.
	/// </summary>
	/// <param name="accessibility">Which Messengers have the right to request that the list be modified.</param>
	public RpcList(RpcAccessibility accessibility = RpcAccessibility.All)
		: base(new List<TItem>(), accessibility)
	{
	}
}
