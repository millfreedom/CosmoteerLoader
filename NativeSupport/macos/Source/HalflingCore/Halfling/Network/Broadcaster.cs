using System;
using System.Collections.Generic;
using System.Net;

namespace Halfling.Network;

/// <summary>
/// The base class for a NetworkMessenger's Broadcaster. Broadcasts messages across local area networks.
/// </summary>
public abstract class Broadcaster : IChannel, IDisposable
{
	private EventHandler<EventArgs>? e_closedEvent;

	/// <summary>
	/// Gets the NetworkMessenger on the local side of this Connection.
	/// </summary>
	public NetworkMessenger LocalMessenger { get; }

	/// <summary>
	/// Gets the number of received messages in the message queue.
	/// </summary>
	public abstract int QueuedMessageCount { get; }

	/// <summary>
	/// Gets whether this Broadcaster is currently open.
	/// </summary>
	bool IChannel.IsOpen => GetIsOpen();

	/// <summary>
	/// Gets the EndPoint to and from which broadcast messages are sent and received.
	/// </summary>
	public abstract EndPoint BroadcastEndPoint { get; }

	/// <summary>
	/// Gets or sets whether broadcast messages can be received.
	/// The default is false, to prevent unintended queueing of received broadcast messages.
	/// </summary>
	public abstract bool EnableReceiving { get; set; }

	/// <summary>
	/// If true, an exception will be thrown if the caller specifies TransmitMode.Reliable.
	/// If false, no exception will be thrown and the message will be transmitted unreliably.
	/// The default is true.
	/// </summary>
	public bool ThrowIfReliable { get; set; }

	/// <summary>
	/// Gets the Connections to which this Channel can possibly send.
	/// </summary>
	IEnumerable<Connection> IChannel.Connections
	{
		get
		{
			yield break;
		}
	}

	/// <summary>
	/// Invoked when a message is received through this Broadcaster.
	/// </summary>
	public event EventHandler<MessageReceivedEventArgs>? MessageReceived;

	/// <summary>
	/// Invoked when a newly-received message is enqueued.
	/// </summary>
	public event EventHandler<EventArgs>? MessageEnqueued;

	/// <summary>
	/// Invoked when a message is dequeued by calling DequeueMessage.
	/// </summary>
	public event EventHandler<EventArgs>? MessageDequeued;

	/// <summary>
	/// Invoked when this Broadcaster's EnableReceiving property becomes true.
	/// </summary>
	public event EventHandler<EventArgs>? ReceivingEnabled;

	/// <summary>
	/// Invoked when this Broadcaster's EnableReceiving property becomes false.
	/// </summary>
	public event EventHandler<EventArgs>? ReceivingDisabled;

	/// <summary>
	/// Invoked when this Broadcaster has been closed.
	/// </summary>
	event EventHandler<EventArgs>? IChannel.Closed
	{
		add
		{
			e_closedEvent = (EventHandler<EventArgs>)Delegate.Combine(e_closedEvent, value);
		}
		remove
		{
			e_closedEvent = (EventHandler<EventArgs>)Delegate.Remove(e_closedEvent, value);
		}
	}

	/// <summary>
	/// Initializes a new Broadcaster.
	/// </summary>
	protected Broadcaster(NetworkMessenger localMessenger)
	{
		LocalMessenger = localMessenger;
		ThrowIfReliable = true;
	}

	/// <summary>
	/// Not supported.
	/// </summary>
	void IDisposable.Dispose()
	{
		throw new NotSupportedException("Closing Broadcasters is not supported.");
	}

	/// <summary>
	/// Not supported.
	/// </summary>
	void IChannel.Close()
	{
		throw new NotSupportedException("Closing Broadcasters is not supported.");
	}

	/// <summary>
	/// Sends the specified message through this Channel.
	/// </summary>
	/// <param name="mode">What guarantees of reliability are required for the message.</param>
	/// <param name="streamIndex">The index of the stream in which the message will be ordered.</param>
	/// <param name="connectionFilter">If not null, messages sent through this channel will be delivered only to the connections matching this filter.</param>
	void IChannel.SendMessage(MessageData data, TransmitMode mode, byte streamIndex, Predicate<MessengerID>? connectionFilter)
	{
		if (data == null)
		{
			throw new ArgumentNullException("data");
		}
		if (ThrowIfReliable && mode != TransmitMode.UnreliableUnordered)
		{
			throw new NotSupportedException("Broadcast messages can only be sent using UnreliableUnordered.");
		}
		if (streamIndex != 0)
		{
			throw new NotSupportedException("Broadcast messages can only be sent on stream index 0.");
		}
		if (connectionFilter == null)
		{
			BroadcastMessage(data);
		}
	}

	/// <summary>
	/// Sends the specified message through this Channel to the specified Connection.
	/// If the specified connection is not a connection to which this channel can send, then the message will not be sent.
	/// </summary>
	/// <param name="mode">What guarantees of reliability are required for the message.</param>
	/// <param name="streamIndex">The index of the stream in which the message will be ordered.</param>
	void IChannel.SendMessageTo(MessageData data, Connection connection, TransmitMode mode, byte streamIndex)
	{
		if (data == null)
		{
			throw new ArgumentNullException("data");
		}
		if (ThrowIfReliable && mode != TransmitMode.UnreliableUnordered)
		{
			throw new NotSupportedException("Broadcast messages can only be sent using UnreliableUnordered.");
		}
		if (streamIndex != 0)
		{
			throw new NotSupportedException("Broadcast messages can only be sent on stream index 0.");
		}
	}

	/// <summary>
	/// Broadcasts the specified message.
	/// </summary>
	public abstract void BroadcastMessage(MessageData data);

	/// <summary>
	/// Sends a message directly to the specified target.
	/// The message will be received by its Broadcaster.
	/// </summary>
	public abstract void SendDirectMessage(EndPoint target, MessageData data);

	/// <summary>
	/// Dequeues and returns a received message.
	/// The caller will own a reference to the returned Message object and is responsible for calling its Release() method when it is no longer in use.
	/// </summary>
	public abstract Message DequeueMessage();

	/// <summary>
	/// Returns the best-performing length of a message sent through this channel using the specified transmit mode.
	/// </summary>
	int IChannel.GetIdealMessageLength(TransmitMode mode)
	{
		if (ThrowIfReliable && mode != TransmitMode.UnreliableUnordered)
		{
			throw new NotSupportedException("Broadcast messages can only be sent using UnreliableUnordered.");
		}
		return GetIdealMessageLength();
	}

	/// <summary>
	/// Returns the best-performing length of a message sent through this channel.
	/// </summary>
	public abstract int GetIdealMessageLength();

	/// <summary>
	/// Gets whether this Broadcaster is currently open.
	/// </summary>
	protected abstract bool GetIsOpen();

	/// <summary>
	/// Invokes the MessageReceived event.
	/// </summary>
	protected void InvokeMessageReceived(Message message, out bool enqueue)
	{
		if (MessageReceived != null)
		{
			MessageReceivedEventArgs e = new MessageReceivedEventArgs(message, enqueue: false);
			MessageReceived(this, e);
			enqueue = e.Enqueue;
		}
		else
		{
			enqueue = true;
		}
	}

	/// <summary>
	/// Invokes the MessageEnqueued event.
	/// </summary>
	protected void InvokeMessageEnqueued()
	{
		MessageEnqueued?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invokes the MessageDequeued event.
	/// </summary>
	protected void InvokeMessageDequeued()
	{
		MessageDequeued?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invokes the ReceivingEnabled event.
	/// </summary>
	protected void InvokeReceivingEnabled()
	{
		ReceivingEnabled?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invokes the ReceivingDisabled event.
	/// </summary>
	protected void InvokeReceivingDisabled()
	{
		ReceivingDisabled?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invokes the Closed event.
	/// </summary>
	protected void InvokeClosed()
	{
		e_closedEvent?.Invoke(this, EventArgs.Empty);
	}
}
