using System;
using System.Collections.Generic;

namespace Halfling.Network;

/// <summary>
/// Exposes methods, properties, and events for sending and receiving messages through a linear channel.
/// </summary>
public interface IChannel : IDisposable
{
	/// <summary>
	/// Gets the number of received messages in the message queue.
	/// </summary>
	int QueuedMessageCount { get; }

	/// <summary>
	/// Gets whether this Channel is currently open.
	/// </summary>
	bool IsOpen { get; }

	/// <summary>
	/// Gets the Connections to which this Channel can possibly send.
	/// </summary>
	IEnumerable<Connection> Connections { get; }

	/// <summary>
	/// Invoked when a message is received through this Channel.
	/// </summary>
	event EventHandler<MessageReceivedEventArgs> MessageReceived;

	/// <summary>
	/// Invoked when a newly-received message is enqueued.
	/// </summary>
	event EventHandler<EventArgs> MessageEnqueued;

	/// <summary>
	/// Invoked when a message is dequeued by calling DequeueMessage.
	/// </summary>
	event EventHandler<EventArgs> MessageDequeued;

	/// <summary>
	/// Invoked when this Channel has been closed.
	/// </summary>
	event EventHandler<EventArgs> Closed;

	/// <summary>
	/// Closes this Channel such that no more messages can be sent or received.
	/// </summary>
	void Close();

	/// <summary>
	/// Sends the specified message through this Channel.
	/// </summary>
	/// <param name="mode">What guarantees of reliability are required for the message.</param>
	/// <param name="streamIndex">The index of the stream in which the message will be ordered.</param>
	/// <param name="connectionFilter">If not null, messages sent through this channel will be delivered only to the connections matching this filter.</param>
	void SendMessage(MessageData data, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, Predicate<MessengerID>? connectionFilter = null);

	/// <summary>
	/// Sends the specified message through this Channel to the specified Connection.
	/// If the specified connection is not a connection to which this channel can send, then the message will not be sent.
	/// </summary>
	/// <param name="mode">What guarantees of reliability are required for the message.</param>
	/// <param name="streamIndex">The index of the stream in which the message will be ordered.</param>
	void SendMessageTo(MessageData data, Connection connection, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0);

	/// <summary>
	/// Dequeues and returns a received message.
	/// The caller will own a reference to the returned Message object and is responsible for calling its Release() method when it is no longer in use.
	/// </summary>
	Message DequeueMessage();

	/// <summary>
	/// Returns the best-performing length of a message sent through this channel using the specified transmit mode.
	/// </summary>
	int GetIdealMessageLength(TransmitMode mode);
}
