using System;
using System.Collections.Generic;
using Halfling.Serialization.Binary;

namespace Halfling.Network;

/// <summary>
/// Wraps a binary Channel to automatically serialize and deserialize objects of a particular type.
/// </summary>
public class SerializedChannel<TObject> : IDisposable
{
	private readonly BinarySerializer _serializer;

	private readonly Queue<DeserializedMessage<TObject>> _receivedMessages = new Queue<DeserializedMessage<TObject>>();

	private bool _closed;

	/// <summary>
	/// Gets the Channel to and from which messages are serialized and deserialized.
	/// </summary>
	public IChannel InputChannel { get; private set; }

	/// <summary>
	/// Gets the number of received messages in the message queue.
	/// </summary>
	public int QueuedMessageCount => _receivedMessages.Count;

	/// <summary>
	/// Returns whether this SerializedChannel is currently open.
	/// </summary>
	public bool IsOpen => !_closed;

	/// <summary>
	/// Gets the Connections to which this SerializedChannel can possibly send.
	/// </summary>
	public IEnumerable<Connection> Connections => InputChannel.Connections;

	/// <summary>
	/// Invoked when a message is received through this Channel.
	/// </summary>
	public event EventHandler<DeserializedMessageReceivedEventArgs<TObject>>? MessageReceived;

	/// <summary>
	/// Invoked when a newly-received message is enqueued.
	/// </summary>
	public event EventHandler<EventArgs>? MessageEnqueued;

	/// <summary>
	/// Invoked when a message is dequeued by calling DequeueMessage.
	/// </summary>
	public event EventHandler<EventArgs>? MessageDequeued;

	/// <summary>
	/// Invoked when this SerializedChannel has been closed.
	/// </summary>
	public event EventHandler<EventArgs>? Closed;

	/// <summary>
	/// Creates a new SerializedChannel that serializes objects to and deserializes objects from the specified input Channel using the specified Serializer.
	/// </summary>
	public SerializedChannel(IChannel inputChannel, BinarySerializer serializer)
	{
		if (inputChannel == null)
		{
			throw new ArgumentNullException("inputChannel");
		}
		if (serializer == null)
		{
			throw new ArgumentNullException("serializer");
		}
		_serializer = serializer;
		InputChannel = inputChannel;
		InputChannel.MessageReceived += OnMessageReceived;
		InputChannel.Closed += OnInputChannelClosed;
	}

	/// <summary>
	/// Closes this SerializedChannel such that no more messages can be sent or received.
	/// </summary>
	void IDisposable.Dispose()
	{
		Close();
	}

	/// <summary>
	/// Closes this SerializedChannel such that no more messages can be sent or received.
	/// </summary>
	public void Close()
	{
		if (!_closed)
		{
			InputChannel.MessageReceived -= OnMessageReceived;
			InputChannel.Closed -= OnInputChannelClosed;
			InputChannel = null;
			_closed = true;
			Closed?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Sends the specified message through this Channel.
	/// </summary>
	/// <param name="mode">What guarantees of reliability are required for the message.</param>
	/// <param name="streamIndex">The index of the stream in which the message will be ordered.</param>
	/// <param name="connectionFilter">If not null, messages sent through this channel will be delivered only to the connections matching this filter.</param>
	public void SendMessage(TObject obj, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0, Predicate<MessengerID>? connectionFilter = null)
	{
		if (_closed)
		{
			throw new ObjectDisposedException(GetType().Name, "The SerializedChannel has been closed.");
		}
		MessageData data = MessageData.Alloc();
		_serializer.Write(data.GetWriter(), obj, typeof(TObject));
		InputChannel.SendMessage(data, mode, streamIndex, connectionFilter);
		data.Release();
	}

	/// <summary>
	/// Sends the specified message through this Channel to the specified Connection.
	/// </summary>
	/// <param name="mode">What guarantees of reliability are required for the message.</param>
	/// <param name="streamIndex">The index of the stream in which the message will be ordered.</param>
	public void SendMessageTo(TObject obj, Connection connection, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0)
	{
		if (_closed)
		{
			throw new ObjectDisposedException(GetType().Name, "The SerializedChannel has been closed.");
		}
		MessageData data = MessageData.Alloc();
		_serializer.Write(data.GetWriter(), obj, typeof(TObject));
		InputChannel.SendMessageTo(data, connection, mode, streamIndex);
		data.Release();
	}

	/// <summary>
	/// Dequeues and returns a received message.
	/// The caller will own a reference to the returned Message object and is responsible for calling its Release() method when it is no longer in use.
	/// </summary>
	public DeserializedMessage<TObject> DequeueMessage()
	{
		if (_closed)
		{
			throw new ObjectDisposedException(GetType().Name, "The SerializedChannel has been closed.");
		}
		DeserializedMessage<TObject> ret = _receivedMessages.Dequeue();
		MessageDequeued?.Invoke(this, EventArgs.Empty);
		return ret;
	}

	/// <summary>
	/// Called when a message is received from the input Channel.
	/// </summary>
	private void OnMessageReceived(object? sender, MessageReceivedEventArgs e)
	{
		TObject obj = _serializer.Read<TObject>(e.Message.Data.GetReader());
		DeserializedMessage<TObject> message = DeserializedMessage<TObject>.Alloc(obj, e.Message.Data, e.Message.SenderID, e.Message.SenderEP, e.Message.SourceChannel, e.Message.Mode);
		bool enqueue;
		if (MessageReceived != null)
		{
			DeserializedMessageReceivedEventArgs<TObject> args = new DeserializedMessageReceivedEventArgs<TObject>(message, enqueue: false);
			MessageReceived(this, args);
			enqueue = args.Enqueue;
		}
		else
		{
			enqueue = true;
		}
		if (enqueue)
		{
			_receivedMessages.Enqueue(message);
			MessageEnqueued?.Invoke(this, EventArgs.Empty);
		}
		else
		{
			message.Release();
		}
	}

	/// <summary>
	/// Called when the input channel has closed.
	/// </summary>
	private void OnInputChannelClosed(object? sender, EventArgs e)
	{
		Close();
	}
}
