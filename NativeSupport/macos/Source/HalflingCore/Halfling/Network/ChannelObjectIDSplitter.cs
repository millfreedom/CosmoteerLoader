using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Halfling.Network;

/// <summary>
/// Splits a single Channel into multiple sub-Channels, each identifier by an NetObjectID.
/// </summary>
public class ChannelObjectIDSplitter : IEnumerable<SplitChannel<NetObjectID>>, IEnumerable, IDisposable
{
	/// <summary>
	/// The internal implementation of SplitObjectChannel.
	/// </summary>
	private class InternalSplitObjectChannel : SplitChannel<NetObjectID>
	{
		private readonly ChannelObjectIDSplitter _splitter;

		private readonly Queue<Message> _receivedMessages = new Queue<Message>();

		/// <summary>
		/// Gets the number of received messages in the message queue.
		/// </summary>
		public override int QueuedMessageCount => _receivedMessages.Count;

		/// <summary>
		/// Gets whether this SplitObjectChannel is currently open.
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
		/// Creates a new InternalSplitObjectChannel of the specified object ID.
		/// </summary>
		public InternalSplitObjectChannel(ChannelObjectIDSplitter splitter, NetObjectID objectID)
			: base(objectID)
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
				throw new ObjectDisposedException(GetType().Name, "The SplitObjectChannel is closed.");
			}
			if (data == null)
			{
				throw new ArgumentNullException("data");
			}
			if (connectionFilter != null)
			{
				foreach (Connection connection in _splitter._baseChannel.Connections.Where((Connection c) => connectionFilter(c.TargetID)))
				{
					SendMessageTo(data, connection, mode, streamIndex);
				}
				return;
			}
			foreach (Connection connection2 in _splitter._baseChannel.Connections)
			{
				SendMessageTo(data, connection2, mode, streamIndex);
			}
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
				throw new ObjectDisposedException(GetType().Name, "The SplitObjectChannel is closed.");
			}
			if (data == null)
			{
				throw new ArgumentNullException("data");
			}
			if (connection == null)
			{
				throw new ArgumentNullException("connection");
			}
			using MessageData newData = GetBaseChannelData(data, connection.TargetID, ref mode);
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
				throw new ObjectDisposedException(GetType().Name, "The SplitObjectChannel is closed.");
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
			if (_splitter._aliases.AliasByteLength == 0)
			{
				return _splitter._baseChannel.GetIdealMessageLength(mode) - 8;
			}
			return _splitter._baseChannel.GetIdealMessageLength(mode) - _splitter._aliases.AliasByteLength;
		}

		/// <summary>
		/// Given the specified user data, returns new data containing the user data and additional required metadata.
		/// </summary>
		private MessageData GetBaseChannelData(MessageData userData, MessengerID messengerID, ref TransmitMode mode)
		{
			MemoryStream userDataStream = userData.GetStream();
			MessageData newData = MessageData.Alloc();
			BinaryWriter newDataWriter = newData.GetWriter();
			lock (_splitter._aliases)
			{
				_splitter._aliases.Write(newDataWriter, UniqueID, messengerID, ref mode);
			}
			newDataWriter.Write(userDataStream.GetBuffer(), 0, (int)userDataStream.Length);
			return newData;
		}
	}

	private readonly IChannel _baseChannel;

	private readonly Dictionary<NetObjectID, InternalSplitObjectChannel> _channels = new Dictionary<NetObjectID, InternalSplitObjectChannel>();

	private readonly Dictionary<MessengerID, int> _nextObjectIndices = new Dictionary<MessengerID, int>();

	private readonly AliasManager<NetObjectID> _aliases;

	private bool _closed;

	/// <summary>
	/// Returns the number of opened sub-Channels.
	/// </summary>
	public int ChannelCount => _channels.Count;

	/// <summary>
	/// Returns the sub-Channel with the specified object identifier.
	/// </summary>
	public SplitChannel<NetObjectID> this[NetObjectID objectID]
	{
		get
		{
			lock (_channels)
			{
				return _channels[objectID];
			}
		}
	}

	/// <summary>
	/// If true, an exception will be thrown if a message is received for an unopened sub-Channel.
	/// </summary>
	public bool ThrowIfChannelNotOpen { get; set; } = true;

	/// <summary>
	/// Returns whether this ChannelObjectIDSplitter is currently open.
	/// </summary>
	public bool IsOpen => !_closed;

	/// <summary>
	/// Invoked when this ChannelObjectIDSplitter has been closed.
	/// </summary>
	public event EventHandler<EventArgs>? Closed;

	/// <summary>
	/// Creates a new ChannelObjectIDSplitter that routes messages to and from the specified base Channel.
	/// </summary>
	/// <param name="baseChannel">The base Channel from and to which messages are routed.</param>
	/// <param name="aliasSize">The size of the alias to use when aliasing ObjectIDs, or None to disable aliasing.</param>
	public ChannelObjectIDSplitter(IChannel baseChannel, AliasSize aliasSize = AliasSize.None)
	{
		if (baseChannel == null)
		{
			throw new ArgumentNullException("baseChannel");
		}
		_baseChannel = baseChannel;
		_baseChannel.MessageReceived += OnMessageReceived;
		_aliases = AliasManager<NetObjectID>.Create(aliasSize, WriteObjectID, ReadObjectID);
	}

	/// <summary>
	/// Closes this ChannelObjectIDSplitter such that no more messages can be sent or received.
	/// </summary>
	void IDisposable.Dispose()
	{
		Close();
	}

	/// <summary>
	/// Closes this ChannelObjectIDSplitter such that no more messages can be sent or received.
	/// </summary>
	public void Close()
	{
		_baseChannel.MessageReceived -= OnMessageReceived;
		CloseAllChannels();
		_closed = true;
		Closed?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Opens and returns a new sub-Channel for the specified owner. The sub-Channel's object index will be chosen using a deterministic algorithm.
	/// </summary>
	public SplitChannel<NetObjectID> OpenChannel(MessengerID ownerID)
	{
		lock (_channels)
		{
			int index = GetAvailableObjectIndex(ownerID);
			return OpenChannel(ownerID, index);
		}
	}

	/// <summary>
	/// Opens and returns a new sub-Channel with the specified object identifier unique to this ChannelSplitter.
	/// </summary>
	public SplitChannel<NetObjectID> OpenChannel(NetObjectID objectID)
	{
		if (_closed)
		{
			throw new ObjectDisposedException(GetType().Name, "The ChannelObjectIDSplitter is not open.");
		}
		if (IsChannelOpen(objectID))
		{
			throw new InvalidOperationException($"The SplitObjectChannel {objectID} is already open.");
		}
		InternalSplitObjectChannel ret = new InternalSplitObjectChannel(this, objectID);
		lock (_channels)
		{
			_channels.Add(objectID, ret);
			return ret;
		}
	}

	/// <summary>
	/// Opens and returns a new sub-Channel with the specified object identifier unique to this ChannelSplitter.
	/// </summary>
	public SplitChannel<NetObjectID> OpenChannel(MessengerID ownerID, int objectIndex)
	{
		return OpenChannel(new NetObjectID(ownerID, objectIndex));
	}

	/// <summary>
	/// Closes the sub-Channel with the specified object identifier.
	/// </summary>
	public void CloseChannel(NetObjectID objectID)
	{
		if (_closed)
		{
			throw new ObjectDisposedException(GetType().Name, "The ChannelObjectIDSplitter is not open.");
		}
		if (!IsChannelOpen(objectID))
		{
			throw new InvalidOperationException($"The SplitObjectChannel {objectID} is not open.");
		}
		lock (_channels)
		{
			_channels[objectID].Close();
		}
	}

	/// <summary>
	/// Closes all sub-Channels.
	/// </summary>
	public void CloseAllChannels()
	{
		if (_closed)
		{
			throw new ObjectDisposedException(GetType().Name, "The ChannelObjectIDSplitter is not open.");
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
	/// Returns whether the sub-Channel with the specified object identifier is currently open for this ChannelSplitter.
	/// </summary>
	public bool IsChannelOpen(NetObjectID objectID)
	{
		lock (_channels)
		{
			return _channels.ContainsKey(objectID);
		}
	}

	/// <summary>
	/// Returns whether the sub-Channel with the specified object identifier is currently open for this ChannelSplitter.
	/// </summary>
	public bool IsChannelOpen(MessengerID ownerID, int objectIndex)
	{
		return IsChannelOpen(new NetObjectID(ownerID, objectIndex));
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the open SplitObjectChannels.
	/// </summary>
	public IEnumerator<SplitChannel<NetObjectID>> GetEnumerator()
	{
		return _channels.Values.GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the open SplitObjectChannels.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns the next available object index for the specified owner.
	/// </summary>
	public int GetAvailableObjectIndex(MessengerID ownerID)
	{
		lock (_channels)
		{
			if (!_nextObjectIndices.TryGetValue(ownerID, out var nextIndex))
			{
				nextIndex = int.MinValue;
			}
			for (; IsChannelOpen(ownerID, nextIndex); nextIndex++)
			{
			}
			int ret = nextIndex++;
			_nextObjectIndices[ownerID] = nextIndex;
			return ret;
		}
	}

	/// <summary>
	/// Called when a message is received from the base Channel.
	/// </summary>
	private void OnMessageReceived(object? sender, MessageReceivedEventArgs e)
	{
		MemoryStream stream = e.Message.Data.GetStream();
		BinaryReader reader = e.Message.Data.GetReader(resetPosition: false);
		NetObjectID objectID = _aliases.Read(reader, e.Message.SenderID.Value);
		if (_channels.TryGetValue(objectID, out InternalSplitObjectChannel rc))
		{
			MessageData newData = MessageData.Alloc(stream, (int)(stream.Length - stream.Position));
			Message newMessage = Message.Alloc(newData, e.Message.SenderID, e.Message.SenderEP, e.Message.SourceChannel, e.Message.Mode, e.Message.StreamIndex);
			newData.Release();
			rc.ReceiveMessage(newMessage);
			newMessage.Release();
		}
		else if (ThrowIfChannelNotOpen)
		{
			throw new RoutingException<NetObjectID>(objectID);
		}
	}

	/// <summary>
	/// Reads an NetObjectID from the specified BinaryReader.
	/// </summary>
	private static NetObjectID ReadObjectID(BinaryReader reader)
	{
		MessengerID ownerID = reader.ReadMessengerID();
		int objectIndex = reader.ReadInt32();
		return new NetObjectID(ownerID, objectIndex);
	}

	/// <summary>
	/// Writes an NetObjectID to the specified BinaryWriter.
	/// </summary>
	private static void WriteObjectID(BinaryWriter writer, NetObjectID objectID)
	{
		writer.Write(objectID.OwnerID);
		writer.Write(objectID.ObjectIndex);
	}
}
