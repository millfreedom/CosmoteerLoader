using System;
using System.Net;

namespace Halfling.Network;

/// <summary>
/// Stores data for a ConnectionDenied event.
/// </summary>
public class ConnectionDeniedEventArgs : EndPointEventArgs
{
	/// <summary>
	/// Gets the message sent by the remote NetworkMessenger with the connection denial.
	/// </summary>
	public Message Message { get; }

	/// <summary>
	/// Creates a new ConnectionDeniedEventArgs.
	/// </summary>
	public ConnectionDeniedEventArgs(EndPoint ep, Message message)
		: base(ep)
	{
		if (message == null)
		{
			throw new ArgumentNullException("message");
		}
		Message = message;
	}
}
