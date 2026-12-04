using System.Net;
using Halfling.Pooling;

namespace Halfling.Network;

/// <summary>
/// Extends the Message class to contain a deserialized object.
/// </summary>
public class DeserializedMessage<TObject> : Message
{
	/// <summary>
	/// Gets the deserialized object.
	/// </summary>
	public TObject Object { get; private set; }

	/// <summary>
	/// Static constructor.
	/// </summary>
	static DeserializedMessage()
	{
		ObjectPool<DeserializedMessage<TObject>>.Allocator = () => new DeserializedMessage<TObject>();
	}

	/// <summary>
	/// Protected constructor to enforce recycle pattern.
	/// </summary>
	protected DeserializedMessage()
	{
	}

	/// <summary>
	/// Returns an existing recycled DeserializedMessage object, or creates a new one if there are none available.
	/// </summary>
	public new static DeserializedMessage<TObject> Alloc()
	{
		DeserializedMessage<TObject> dm = ObjectPool<DeserializedMessage<TObject>>.Alloc();
		dm._refCount = 1;
		return dm;
	}

	/// <summary>
	/// Returns an existing recycled DeserializedMessage object, or creates a new one if there are none available.
	/// </summary>
	public static DeserializedMessage<TObject> Alloc(TObject obj, MessageData data, MessengerID? senderID, EndPoint? senderEP, IChannel? sourceChannel, TransmitMode mode)
	{
		DeserializedMessage<TObject> dm = Alloc();
		dm.Data = data;
		dm.Data?.Retain();
		dm.SenderID = senderID;
		dm.SenderEP = senderEP;
		dm.SourceChannel = sourceChannel;
		dm.Mode = mode;
		dm.Object = obj;
		return dm;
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
		Object = default;
		ObjectPool<DeserializedMessage<TObject>>.Recycle(this);
	}
}
