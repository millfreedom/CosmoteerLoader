using System;
using System.Collections.Generic;

namespace Halfling.Network;

/// <summary>
/// Implements a channel by wrapping a send callback and exposing an ReceiveMessage method.
/// </summary>
public class DelegateChannel : ChannelBase
{
	public delegate void SendMessageCallback(MessageData data, TransmitMode mode, byte streamIndex, Predicate<MessengerID>? connectionFilter);

	public delegate void SendMessageToCallback(MessageData data, Connection connection, TransmitMode mode, byte streamIndex);

	private readonly SendMessageCallback? _sendMessageCallback;

	private readonly SendMessageToCallback? _sendMessageToCallback;

	private readonly int _idealMessageLength;

	private readonly Queue<Message> _receivedMessages = new Queue<Message>();

	private bool _closed;

	/// <summary>
	/// Gets the number of received messages in the message queue.
	/// </summary>
	public override int QueuedMessageCount => _receivedMessages.Count;

	/// <summary>
	/// Gets whether this Channel is currently open.
	/// </summary>
	public override bool IsOpen => !_closed;

	/// <summary>
	/// Gets the Connections to which this Channel can possibly send.
	/// </summary>
	public override IEnumerable<Connection> Connections
	{
		get
		{
			throw new NotSupportedException("A DelegateChannel is not aware of what connections can be sent to.");
		}
	}

	/// <summary>
	/// Creates a new DelegateChannel that sends messages using the specified callback.
	/// </summary>
	/// <param name="sendMessageCallback">
	/// The delegate called when a message is sent through this channel. May be null, in which case sent messages
	/// are discarded.
	/// </param>
	/// <param name="sendMessageToCallback">
	/// The delegate called when a message is sent through this channel to a specified Connection. May be null, in which case sent messages
	/// are discarded.
	/// </param>
	public DelegateChannel(SendMessageCallback? sendMessageCallback, SendMessageToCallback? sendMessageToCallback, int idealMessageLength = 256)
	{
		_sendMessageCallback = sendMessageCallback;
		_sendMessageToCallback = sendMessageToCallback;
		_idealMessageLength = idealMessageLength;
	}

	/// <summary>
	/// Closes this Channel such that no more messages can be sent or received.
	/// </summary>
	public override void Close()
	{
		if (!_closed)
		{
			_closed = true;
			InvokeClosed();
		}
	}

	/// <summary>
	/// Sends the specified message through this Channel.
	/// </summary>
	/// <param name="mode">What guarantees of reliability are required for the message.</param>
	/// <param name="streamIndex">The index of the stream in which the message will be ordered.</param>
	/// <param name="connectionFilter">If not null, messages sent through this channel will be delivered only to the connections matching this filter.</param>
	public override void SendMessage(MessageData data, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, Predicate<MessengerID>? connectionFilter = null)
	{
		if (_closed)
		{
			throw new ObjectDisposedException(GetType().Name, "The DelegateChannel has been closed.");
		}
		_sendMessageCallback?.Invoke(data, mode, streamIndex, connectionFilter);
	}

	/// <summary>
	/// Sends the specified message through this Channel to the specified Connection.
	/// If the specified connection is not a connection to which this channel can send, then the message will not be sent.
	/// </summary>
	/// <param name="mode">What guarantees of reliability are required for the message.</param>
	/// <param name="streamIndex">The index of the stream in which the message will be ordered.</param>
	public override void SendMessageTo(MessageData data, Connection connection, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0)
	{
		if (_closed)
		{
			throw new ObjectDisposedException(GetType().Name, "The DelegateChannel has been closed.");
		}
		_sendMessageToCallback?.Invoke(data, connection, mode, streamIndex);
	}

	/// <summary>
	/// Dequeues and returns a received message.
	/// The caller will own a reference to the returned Message object and is responsible for calling its Release() method when it is no longer in use.
	/// </summary>
	public override Message DequeueMessage()
	{
		if (_closed)
		{
			throw new ObjectDisposedException(GetType().Name, "The DelegateChannel has been closed.");
		}
		Message ret = _receivedMessages.Dequeue();
		InvokeMessageDequeued();
		return ret;
	}

	/// <summary>
	/// Receives the specified message, invoking the MessageReceived event and possible enqueuing it.
	/// </summary>
	public void ReceiveMessage(Message message)
	{
		InvokeMessageReceived(message, out var enqueue);
		if (enqueue)
		{
			message.Retain();
			_receivedMessages.Enqueue(message);
		}
	}

	/// <summary>
	/// Returns the best-performing length of a message sent through this channel using the specified transmit mode.
	/// </summary>
	public override int GetIdealMessageLength(TransmitMode mode)
	{
		return _idealMessageLength;
	}
}
