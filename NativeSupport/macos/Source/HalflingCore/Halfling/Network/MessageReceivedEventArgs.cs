using System;

namespace Halfling.Network;

/// <summary>
/// Stores data for a MessageReceived event.
/// </summary>
public class MessageReceivedEventArgs : EventArgs
{
	/// <summary>
	/// Gets the received Message.
	/// </summary>
	public Message Message { get; }

	/// <summary>
	/// Gets or sets whether the received message should be enqueued for later retrieval.
	/// The default is false when an event is handled.
	/// </summary>
	public bool Enqueue { get; set; }

	/// <summary>
	/// Creates a new MessageReceivedEventArgs.
	/// </summary>
	public MessageReceivedEventArgs(Message message, bool enqueue)
	{
		if (message == null)
		{
			throw new ArgumentNullException("message");
		}
		Message = message;
		Enqueue = enqueue;
	}
}
