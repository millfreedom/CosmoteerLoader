using System;
using System.Collections.Generic;

namespace Halfling.Network;

/// <summary>
/// When enabled, automatically reflects received messages back up the channel chain.
/// Reflected messages will be delivered to all combined Connections except for the sender.
/// </summary>
public class ChannelReflector : ChannelBase
{
	private readonly IChannel _baseChannel;

	private bool _closed;

	/// <summary>
	/// Gets the number of received messages in the message queue.
	/// </summary>
	public override int QueuedMessageCount => _baseChannel.QueuedMessageCount;

	/// <summary>
	/// Gets whether this Channel is currently open.
	/// </summary>
	public override bool IsOpen => !_closed;

	/// <summary>
	/// Gets the Connections to which this Channel can possibly send.
	/// </summary>
	public override IEnumerable<Connection> Connections => _baseChannel.Connections;

	/// <summary>
	/// Gets or sets whether message reflecting is enabled.
	/// </summary>
	public bool EnableReflecting { get; set; }

	/// <summary>
	/// Gets or sets whether messages received through the base channel are received locally through this ChannelReflector.
	/// </summary>
	public bool ReceiveLocally { get; set; }

	/// <summary>
	/// Creates a new ChannelReflector that optionally reflects messages received from the specified channel.
	/// </summary>
	/// <param name="receiveLocally">Whether messages received through the base channel are received locally through this ChannelReflector.</param>
	/// <param name="enableReflecting">Whether message reflecting is enabled.</param>
	public ChannelReflector(IChannel baseChannel, bool receiveLocally, bool enableReflecting = true)
	{
		_baseChannel = baseChannel;
		ReceiveLocally = receiveLocally;
		EnableReflecting = enableReflecting;
		_baseChannel.MessageReceived += OnMessageReceived;
	}

	/// <summary>
	/// Closes this Channel such that no more messages can be sent or received.
	/// </summary>
	public override void Close()
	{
		_baseChannel.MessageReceived -= OnMessageReceived;
		_closed = true;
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
			throw new ObjectDisposedException(GetType().Name, "The ChannelReflector is not open.");
		}
		_baseChannel.SendMessage(data, mode, streamIndex, connectionFilter);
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
			throw new ObjectDisposedException(GetType().Name, "The ChannelReflector is not open.");
		}
		_baseChannel.SendMessageTo(data, connection, mode, streamIndex);
	}

	/// <summary>
	/// Dequeues and returns a received message.
	/// The caller will own a reference to the returned Message object and is responsible for calling its Release() method when it is no longer in use.
	/// </summary>
	public override Message DequeueMessage()
	{
		if (_closed)
		{
			throw new ObjectDisposedException(GetType().Name, "The ChannelReflector is not open.");
		}
		return _baseChannel.DequeueMessage();
	}

	/// <summary>
	/// Returns the best-performing length of a message sent through this channel using the specified transmit mode.
	/// </summary>
	public override int GetIdealMessageLength(TransmitMode mode)
	{
		if (_closed)
		{
			throw new ObjectDisposedException(GetType().Name, "The ChannelReflector is not open.");
		}
		return _baseChannel.GetIdealMessageLength(mode);
	}

	/// <summary>
	/// Called when a message is received through the base channel.
	/// </summary>
	private void OnMessageReceived(object? sender, MessageReceivedEventArgs e)
	{
		if (EnableReflecting)
		{
			_baseChannel.SendMessage(e.Message.Data, e.Message.Mode, e.Message.StreamIndex, (MessengerID mid) =>
			{
				MessengerID? senderID = e.Message.SenderID;
				return mid != senderID;
			});
		}
		if (ReceiveLocally)
		{
			InvokeMessageReceived(e.Message, out var enqueue);
			e.Enqueue = enqueue;
		}
	}
}
