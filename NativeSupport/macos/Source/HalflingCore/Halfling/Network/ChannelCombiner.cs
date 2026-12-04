using System;
using System.Collections.Generic;
using System.Linq;
using Halfling.Collections;

namespace Halfling.Network;

/// <summary>
/// A collection of multiple input Channels that are combined into a single output Channel.
/// Any messages sent through this ChannelCombiner are sent to all Channels in the collection.
/// </summary>
public class ChannelCombiner : CollectionBase<IChannel>, IChannel, IDisposable
{
	private readonly List<IChannel> _channels = new List<IChannel>();

	private bool _closed;

	/// <summary>
	/// Gets the number of received messages in the message queue.
	/// </summary>
	public int QueuedMessageCount { get; private set; }

	/// <summary>
	/// Gets the number of Channels in this ChannelCombiner.
	/// </summary>
	public override int Count => _channels.Count;

	/// <summary>
	/// Gets or sets whether a message received through one channel will be automatically sent back through the other channels.
	/// </summary>
	public bool AutoForward { get; set; }

	/// <summary>
	/// Gets whether this ChannelCombiner is currently open.
	/// </summary>
	public bool IsOpen => !_closed;

	/// <summary>
	/// Gets the Connections to which this Channel can possibly send.
	/// </summary>
	public IEnumerable<Connection> Connections => _channels.SelectMany((IChannel channel) => channel.Connections);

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
	/// Creates a new empty ChannelCombiner.
	/// </summary>
	public ChannelCombiner()
	{
	}

	/// <summary>
	/// Creates a new ChannelCombiner initially containing the specified Channels.
	/// </summary>
	public ChannelCombiner(IEnumerable<IChannel> channels)
	{
		if (channels == null)
		{
			throw new ArgumentNullException("channels");
		}
		foreach (IChannel c in channels)
		{
			Add(c);
		}
	}

	/// <summary>
	/// Creates a new ChannelCombiner initially containing the specified Channels.
	/// </summary>
	public ChannelCombiner(params IChannel[] channels)
	{
		if (channels == null)
		{
			throw new ArgumentNullException("channels");
		}
		foreach (IChannel c in channels)
		{
			Add(c);
		}
	}

	/// <summary>
	/// Closes this ChannelCombiner such that no more messages can be sent or received.
	/// </summary>
	void IDisposable.Dispose()
	{
		Close();
	}

	/// <summary>
	/// Closes this ChannelCombiner such that no more messages can be sent or received.
	/// </summary>
	public void Close()
	{
		if (!_closed)
		{
			Clear();
			_closed = true;
			Closed?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Adds the specified Channel to this ChannelCombiner.
	/// </summary>
	public override void Add(IChannel channel)
	{
		if (channel == null)
		{
			throw new ArgumentNullException("channel");
		}
		if (_closed)
		{
			throw new ObjectDisposedException(GetType().Name, "The ChannelCombiner has been closed.");
		}
		_channels.Add(channel);
		QueuedMessageCount += channel.QueuedMessageCount;
		channel.MessageReceived += OnMessageReceived;
		channel.MessageEnqueued += OnMessageEnqueued;
		channel.MessageDequeued += OnMessageDequeued;
	}

	/// <summary>
	/// Removes the specified Channel from this ChannelCombiner.
	/// </summary>
	public override bool Remove(IChannel channel)
	{
		if (channel == null)
		{
			throw new ArgumentNullException("channel");
		}
		if (_closed)
		{
			throw new ObjectDisposedException(GetType().Name, "The ChannelCombiner has been closed.");
		}
		if (_channels.Remove(channel))
		{
			QueuedMessageCount -= channel.QueuedMessageCount;
			channel.MessageReceived -= OnMessageReceived;
			channel.MessageEnqueued -= OnMessageEnqueued;
			channel.MessageDequeued -= OnMessageDequeued;
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes all Channels from this ChannelCombiner.
	/// </summary>
	public override void Clear()
	{
		if (_closed)
		{
			throw new ObjectDisposedException(GetType().Name, "The ChannelCombiner has been closed.");
		}
		while (_channels.Count > 0)
		{
			List<IChannel> channels = _channels;
			Remove(channels[channels.Count - 1]);
		}
	}

	/// <summary>
	/// Sends the specified message to all Channels in this ChannelCombiner.
	/// </summary>
	/// <param name="mode">What guarantees of reliability are required for the message.</param>
	/// <param name="streamIndex">The index of the stream in which the message will be ordered.</param>
	/// <param name="connectionFilter">If not null, messages sent through this channel will be delivered only to the connections matching this filter.</param>
	public void SendMessage(MessageData data, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, Predicate<MessengerID>? connectionFilter = null)
	{
		if (_closed)
		{
			throw new ObjectDisposedException(GetType().Name, "The ChannelCombiner has been closed.");
		}
		foreach (IChannel c in _channels)
		{
			c.SendMessage(data, mode, streamIndex, connectionFilter);
		}
	}

	/// <summary>
	/// Sends the specified message through all Channels in this ChannelCombiner to the specified Connection.
	/// If the specified connection is not a connection to which this channel can send, then the message will not be sent.
	/// </summary>
	/// <param name="mode">What guarantees of reliability are required for the message.</param>
	/// <param name="streamIndex">The index of the stream in which the message will be ordered.</param>
	public void SendMessageTo(MessageData data, Connection connection, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0)
	{
		if (_closed)
		{
			throw new ObjectDisposedException(GetType().Name, "The ChannelCombiner has been closed.");
		}
		foreach (IChannel c in _channels)
		{
			c.SendMessageTo(data, connection, mode, streamIndex);
		}
	}

	/// <summary>
	/// Dequeues and returns a received message.
	/// The caller will own a reference to the returned Message object and is responsible for calling its Release() method when it is no longer in use.
	/// </summary>
	public Message DequeueMessage()
	{
		if (_closed)
		{
			throw new ObjectDisposedException(GetType().Name, "The ChannelCombiner has been closed.");
		}
		if (QueuedMessageCount == 0)
		{
			throw new InvalidOperationException("There are no queued messages to receive.");
		}
		foreach (IChannel c in _channels)
		{
			if (c.QueuedMessageCount > 0)
			{
				Message message = c.DequeueMessage();
				Message newMessage = Message.Alloc(message.Data, message.SenderID, message.SenderEP, c, message.Mode, message.StreamIndex);
				message.Release();
				return newMessage;
			}
		}
		throw new Exception("Internal error: Should have found a queued message to return.");
	}

	/// <summary>
	/// Returns an enumerator that iterates through the channels in this ChannelCombiner.
	/// </summary>
	public override IEnumerator<IChannel> GetEnumerator()
	{
		return _channels.GetEnumerator();
	}

	/// <summary>
	/// Returns the best-performing length of a message sent through this channel using the specified transmit mode.
	/// </summary>
	public int GetIdealMessageLength(TransmitMode mode)
	{
		if (_channels.Count <= 0)
		{
			return int.MaxValue;
		}
		return _channels.Min((IChannel c) => c.GetIdealMessageLength(mode));
	}

	/// <summary>
	/// Called when a channel receives a message.
	/// </summary>
	private void OnMessageReceived(object? sender, MessageReceivedEventArgs e)
	{
		IChannel sourceChannel = (IChannel)sender;
		Message newMessage = Message.Alloc(e.Message.Data, e.Message.SenderID, e.Message.SenderEP, sourceChannel, e.Message.Mode, e.Message.StreamIndex);
		bool enqueue;
		if (MessageReceived != null)
		{
			MessageReceivedEventArgs args = new MessageReceivedEventArgs(newMessage, enqueue: false);
			MessageReceived(this, args);
			enqueue = args.Enqueue;
		}
		else
		{
			enqueue = true;
		}
		newMessage.Release();
		e.Enqueue = enqueue;
		if (!AutoForward)
		{
			return;
		}
		foreach (IChannel c in this.Where((IChannel channel) => channel != sourceChannel))
		{
			c.SendMessage(e.Message.Data, e.Message.Mode, 0);
		}
	}

	/// <summary>
	/// Called when a message is enqueued.
	/// </summary>
	private void OnMessageEnqueued(object? sender, EventArgs e)
	{
		QueuedMessageCount++;
		MessageEnqueued?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when a message is dequeued.
	/// </summary>
	private void OnMessageDequeued(object? sender, EventArgs e)
	{
		QueuedMessageCount--;
		MessageDequeued?.Invoke(this, EventArgs.Empty);
	}
}
