using System;
using System.Collections.Generic;

namespace Halfling.Network;

/// <summary>
/// Combines all current Connections into one single Channel.
/// </summary>
public class ChannelMulticaster<TConnection> : IChannel, IDisposable where TConnection : Connection
{
	private readonly ChannelCombiner _combiner;

	/// <summary>
	/// Gets the number of received messages in the message queue.
	/// </summary>
	public int QueuedMessageCount => _combiner.QueuedMessageCount;

	/// <summary>
	/// Gets whether this Channel is currently open.
	/// </summary>
	bool IChannel.IsOpen => true;

	/// <summary>
	/// Gets or sets whether a message received through one Connection will be automatically sent back through the other Connections.
	/// </summary>
	public bool AutoForward
	{
		get
		{
			return _combiner.AutoForward;
		}
		set
		{
			_combiner.AutoForward = value;
		}
	}

	/// <summary>
	/// Gets the Connections to which this Channel can possibly send.
	/// </summary>
	public IEnumerable<Connection> Connections => _combiner.Connections;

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
	event EventHandler<EventArgs>? IChannel.Closed
	{
		add
		{
		}
		remove
		{
		}
	}

	/// <summary>
	/// Creates a new ChannelMulticaster for the specified Messenger.
	/// </summary>
	internal ChannelMulticaster(IConnectionManager<TConnection> connectionManager)
	{
		if (connectionManager == null)
		{
			throw new ArgumentNullException("connectionManager");
		}
		_combiner = new ChannelCombiner(connectionManager);
		_combiner.MessageReceived += OnMessageReceived;
		_combiner.MessageEnqueued += OnMessageEnqueued;
		_combiner.MessageDequeued += OnMessageDequeued;
		connectionManager.ConnectionOpened += OnConnectionOpened;
		connectionManager.ConnectionClosed += OnConnectionClosed;
		foreach (TConnection connection in connectionManager)
		{
			_combiner.Add(connection);
		}
	}

	/// <summary>
	/// Not supported.
	/// </summary>
	void IDisposable.Dispose()
	{
		throw new NotSupportedException("ChannelMulticasters cannot be closed.");
	}

	/// <summary>
	/// Not supported.
	/// </summary>
	void IChannel.Close()
	{
		throw new NotSupportedException("ChannelMulticasters cannot be closed.");
	}

	/// <summary>
	/// Sends the specified message through this Channel.
	/// </summary>
	/// <param name="mode">What guarantees of reliability are required for the message.</param>
	/// <param name="streamIndex">The index of the stream in which the message will be ordered.</param>
	/// <param name="connectionFilter">If not null, messages sent through this channel will be delivered only to the connections matching this filter.</param>
	public void SendMessage(MessageData data, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, Predicate<MessengerID>? connectionFilter = null)
	{
		_combiner.SendMessage(data, mode, streamIndex, connectionFilter);
	}

	/// <summary>
	/// Sends the specified message through this Channel to the specified Connection.
	/// If the specified connection is not a connection to which this channel can send, then the message will not be sent.
	/// </summary>
	/// <param name="mode">What guarantees of reliability are required for the message.</param>
	/// <param name="streamIndex">The index of the stream in which the message will be ordered.</param>
	public void SendMessageTo(MessageData data, Connection connection, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0)
	{
		_combiner.SendMessageTo(data, connection, mode, streamIndex);
	}

	/// <summary>
	/// Dequeues and returns a received message.
	/// The caller will own a reference to the returned Message object and is responsible for calling its Release() method when it is no longer in use.
	/// </summary>
	public Message DequeueMessage()
	{
		return _combiner.DequeueMessage();
	}

	/// <summary>
	/// Returns the best-performing length of a message sent through this channel using the specified transmit mode.
	/// </summary>
	public int GetIdealMessageLength(TransmitMode mode)
	{
		return _combiner.GetIdealMessageLength(mode);
	}

	/// <summary>
	/// Called when a message is received from the combiner.
	/// </summary>
	private void OnMessageReceived(object? sender, MessageReceivedEventArgs e)
	{
		MessageReceived?.Invoke(this, e);
	}

	/// <summary>
	/// Called when a message is enqueued into the combiner.
	/// </summary>
	private void OnMessageEnqueued(object? sender, EventArgs e)
	{
		MessageEnqueued?.Invoke(this, e);
	}

	/// <summary>
	/// Called when a message is dequeued from the combiner.
	/// </summary>
	private void OnMessageDequeued(object? sender, EventArgs e)
	{
		MessageDequeued?.Invoke(this, e);
	}

	/// <summary>
	/// Called when a new Connection is opened.
	/// </summary>
	private void OnConnectionOpened(object? sender, ConnectionEventArgs<TConnection> e)
	{
		_combiner.Add(e.Connection);
	}

	/// <summary>
	/// Called when an existing Connection has closed.
	/// </summary>
	private void OnConnectionClosed(object? sender, ConnectionClosedEventArgs<TConnection> e)
	{
		_combiner.Remove(e.Connection);
	}
}
