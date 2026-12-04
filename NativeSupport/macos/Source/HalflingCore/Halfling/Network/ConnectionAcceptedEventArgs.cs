using System;

namespace Halfling.Network;

/// <summary>
/// Stores data for a ConnectionAccepted event.
/// </summary>
public class ConnectionAcceptedEventArgs : ConnectionEventArgs<RemoteConnection>
{
	/// <summary>
	/// Gets the message sent by the remote NetworkMessenger with the connection acceptance.
	/// </summary>
	public Message Message { get; }

	/// <summary>
	/// Creates a new ConnectionAcceptedEventArgs.
	/// </summary>
	public ConnectionAcceptedEventArgs(RemoteConnection connection, Message message)
		: base(connection)
	{
		if (message == null)
		{
			throw new ArgumentNullException("message");
		}
		Message = message;
	}
}
