using System;

namespace Halfling.Network;

/// <summary>
/// Stores data for a MessageReceived event of a SerializedChannel.
/// </summary>
public class DeserializedMessageReceivedEventArgs<TObject> : MessageReceivedEventArgs
{
	/// <summary>
	/// Gets the received message with deserialized object.
	/// </summary>
	public new DeserializedMessage<TObject> Message { get; }

	/// <summary>
	/// Creates a new DeserializedMessageReceivedEventArgs.
	/// </summary>
	public DeserializedMessageReceivedEventArgs(DeserializedMessage<TObject> message, bool enqueue)
		: base(message, enqueue)
	{
		if (message == null)
		{
			throw new ArgumentNullException("message");
		}
		Message = message;
	}
}
