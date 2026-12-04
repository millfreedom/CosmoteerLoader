using System;

namespace Halfling.Network;

/// <summary>
/// Stores data for a ConnectionRequested event.
/// </summary>
public class ConnectionRequestedEventArgs : ConnectionEventArgs<RemoteConnection>
{
	private readonly Action<MessageData?> _acceptCallback;

	private readonly Action<MessageData?> _denyCallback;

	/// <summary>
	/// Gets the message sent with the connection request.
	/// </summary>
	public Message Message { get; }

	/// <summary>
	/// Creates a new ConnectionRequestedEventArgs.
	/// </summary>
	public ConnectionRequestedEventArgs(RemoteConnection connection, Message message, Action<MessageData?> acceptCallback, Action<MessageData?> denyCallback)
		: base(connection)
	{
		if (message == null)
		{
			throw new ArgumentNullException("message");
		}
		if (acceptCallback == null)
		{
			throw new ArgumentNullException("acceptCallback");
		}
		if (denyCallback == null)
		{
			throw new ArgumentNullException("denyCallback");
		}
		Message = message;
		_acceptCallback = acceptCallback;
		_denyCallback = denyCallback;
	}

	/// <summary>
	/// Accepts the connection request, optionally replying with the specified return message.
	/// If the connection is not explicitly accepted or denied, it will be denied with no return message.
	/// </summary>
	public void Accept(MessageData? returnMessage = null)
	{
		_acceptCallback(returnMessage);
	}

	/// <summary>
	/// Denies the connection request, optionally replying with the specified return message.
	/// If the connection is not explicitly accepted or denied, it will be denied with no return message.
	/// </summary>
	public void Deny(MessageData? returnMessage = null)
	{
		_denyCallback(returnMessage);
	}
}
