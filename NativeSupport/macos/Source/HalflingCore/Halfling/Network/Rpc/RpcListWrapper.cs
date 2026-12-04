using System;
using System.Collections;
using System.Collections.Generic;
using Halfling.Events;

namespace Halfling.Network.Rpc;

/// <summary>
/// Wraps a single IList object whose contents and order are persisted using RPC calls.
/// </summary>
public class RpcListWrapper<TItem> : RpcListWrapper<TItem, IList<TItem>>
{
	/// <summary>
	/// Creates a new RpcListWrapper.
	/// </summary>
	/// <param name="list">The backing list used to store and order the actual items.</param>
	/// <param name="accessibility">Which Messengers have the right to request that the list be modified.</param>
	public RpcListWrapper(IList<TItem> list, RpcAccessibility accessibility = RpcAccessibility.All)
		: base(list, accessibility)
	{
	}
}
/// <summary>
/// Wraps a single IList object whose contents and order are persisted using RPC calls.
/// </summary>
public class RpcListWrapper<TItem, TList> : RpcCollectionWrapper<TItem, TList>, IList<TItem>, ICollection<TItem>, IEnumerable<TItem>, IEnumerable where TList : IList<TItem>
{
	/// <summary>
	/// Sends a request to insert an item into the list.
	/// </summary>
	[RpcInvoker("7")]
	private RpcActionInvoker<int, TItem>? _requestInsertRpc;

	/// <summary>
	/// Inserts an item on all connections.
	/// </summary>
	[RpcInvoker("8")]
	private RpcActionInvoker<int, TItem>? _insertItemRpc;

	/// <summary>
	/// Sends a request to remove an item from a particular index.
	/// </summary>
	[RpcInvoker("9")]
	private RpcActionInvoker<int>? _requestRemoveAtRpc;

	/// <summary>
	/// Removes an item at the specified index from all connections.
	/// </summary>
	[RpcInvoker("0")]
	private RpcActionInvoker<int>? _removeItemAtRpc;

	/// <summary>
	/// Gets the item in the list at the specified index.
	/// </summary>
	public TItem this[int index] => BackingCollection[index];

	/// <summary>
	/// Settings is not supported.
	/// </summary>
	TItem IList<TItem>.this[int index]
	{
		get
		{
			return this[index];
		}
		set
		{
			throw new NotSupportedException();
		}
	}

	/// <summary>
	/// Invoked only by the owner when a request to insert an item at a particular index has been received.
	/// By handling this event it is possible for the owner to reject or modify the index of the insert request.
	/// </summary>
	public event EventHandler<RpcIndexedCollectionChangeRequestedEventArgs<TItem>>? InsertRequested;

	/// <summary>
	/// Invoked only by the owner when a request to remove an item at a particular index has been received.
	/// By handling this event it is possible for the owner to reject or modify the index of the remove at request.
	/// The Item property of the event args will be null or the default value.
	/// </summary>
	public event EventHandler<RpcIndexedCollectionChangeRequestedEventArgs<TItem>>? RemoveAtRequested;

	/// <summary>
	/// Invoked when an item has been added to the collection.
	/// </summary>
	public new event EventHandler<IndexedCollectionItemEventArgs<TItem>>? ItemAdded;

	/// <summary>
	/// Invoked when an item has been removed from the collection.
	/// </summary>
	public new event EventHandler<IndexedCollectionItemEventArgs<TItem>>? ItemRemoved;

	/// <summary>
	/// Creates a new RpcListWrapper.
	/// </summary>
	/// <param name="list">The backing list used to store and order the actual items.</param>
	/// <param name="accessibility">Which Messengers have the right to request that the list be modified.</param>
	public RpcListWrapper(TList list, RpcAccessibility accessibility = RpcAccessibility.All)
		: base(list, accessibility)
	{
	}

	/// <summary>
	/// Adds the specified item to the end of the local list without persisting the added item to the other computers.
	/// </summary>
	public override void AddLocal(TItem item)
	{
		BackingCollection.Add(item);
		InvokeItemAdded(item, BackingCollection.Count - 1);
	}

	/// <summary>
	/// Requests from the owner that the specified item be inserted into the list at the specified index.
	/// </summary>
	public void RequestInsert(int index, TItem item)
	{
		if (_requestInsertRpc == null)
		{
			throw new InvalidOperationException("Cannot request a collection modification before RPCs are registered.");
		}
		if (!IsLocallyCallable())
		{
			throw new InvalidOperationException("The local Messenger does not have the right to modify this list.");
		}
		_requestInsertRpc(index, item, RpcReceivers.Owner);
	}

	/// <summary>
	/// Inserts the specified item at the specified index in the local list without persisting the inserted item to the other computers.
	/// </summary>
	public virtual void InsertLocal(int index, TItem item)
	{
		BackingCollection.Insert(index, item);
		InvokeItemAdded(item, index);
	}

	/// <summary>
	/// Removes the first occurrence of the specified item from the local list without persisting the removed item from the other computers.
	/// </summary>
	public override bool RemoveLocal(TItem item)
	{
		int index = BackingCollection.IndexOf(item);
		if (index >= 0)
		{
			RemoveAtLocal(index);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Requests from the owner that the item at the specified index be removed from the list.
	/// </summary>
	public void RequestRemoveAt(int index)
	{
		if (_requestRemoveAtRpc == null)
		{
			throw new InvalidOperationException("Cannot request a collection modification before RPCs are registered.");
		}
		if (!IsLocallyCallable())
		{
			throw new InvalidOperationException("The local Messenger does not have the right to modify this list.");
		}
		_requestRemoveAtRpc(index, RpcReceivers.Owner);
	}

	/// <summary>
	/// Removes the item at the specified index from the local list without persisting the removed item from the other computers.
	/// </summary>
	public virtual void RemoveAtLocal(int index)
	{
		TItem item = BackingCollection[index];
		BackingCollection.RemoveAt(index);
		InvokeItemRemoved(item, index);
	}

	/// <summary>
	/// Clears the entire local list without persisting the clear to the other computers.
	/// </summary>
	public override void ClearLocal()
	{
		for (int i = BackingCollection.Count - 1; i >= 0; i--)
		{
			RemoveAtLocal(i);
		}
	}

	/// <summary>
	/// Determines the index of a specific item in the <see cref="T:System.Collections.Generic.IList`1" />.
	/// </summary>
	/// <returns>
	/// The index of <paramref name="item" /> if found in the list; otherwise, -1.
	/// </returns>
	/// <param name="item">The object to locate in the <see cref="T:System.Collections.Generic.IList`1" />.</param>
	public int IndexOf(TItem item)
	{
		return BackingCollection.IndexOf(item);
	}

	/// <summary>
	/// Invokes the InsertRequested event.
	/// </summary>
	private bool InvokeInsertRequested(ref TItem item, RpcInfo rpcInfo, ref int index)
	{
		if (InsertRequested != null)
		{
			RpcIndexedCollectionChangeRequestedEventArgs<TItem> e = new RpcIndexedCollectionChangeRequestedEventArgs<TItem>(item, rpcInfo, index);
			InsertRequested(this, e);
			index = e.Index;
			item = e.Item;
			return e.AcceptRequest;
		}
		return true;
	}

	/// <summary>
	/// Invokes the RemoveAtRequested event.
	/// </summary>
	private bool InvokeRemoveAtRequested(RpcInfo rpcInfo, ref int index)
	{
		if (RemoveAtRequested != null)
		{
			RpcIndexedCollectionChangeRequestedEventArgs<TItem> e = new RpcIndexedCollectionChangeRequestedEventArgs<TItem>(this[index], rpcInfo, index);
			RemoveAtRequested(this, e);
			index = e.Index;
			return e.AcceptRequest;
		}
		return true;
	}

	/// <summary>
	/// Invokes the ItemAdded event.
	/// </summary>
	protected void InvokeItemAdded(TItem item, int index)
	{
		InvokeItemAdded(item);
		ItemAdded?.Invoke(this, new IndexedCollectionItemEventArgs<TItem>(item, index));
	}

	/// <summary>
	/// Invokes the ItemRemoved event.
	/// </summary>
	protected void InvokeItemRemoved(TItem item, int index)
	{
		InvokeItemRemoved(item);
		ItemRemoved?.Invoke(this, new IndexedCollectionItemEventArgs<TItem>(item, index));
	}

	[Rpc(Alias = "7")]
	private void RequestInsertRpc(int index, TItem item, RpcInfo rpcInfo)
	{
		if (!IsCallableBy(rpcInfo.SenderID))
		{
			throw new InvalidOperationException($"Received an insert item request from '{rpcInfo.SenderID}' but that sender does not have the right to modify the list.");
		}
		if (InvokeInsertRequested(ref item, rpcInfo, ref index))
		{
			_insertItemRpc(index, item);
		}
	}

	[Rpc(Alias = "8", Accessibility = RpcAccessibility.Owner)]
	private void InsertItemRpc(int index, TItem item)
	{
		InsertLocal(index, item);
	}

	[Rpc(Alias = "9")]
	private void RequestRemoveAtRpc(int index, RpcInfo rpcInfo)
	{
		if (!IsCallableBy(rpcInfo.SenderID))
		{
			throw new InvalidOperationException($"Received remove item at index request from '{rpcInfo.SenderID}' but that sender does not have the right to modify the list.");
		}
		if (InvokeRemoveAtRequested(rpcInfo, ref index))
		{
			_removeItemAtRpc(index);
		}
	}

	[Rpc(Alias = "0", Accessibility = RpcAccessibility.Owner)]
	private void RemoveItemAtRpc(int index)
	{
		RemoveAtLocal(index);
	}

	/// <summary>
	/// Not supported. Call RequestInsert or InsertLocal instead.
	/// </summary>
	void IList<TItem>.Insert(int index, TItem item)
	{
		throw new NotSupportedException("Items must be inserted into the list via the RequestInsert or InsertLocal methods.");
	}

	/// <summary>
	/// Not supported. Call RequestRemoveAt or RemoveAtLocal instead.
	/// </summary>
	void IList<TItem>.RemoveAt(int index)
	{
		throw new NotSupportedException("Indices must be removed from the list via the RequestRemoveAt or RemoveAtLocal methods.");
	}
}
