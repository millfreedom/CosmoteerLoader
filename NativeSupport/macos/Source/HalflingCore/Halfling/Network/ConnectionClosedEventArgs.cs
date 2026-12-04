namespace Halfling.Network;

/// <summary>
/// Stores data for a Connection's Closed event.
/// </summary>
public class ConnectionClosedEventArgs<TConnection> : ConnectionEventArgs<TConnection> where TConnection : Connection
{
	/// <summary>
	/// Gets the cause of the disconnection.
	/// </summary>
	public DisconnectionCause Cause { get; }

	/// <summary>
	/// If the Cause is NotResponding, identifies the particular way in which the connection was deemed to be non-responsive.
	/// </summary>
	public NotRespondingCause NotRespondingCause { get; }

	/// <summary>
	/// Gets the message sent when the connection closed.
	/// </summary>
	public Message? Message { get; }

	/// <summary>
	/// Creates a new DisconnectedEventArgs.
	/// </summary>
	public ConnectionClosedEventArgs(TConnection connection, DisconnectionCause cause, NotRespondingCause notRespondingCause, Message? message)
		: base(connection)
	{
		Cause = cause;
		NotRespondingCause = notRespondingCause;
		Message = message;
	}
}
