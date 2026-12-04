using System;

namespace Halfling.Network.Rpc;

/// <summary>
/// Contains various RPC-related utility methods.
/// </summary>
public static class RpcTools
{
	/// <summary>
	/// Returns whether an RPC can be called locally.
	/// </summary>
	public static bool IsLocallyCallable(RpcAccessibility accessibility, RpcManager manager)
	{
		if (manager == null)
		{
			throw new ArgumentNullException("manager");
		}
		if (((accessibility & RpcAccessibility.Server) == 0 || !manager.IsServer) && ((accessibility & RpcAccessibility.Clients) == 0 || manager.IsServer) && ((accessibility & RpcAccessibility.Owner) == 0 || !manager.IsOwner))
		{
			if ((accessibility & RpcAccessibility.Slaves) != 0)
			{
				return !manager.IsOwner;
			}
			return false;
		}
		return true;
	}

	/// <summary>
	/// Returns whether this RPC is callable by the specified sender.
	/// </summary>
	public static bool IsCallableBy(MessengerID senderID, RpcAccessibility accessibility, RpcManager manager)
	{
		if (manager == null)
		{
			throw new ArgumentNullException("manager");
		}
		if (manager.IsServer)
		{
			if (((accessibility & RpcAccessibility.Server) == 0 || !(senderID == manager.Messenger.UniqueID)) && ((accessibility & RpcAccessibility.Clients) == 0 || !(senderID != manager.Messenger.UniqueID)) && ((accessibility & RpcAccessibility.Owner) == 0 || !(senderID == (manager.OwnerID ?? manager.Messenger.UniqueID))))
			{
				if ((accessibility & RpcAccessibility.Slaves) != 0)
				{
					return senderID != (manager.OwnerID ?? manager.Messenger.UniqueID);
				}
				return false;
			}
			return true;
		}
		if (((accessibility & RpcAccessibility.Server) == 0 || !(senderID != manager.Messenger.UniqueID)) && (accessibility & RpcAccessibility.Clients) == 0)
		{
			if ((accessibility & RpcAccessibility.Owner) == 0)
			{
				goto IL_011d;
			}
			if (manager.OwnerID.HasValue || !(senderID != manager.Messenger.UniqueID))
			{
				MessengerID value = senderID;
				MessengerID? ownerID = manager.OwnerID;
				if (!(value == ownerID))
				{
					goto IL_011d;
				}
			}
		}
		return true;
		IL_011d:
		if ((accessibility & RpcAccessibility.Clients) != 0)
		{
			if (manager.OwnerID.HasValue)
			{
				MessengerID value = senderID;
				MessengerID? ownerID = manager.OwnerID;
				return value == ownerID;
			}
			return true;
		}
		return false;
	}
}
