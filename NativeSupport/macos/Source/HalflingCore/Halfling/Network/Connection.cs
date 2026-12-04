using System;
using System.Collections.Generic;
using System.Linq;

namespace Halfling.Network;

/// <summary>
/// The base class for the local interface of a connection to another Messenger.
/// Allows messages to be sent to and received from that other Messenger.
/// </summary>
public abstract class Connection : IChannel, IDisposable
{
	private EventHandler<EventArgs>? p_closed;

	/// <summary>
	/// Gets the Messenger on the local side of the connection.
	/// </summary>
	public Messenger LocalMessenger { get; }

	/// <summary>
	/// Gets the identifier of the Messenger on the other end of the connection.
	/// </summary>
	public MessengerID TargetID { get; }

	/// <summary>
	/// Gets the number of received messages in the message queue.
	/// </summary>
	public abstract int QueuedMessageCount { get; }

	/// <summary>
	/// Gets whether this Connection is currently open.
	/// </summary>
	public bool IsOpen
	{
		get
		{
			if (LocalMessenger.IsConnectedTo(TargetID))
			{
				return LocalMessenger[TargetID] == this;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the Connections to which this Channel can possibly send.
	/// </summary>
	IEnumerable<Connection> IChannel.Connections => Enumerable.Repeat(this, 1);

	/// <summary>
	/// Invoked when a message is received through this Connection.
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
	/// Invoked when this Channel has been closed.
	/// </summary>
	event EventHandler<EventArgs>? IChannel.Closed
	{
		add
		{
			p_closed = (EventHandler<EventArgs>)Delegate.Combine(p_closed, value);
		}
		remove
		{
			p_closed = (EventHandler<EventArgs>)Delegate.Remove(p_closed, value);
		}
	}

	/// <summary>
	/// Invoked when this Connection has been closed.
	/// </summary>
	public event EventHandler<ConnectionClosedEventArgs<Connection>>? Closed;

	/// <summary>
	/// Initializes a new Connection.
	/// </summary>
	protected Connection(MessengerID id, Messenger localMessenger)
	{
		TargetID = id;
		LocalMessenger = localMessenger;
	}

	/// <summary>
	/// Closes this Connection such that no more messages can be sent or received.
	/// </summary>
	void IDisposable.Dispose()
	{
		Close();
	}

	/// <summary>
	/// Closes this Connection such that no more messages can be sent or received.
	/// </summary>
	/// <param name="message">A message to send to the Messenger at the opposite end of the Connection.</param>
	public abstract void Close(MessageData? message = null);

	/// <summary>
	/// Closes this Channel such that no more messages can be sent or received.
	/// </summary>
	void IChannel.Close()
	{
		Close();
	}

	/// <summary>
	/// Sends the specified message through this Channel.
	/// </summary>
	/// <param name="mode">What guarantees of reliability are required for the message.</param>
	/// <param name="streamIndex">The index of the stream in which the message will be ordered.</param>
	/// <param name="connectionFilter">If not null, messages sent through this channel will be delivered only to the connections matching this filter.</param>
	void IChannel.SendMessage(MessageData data, TransmitMode mode, byte streamIndex, Predicate<MessengerID>? connectionFilter)
	{
		if (connectionFilter == null || connectionFilter(TargetID))
		{
			SendMessage(data, mode, streamIndex);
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
		if (connection == this)
		{
			SendMessage(data, mode, streamIndex);
		}
	}

	/// <summary>
	/// Sends the specified message through this Connection.
	/// </summary>
	/// <param name="mode">What guarantees of reliability are required for the message.</param>
	/// <param name="streamIndex">The index of the stream in which the message will be ordered.</param>
	public abstract void SendMessage(MessageData data, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0);

	/// <summary>
	/// Dequeues and returns a received message.
	/// The caller will own a reference to the returned Message object and is responsible for calling its Release() method when it is no longer in use.
	/// </summary>
	public abstract Message DequeueMessage();

	/// <summary>
	/// Returns the best-performing length of a message sent through this channel using the specified transmit mode.
	/// </summary>
	public abstract int GetIdealMessageLength(TransmitMode mode);

	/// <summary>
	/// Returns the debug text to be printed by the Director.
	/// </summary>
	public virtual string GetDebugText()
	{
		return TargetID.ToString();
	}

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
	/// Invokes the Closed event.
	/// </summary>
	protected virtual void InvokeClosed(DisconnectionCause cause, NotRespondingCause notRespondingCause, Message? message)
	{
		Closed?.Invoke(this, new ConnectionClosedEventArgs<Connection>(this, cause, notRespondingCause, message));
		p_closed?.Invoke(this, EventArgs.Empty);
	}
}
