using System;
using System.Collections;
using System.Collections.Generic;
using Halfling.Events;
using Halfling.Serialization;

namespace Halfling.Network.Rpc;

/// <summary>
/// Wraps a single ICollection object whose contents is persisted using RPC calls.
/// </summary>
public class RpcCollectionWrapper<TItem> : RpcCollectionWrapper<TItem, ICollection<TItem>>
{
	/// <summary>
	/// Creates a new RpcCollectionWrapper.
	/// </summary>
	/// <param name="collection">The backing collection used to store actual items.</param>
	/// <param name="accessibility">Which Messengers have the right to request that the collection be modified.</param>
	public RpcCollectionWrapper(ICollection<TItem> collection, RpcAccessibility accessibility = RpcAccessibility.All)
		: base(collection, accessibility)
	{
	}
}
/// <summary>
/// Wraps a single ICollection object whose contents is persisted using RPC calls.
/// </summary>
public class RpcCollectionWrapper<TItem, TCollection> : ICollection<TItem>, IEnumerable<TItem>, IEnumerable, IAfterRegisterRpcs where TCollection : ICollection<TItem>
{
	private RpcManager? _manager;

	/// <summary>
	/// Sends a request to add an item to the collection.
	/// </summary>
	[RpcInvoker("1")]
	private RpcActionInvoker<TItem>? _requestAddRpc;

	/// <summary>
	/// Sends an added item to all connections.
	/// </summary>
	[RpcInvoker("2")]
	private RpcActionInvoker<TItem>? _addItemRpc;

	/// <summary>
	/// Sends a request to remove an item from the collection.
	/// </summary>
	[RpcInvoker("3")]
	private RpcActionInvoker<TItem>? _requestRemoveRpc;

	/// <summary>
	/// Removes an item from all connections.
	/// </summary>
	[RpcInvoker("4")]
	private RpcActionInvoker<TItem>? _removeItemRpc;

	/// <summary>
	/// Sends a request to clear the entire collection.
	/// </summary>
	[RpcInvoker("5")]
	private RpcActionInvoker? _requestClearRpc;

	/// <summary>
	/// Clears the collection on all connections.
	/// </summary>
	[RpcInvoker("6")]
	private RpcActionInvoker? _clearRpc;

	/// <summary>
	/// Gets which Messengers have the right to modify the collection.
	/// </summary>
	public RpcAccessibility Accessibility { get; }

	/// <summary>
	/// Gets the number of items currently in the collection.
	/// </summary>
	public int Count => BackingCollection.Count;

	/// <summary>
	/// Gets the collection wrapped by this RpcCollectionWrapper.
	/// </summary>
	[Serialize(Alias = "")]
	public TCollection BackingCollection { get; protected set; }

	/// <summary>
	/// Returns true to indicate that the Add, Remove, and Clear methods of the ICollection interface cannot be called.
	/// </summary>
	bool ICollection<TItem>.IsReadOnly => true;

	/// <summary>
	/// Invoked only by the owner when a request to add an item to the collection has been received.
	/// By handling this event it is possible for the owner to reject the add request.
	/// </summary>
	public event EventHandler<RpcCollectionItemChangeRequestedEventArgs<TItem>>? AddRequested;

	/// <summary>
	/// Invoked only by the owner when a request to remove an item from the collection bas been received.
	/// By handling this event it is possible for the owner to reject the remove request.
	/// </summary>
	public event EventHandler<RpcCollectionItemChangeRequestedEventArgs<TItem>>? RemoveRequested;

	/// <summary>
	/// Invoked only by the owner when a request to clear the entire collection has been received.
	/// By handling this event it is possible for the owner to reject the clear request.
	/// The Item property of the event args will be null or the default value.
	/// </summary>
	public event EventHandler<RpcCollectionChangeRequestedEventArgs>? ClearRequested;

	/// <summary>
	/// Invoked when an item has been added to the collection.
	/// </summary>
	public event EventHandler<CollectionItemEventArgs<TItem>>? ItemAdded;

	/// <summary>
	/// Invoked when an item has been removed from the collection.
	/// </summary>
	public event EventHandler<CollectionItemEventArgs<TItem>>? ItemRemoved;

	/// <summary>
	/// Creates a new RpcCollectionWrapper.
	/// </summary>
	/// <param name="collection">The backing collection used to store actual items.</param>
	/// <param name="accessibility">Which Messengers have the right to request that the collection be modified.</param>
	public RpcCollectionWrapper(TCollection collection, RpcAccessibility accessibility = RpcAccessibility.All)
	{
		if (collection == null)
		{
			throw new ArgumentNullException("collection");
		}
		BackingCollection = collection;
		Accessibility = accessibility;
	}

	/// <summary>
	/// Requests from the owner that the specified item should be added to the collection.
	/// </summary>
	public void RequestAdd(TItem item)
	{
		if (_requestAddRpc == null)
		{
			throw new InvalidOperationException("Cannot request a collection modification before RPCs are registered.");
		}
		if (!IsLocallyCallable())
		{
			throw new InvalidOperationException("The local Messenger does not have the right to modify this collection.");
		}
		_requestAddRpc(item, RpcReceivers.Owner);
	}

	/// <summary>
	/// Adds the specified item to the local collection without persisting the added item to the other computers.
	/// </summary>
	public virtual void AddLocal(TItem item)
	{
		int count = BackingCollection.Count;
		BackingCollection.Add(item);
		if (BackingCollection.Count == count + 1)
		{
			InvokeItemAdded(item);
		}
	}

	/// <summary>
	/// Requests from the owner that the specified item should be removed from the collection.
	/// </summary>
	public void RequestRemove(TItem item)
	{
		if (_requestRemoveRpc == null)
		{
			throw new InvalidOperationException("Cannot request a collection modification before RPCs are registered.");
		}
		if (!IsLocallyCallable())
		{
			throw new InvalidOperationException("The local Messenger does not have the right to modify this collection.");
		}
		_requestRemoveRpc(item, RpcReceivers.Owner);
	}

	/// <summary>
	/// Removes the specified item from the local collection without persisting the removed item from the other computers.
	/// </summary>
	public virtual bool RemoveLocal(TItem item)
	{
		bool ret = BackingCollection.Remove(item);
		if (ret)
		{
			InvokeItemRemoved(item);
		}
		return ret;
	}

	/// <summary>
	/// Requests from the owner that the entire collection should be cleared.
	/// </summary>
	public void RequestClear()
	{
		if (_requestClearRpc == null)
		{
			throw new InvalidOperationException("Cannot request a collection modification before RPCs are registered.");
		}
		if (!IsLocallyCallable())
		{
			throw new InvalidOperationException("The local Messenger does not have the right to modify this collection.");
		}
		_requestClearRpc(RpcReceivers.Owner);
	}

	/// <summary>
	/// Clears the entire local collection without persisting the clear to the other computers.
	/// </summary>
	public virtual void ClearLocal()
	{
		List<TItem> toRemove = new List<TItem>(BackingCollection);
		for (int i = toRemove.Count - 1; i >= 0; i--)
		{
			TItem item = toRemove[i];
			BackingCollection.Remove(item);
			InvokeItemRemoved(item);
		}
	}

	/// <summary>
	/// Returns whether the collection contains the specified item.
	/// </summary>
	public bool Contains(TItem item)
	{
		return BackingCollection.Contains(item);
	}

	/// <summary>
	/// Copies the contents of the collection to the specified array.
	/// </summary>
	public void CopyTo(TItem[] array, int arrayIndex)
	{
		BackingCollection.CopyTo(array, arrayIndex);
	}

	/// <summary>
	/// Returns an enumerator that iterates through the items in the collection.
	/// </summary>
	public IEnumerator<TItem> GetEnumerator()
	{
		return BackingCollection.GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through the items in the collection.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return BackingCollection.GetEnumerator();
	}

	/// <summary>
	/// Returns whether the local instance can request to modify the collection.
	/// </summary>
	protected bool IsLocallyCallable()
	{
		if (_manager == null)
		{
			throw new InvalidOperationException("Cannot call IsLocallyCallable() before RPCs are registered.");
		}
		return RpcTools.IsLocallyCallable(Accessibility, _manager);
	}

	/// <summary>
	/// Returns whether the collection can be modified by the specified caller.
	/// </summary>
	protected bool IsCallableBy(MessengerID senderID)
	{
		if (_manager == null)
		{
			throw new InvalidOperationException("Cannot call IsCallableBy() before RPCs are registered.");
		}
		return RpcTools.IsCallableBy(senderID, Accessibility, _manager);
	}

	/// <summary>
	/// Invokes the AddRequested event.
	/// </summary>
	/// <returns>Whether the request should be accepted</returns>
	private bool InvokeAddRequested(ref TItem item, RpcInfo rpcInfo)
	{
		if (AddRequested != null)
		{
			RpcCollectionItemChangeRequestedEventArgs<TItem> e = new RpcCollectionItemChangeRequestedEventArgs<TItem>(item, rpcInfo);
			AddRequested(this, e);
			item = e.Item;
			return e.AcceptRequest;
		}
		return true;
	}

	/// <summary>
	/// Invokes the RemoveRequested event.
	/// </summary>
	/// <returns>Whether the request should be accepted</returns>
	private bool InvokeRemoveRequested(ref TItem item, RpcInfo rpcInfo)
	{
		if (RemoveRequested != null)
		{
			RpcCollectionItemChangeRequestedEventArgs<TItem> e = new RpcCollectionItemChangeRequestedEventArgs<TItem>(item, rpcInfo);
			RemoveRequested(this, e);
			item = e.Item;
			return e.AcceptRequest;
		}
		return true;
	}

	/// <summary>
	/// Invokes the ClearRequested event.
	/// </summary>
	/// <returns>Whether the request should be accepted</returns>
	private bool InvokeClearRequested(RpcInfo rpcInfo)
	{
		if (ClearRequested != null)
		{
			RpcCollectionChangeRequestedEventArgs e = new RpcCollectionChangeRequestedEventArgs(rpcInfo);
			ClearRequested(this, e);
			return e.AcceptRequest;
		}
		return true;
	}

	/// <summary>
	/// Invokes the ItemAdded event.
	/// </summary>
	protected void InvokeItemAdded(TItem item)
	{
		ItemAdded?.Invoke(this, new CollectionItemEventArgs<TItem>(item));
	}

	/// <summary>
	/// Invokes the ItemRemoved event.
	/// </summary>
	protected void InvokeItemRemoved(TItem item)
	{
		ItemRemoved?.Invoke(this, new CollectionItemEventArgs<TItem>(item));
	}

	[Rpc(Alias = "1")]
	private void RequestAddRpc(TItem item, RpcInfo rpcInfo)
	{
		if (!RpcTools.IsCallableBy(rpcInfo.SenderID, Accessibility, _manager))
		{
			throw new InvalidOperationException($"Received add item request from '{rpcInfo.SenderID}' but that sender does not have the right to modify the collection.");
		}
		if (InvokeAddRequested(ref item, rpcInfo))
		{
			_addItemRpc(item);
		}
	}

	[Rpc(Alias = "2", Accessibility = RpcAccessibility.Owner)]
	private void AddItemRpc(TItem item)
	{
		AddLocal(item);
	}

	[Rpc(Alias = "3")]
	private void RequestRemoveRpc(TItem item, RpcInfo rpcInfo)
	{
		if (!RpcTools.IsCallableBy(rpcInfo.SenderID, Accessibility, _manager))
		{
			throw new InvalidOperationException($"Received remove item request from '{rpcInfo.SenderID}' but that sender does not have the right to modify the collection.");
		}
		if (InvokeRemoveRequested(ref item, rpcInfo))
		{
			_removeItemRpc(item);
		}
	}

	[Rpc(Alias = "4", Accessibility = RpcAccessibility.Owner)]
	private void RemoveItemRpc(TItem item)
	{
		RemoveLocal(item);
	}

	[Rpc(Alias = "5")]
	private void RequestClearRpc(RpcInfo rpcInfo)
	{
		if (!RpcTools.IsCallableBy(rpcInfo.SenderID, Accessibility, _manager))
		{
			throw new InvalidOperationException($"Received clear request from '{rpcInfo.SenderID}' but that sender does not have the right to modify the collection.");
		}
		if (InvokeClearRequested(rpcInfo))
		{
			_clearRpc();
		}
	}

	[Rpc(Alias = "6", Accessibility = RpcAccessibility.Owner)]
	private void ClearRpc()
	{
		ClearLocal();
	}

	/// <summary>
	/// Called immediately after RPCs have been registered for this object.
	/// </summary>
	void IAfterRegisterRpcs.AfterRegisterRpcs(RpcReflector rpcReflector)
	{
		if (_manager != null)
		{
			throw new InvalidOperationException("The BaseRpcValue was reflectively-registered twice.");
		}
		_manager = rpcReflector.Manager;
	}

	/// <summary>
	/// Not supported. Call RequestAdd or AddLocal instead.
	/// </summary>
	void ICollection<TItem>.Add(TItem item)
	{
		throw new NotSupportedException("Items must be added to the collection via the RequestAdd or AddLocal methods.");
	}

	/// <summary>
	/// Not supported. Call RequestRemove or RemoveLocal instead.
	/// </summary>
	bool ICollection<TItem>.Remove(TItem item)
	{
		throw new NotSupportedException("Items must be removed from the collection via the RequestRemove or RemoveLocal methods.");
	}

	/// <summary>
	/// Not supported. Call RequestClear or ClearLocal instead.
	/// </summary>
	void ICollection<TItem>.Clear()
	{
		throw new NotSupportedException("The collection must be cleared via the RequestClear or ClearLocal methods.");
	}
}
