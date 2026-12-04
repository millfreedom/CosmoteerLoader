using System;
using System.Collections.Generic;

namespace Halfling.Network;

/// <summary>
/// The base class for sending and receiving messages through a linear channel.
/// </summary>
public abstract class ChannelBase : IChannel, IDisposable
{
	/// <summary>
	/// Gets the number of received messages in the message queue.
	/// </summary>
	public abstract int QueuedMessageCount { get; }

	/// <summary>
	/// Gets whether this Channel is currently open.
	/// </summary>
	public abstract bool IsOpen { get; }

	/// <summary>
	/// Gets the Connections to which this Channel can possibly send.
	/// </summary>
	public abstract IEnumerable<Connection> Connections { get; }

	/// <summary>
	/// Invoked when a message is received through this Channel.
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
	public event EventHandler<EventArgs>? Closed;

	/// <summary>
	/// Closes this Channel such that no more messages can be sent or received.
	/// </summary>
	void IDisposable.Dispose()
	{
		Close();
	}

	/// <summary>
	/// Closes this Channel such that no more messages can be sent or received.
	/// </summary>
	public abstract void Close();

	/// <summary>
	/// Sends the specified message through this Channel.
	/// </summary>
	/// <param name="mode">What guarantees of reliability are required for the message.</param>
	/// <param name="streamIndex">The index of the stream in which the message will be ordered.</param>
	/// <param name="connectionFilter">If not null, messages sent through this channel will be delivered only to the connections matching this filter.</param>
	public abstract void SendMessage(MessageData data, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, Predicate<MessengerID>? connectionFilter = null);

	/// <summary>
	/// Sends the specified message through this Channel to the specified Connection.
	/// If the specified connection is not a connection to which this channel can send, then the message will not be sent.
	/// </summary>
	/// <param name="mode">What guarantees of reliability are required for the message.</param>
	/// <param name="streamIndex">The index of the stream in which the message will be ordered.</param>
	public abstract void SendMessageTo(MessageData data, Connection connection, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0);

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
	protected void InvokeClosed()
	{
		Closed?.Invoke(this, EventArgs.Empty);
	}
}
