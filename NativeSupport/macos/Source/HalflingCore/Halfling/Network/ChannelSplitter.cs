using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Halfling.Network;

/// <summary>
/// Splits a single Channel into multiple sub-Channels, each identified by a generic identifier.
/// </summary>
public abstract class ChannelSplitter<TIdentifier> : IEnumerable<SplitChannel<TIdentifier>>, IEnumerable, IDisposable where TIdentifier : notnull
{
	/// <summary>
	/// The internal implementation of SplitChannel.
	/// </summary>
	private class InternalSplitChannel : SplitChannel<TIdentifier>
	{
		private readonly ChannelSplitter<TIdentifier> _splitter;

		private readonly Queue<Message> _receivedMessages = new Queue<Message>();

		/// <summary>
		/// Gets the number of received messages in the message queue.
		/// </summary>
		public override int QueuedMessageCount => _receivedMessages.Count;

		/// <summary>
		/// Returns whether this SplitChannel is currently open.
		/// </summary>
		public override bool IsOpen
		{
			get
			{
				lock (_splitter._channels)
				{
					return _splitter.IsChannelOpen(UniqueID) && _splitter[UniqueID] == this;
				}
			}
		}

		/// <summary>
		/// Gets the Connections to which this Channel can possibly send.
		/// </summary>
		public override IEnumerable<Connection> Connections => _splitter._baseChannel.Connections;

		/// <summary>
		/// Creates a new InternalSplitChannel of the specified ID.
		/// </summary>
		public InternalSplitChannel(ChannelSplitter<TIdentifier> splitter, TIdentifier id)
			: base(id)
		{
			_splitter = splitter;
		}

		/// <summary>
		/// Closes this Channel such that no more messages can be sent or received.
		/// </summary>
		public override void Close()
		{
			lock (_splitter._channels)
			{
				if (IsOpen)
				{
					_splitter._channels.Remove(UniqueID);
					InvokeClosed();
				}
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
			if (!IsOpen)
			{
				throw new ObjectDisposedException(GetType().Name, "The SplitChannel is closed.");
			}
			if (data == null)
			{
				throw new ArgumentNullException("data");
			}
			using MessageData newData = GetBaseChannelData(data, ref streamIndex);
			_splitter._baseChannel.SendMessage(newData, mode, streamIndex, connectionFilter);
		}

		/// <summary>
		/// Sends the specified message through this Channel to the specified Connection.
		/// If the specified connection is not a connection to which this channel can send, then the message will not be sent.
		/// </summary>
		/// <param name="mode">What guarantees of reliability are required for the message.</param>
		/// <param name="streamIndex">The index of the stream in which the message will be ordered.</param>
		public override void SendMessageTo(MessageData data, Connection connection, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0)
		{
			if (!IsOpen)
			{
				throw new ObjectDisposedException(GetType().Name, "The SplitChannel is closed.");
			}
			if (data == null)
			{
				throw new ArgumentNullException("data");
			}
			using MessageData newData = GetBaseChannelData(data, ref streamIndex);
			_splitter._baseChannel.SendMessageTo(newData, connection, mode, streamIndex);
		}

		/// <summary>
		/// Dequeues and returns a received message.
		/// The caller will own a reference to the returned Message object and is responsible for calling its Release() method when it is no longer in use.
		/// </summary>
		public override Message DequeueMessage()
		{
			if (!IsOpen)
			{
				throw new ObjectDisposedException(GetType().Name, "The SplitChannel is closed.");
			}
			if (_receivedMessages.Count == 0)
			{
				throw new InvalidOperationException("There are no queued messages to receive.");
			}
			Message ret = _receivedMessages.Dequeue();
			InvokeMessageDequeued();
			return ret;
		}

		/// <summary>
		/// Receives the specified message.
		/// </summary>
		public void ReceiveMessage(Message message)
		{
			InvokeMessageReceived(message, out var enqueue);
			if (enqueue)
			{
				message.Retain();
				_receivedMessages.Enqueue(message);
				InvokeMessageEnqueued();
			}
		}

		/// <summary>
		/// Returns the best-performing length of a message sent through this channel using the specified transmit mode.
		/// </summary>
		public override int GetIdealMessageLength(TransmitMode mode)
		{
			return _splitter._baseChannel.GetIdealMessageLength(mode) - _splitter.GetIdentifierSize();
		}

		/// <summary>
		/// Given the specified user data, returns new data containing the user data and additional required metadata.
		/// </summary>
		private MessageData GetBaseChannelData(MessageData userData, ref byte streamIndex)
		{
			MemoryStream userDataStream = userData.GetStream();
			MessageData newData = MessageData.Alloc();
			BinaryWriter newDataWriter = newData.GetWriter();
			_splitter.WriteIdentifier(newDataWriter, UniqueID, ref streamIndex);
			newDataWriter.Write(userDataStream.GetBuffer(), 0, (int)userDataStream.Length);
			return newData;
		}
	}

	private readonly IChannel _baseChannel;

	private readonly Dictionary<TIdentifier, InternalSplitChannel> _channels = new Dictionary<TIdentifier, InternalSplitChannel>();

	private bool _closed;

	/// <summary>
	/// Returns the number of opened sub-Channels.
	/// </summary>
	public int ChannelCount => _channels.Count;

	/// <summary>
	/// Returns the sub-Channel with the specified unique identifier.
	/// </summary>
	public SplitChannel<TIdentifier> this[TIdentifier id]
	{
		get
		{
			lock (_channels)
			{
				return _channels[id];
			}
		}
	}

	/// <summary>
	/// If true, an exception will be thrown if a message is received for an unopened sub-Channel.
	/// </summary>
	public bool ThrowIfChannelNotOpen { get; set; } = true;

	/// <summary>
	/// Returns whether this ChannelSplitter is currently open.
	/// </summary>
	public bool IsOpen => !_closed;

	/// <summary>
	/// Invoked when this ChannelSplitter has been closed.
	/// </summary>
	public event EventHandler<EventArgs>? Closed;

	/// <summary>
	/// Creates a new ChannelSplitter that routes messages to and from the specified base Channel.
	/// </summary>
	/// <param name="baseChannel">The base Channel from and to which messages are routed.</param>
	/// <param name="initialChannels">
	/// The number of initial sub-Channels to create.
	/// </param>
	protected ChannelSplitter(IChannel baseChannel, int initialChannels = 0)
	{
		if (baseChannel == null)
		{
			throw new ArgumentNullException("baseChannel");
		}
		_baseChannel = baseChannel;
		_baseChannel.MessageReceived += OnMessageReceived;
		_baseChannel.Closed += OnBaseChannelClosed;
		for (int i = 0; i < initialChannels; i++)
		{
			OpenChannel();
		}
	}

	/// <summary>
	/// Closes this ChannelSplitter such that no more messages can be sent or received.
	/// </summary>
	void IDisposable.Dispose()
	{
		Close();
	}

	/// <summary>
	/// Closes this ChannelSplitter such that no more messages can be sent or received.
	/// </summary>
	public void Close()
	{
		_baseChannel.MessageReceived -= OnMessageReceived;
		_baseChannel.Closed -= OnBaseChannelClosed;
		CloseAllChannels();
		_closed = true;
		Closed?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Opens and returns a new sub-Channel. The sub-Channel's identifier will be chosen using a deterministic algorithm.
	/// </summary>
	public SplitChannel<TIdentifier> OpenChannel()
	{
		lock (_channels)
		{
			return OpenChannel(GetAvailableChannelID());
		}
	}

	/// <summary>
	/// Opens and returns a new sub-Channel with the specified identifier unique to this ChannelSplitter.
	/// </summary>
	public SplitChannel<TIdentifier> OpenChannel(TIdentifier id)
	{
		if (_closed)
		{
			throw new ObjectDisposedException(GetType().Name, "The ChannelSplitter is not open.");
		}
		if (IsChannelOpen(id))
		{
			throw new InvalidOperationException($"The SplitChannel {id} is already open.");
		}
		InternalSplitChannel ret = new InternalSplitChannel(this, id);
		lock (_channels)
		{
			_channels.Add(id, ret);
			return ret;
		}
	}

	/// <summary>
	/// Closes the sub-Channel with the specified unique identifier.
	/// </summary>
	public void CloseChannel(TIdentifier id)
	{
		if (_closed)
		{
			throw new ObjectDisposedException(GetType().Name, "The ChannelSplitter is not open.");
		}
		if (!IsChannelOpen(id))
		{
			throw new InvalidOperationException($"The SplitChannel {id} is not open.");
		}
		lock (_channels)
		{
			_channels[id].Close();
		}
	}

	/// <summary>
	/// Closes all sub-Channels.
	/// </summary>
	public void CloseAllChannels()
	{
		if (_closed)
		{
			throw new ObjectDisposedException(GetType().Name, "The ChannelSplitter is not open.");
		}
		lock (_channels)
		{
			while (_channels.Count > 0)
			{
				_channels.Values.First().Close();
			}
		}
	}

	/// <summary>
	/// Returns whether the sub-Channel with the specified unique identifier is currently open for this ChannelSplitter.
	/// </summary>
	public bool IsChannelOpen(TIdentifier id)
	{
		lock (_channels)
		{
			return _channels.ContainsKey(id);
		}
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the open SplitChannels.
	/// </summary>
	public IEnumerator<SplitChannel<TIdentifier>> GetEnumerator()
	{
		return _channels.Values.GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the open SplitChannels.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns the next available channel identifier.
	/// </summary>
	public TIdentifier GetAvailableChannelID()
	{
		lock (_channels)
		{
			TIdentifier nextChannelID;
			do
			{
				nextChannelID = GetNextChannelID();
			}
			while (!IsChannelOpen(nextChannelID));
			return nextChannelID;
		}
	}

	/// <summary>
	/// Called when a message is received from the base Channel.
	/// </summary>
	private void OnMessageReceived(object? sender, MessageReceivedEventArgs e)
	{
		MemoryStream stream = e.Message.Data.GetStream();
		BinaryReader reader = e.Message.Data.GetReader(resetPosition: false);
		TIdentifier id = ReadIdentifier(reader, e.Message);
		if (_channels.TryGetValue(id, out InternalSplitChannel rc))
		{
			MessageData newData = MessageData.Alloc(stream, (int)(stream.Length - stream.Position));
			Message newMessage = Message.Alloc(newData, e.Message.SenderID, e.Message.SenderEP, e.Message.SourceChannel, e.Message.Mode, e.Message.StreamIndex);
			newData.Release();
			rc.ReceiveMessage(newMessage);
			newMessage.Release();
		}
		else if (ThrowIfChannelNotOpen)
		{
			throw new RoutingException<TIdentifier>(id);
		}
	}

	/// <summary>
	/// Called when the base channel is closed.
	/// </summary>
	private void OnBaseChannelClosed(object? sender, EventArgs e)
	{
		Close();
	}

	/// <summary>
	/// Returns a fresh, possibly-unused channel identifier.
	/// </summary>
	protected abstract TIdentifier GetNextChannelID();

	/// <summary>
	/// Reads an identifier from the specified BinaryReader.
	/// </summary>
	protected abstract TIdentifier ReadIdentifier(BinaryReader reader, Message msg);

	/// <summary>
	/// Writes the specified identifier to the specified BinaryWriter.
	/// </summary>
	protected abstract void WriteIdentifier(BinaryWriter writer, TIdentifier id, ref byte streamIndex);

	/// <summary>
	/// Returns the size in bytes of the identifier.
	/// </summary>
	protected abstract int GetIdentifierSize();
}
