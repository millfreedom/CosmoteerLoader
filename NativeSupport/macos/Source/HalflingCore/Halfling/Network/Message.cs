using System.Net;
using Halfling.Pooling;

namespace Halfling.Network;

/// <summary>
/// Contains binary data and associated metadata for a single received message.
/// </summary>
public class Message : ReferenceCounted
{
	/// <summary>
	/// Gets the binary data contained in the message.
	/// </summary>
	public MessageData? Data { get; protected set; }

	/// <summary>
	/// Gets the identifier of the Messenger whose connection originated the message,
	/// or null if the message was not originated from a Connection, such as a LAN broadcast message.
	/// </summary>
	public MessengerID? SenderID { get; protected set; }

	/// <summary>
	/// Gets the sender's endpoint, or null if the message was not sent over the network.
	/// </summary>
	public EndPoint? SenderEP { get; protected set; }

	/// <summary>
	/// If the message was delivered through a ChannelCombiner, this will be set to the originating Channel.
	/// </summary>
	public IChannel? SourceChannel { get; protected set; }

	/// <summary>
	/// Gets how the message was transmitted.
	/// </summary>
	public TransmitMode Mode { get; protected set; }

	/// <summary>
	/// Gets the index of the stream on which the message was ordered.
	/// </summary>
	public byte StreamIndex { get; protected set; }

	/// <summary>
	/// Static constructor.
	/// </summary>
	static Message()
	{
		ObjectPool<Message>.Allocator = () => new Message();
		ObjectPool<Message>.NewBatchCount = 32;
	}

	/// <summary>
	/// Protected constructor to enforce recycle pattern.
	/// </summary>
	protected Message()
	{
	}

	/// <summary>
	/// Returns an existing recycled Message object, or creates a new one if there are none available.
	/// </summary>
	public static Message Alloc()
	{
		Message m = ObjectPool<Message>.Alloc();
		m._refCount = 1;
		return m;
	}

	/// <summary>
	/// Returns an existing recycled Message object, or creates a new one if there are none available.
	/// </summary>
	public static Message Alloc(MessageData? data, MessengerID? senderID, EndPoint? senderEP, IChannel? sourceChannel, TransmitMode mode, byte streamIndex)
	{
		Message m = Alloc();
		m.Data = data;
		m.Data?.Retain();
		m.SenderID = senderID;
		m.SenderEP = senderEP;
		m.SourceChannel = sourceChannel;
		m.Mode = mode;
		m.StreamIndex = streamIndex;
		return m;
	}

	/// <summary>
	/// Will be called when this object's reference count becomes zero.
	/// </summary>
	protected override void Destroy()
	{
		if (Data != null)
		{
			Data.Release();
			Data = null;
		}
		SenderID = null;
		SenderEP = null;
		SourceChannel = null;
		Mode = TransmitMode.Reliable;
		StreamIndex = 0;
		ObjectPool<Message>.Recycle(this);
	}
}
