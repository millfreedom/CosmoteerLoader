namespace Halfling.Network;

/// <summary>
/// Stores the result of a request to connect to a remote NetworkMessenger.
/// </summary>
public class ConnectionResult
{
	/// <summary>
	/// Indicates the result of the attempt to connect to the other NetworkMessenger.
	/// </summary>
	public ConnectionResponse Response { get; }

	/// <summary>
	/// If Response is Accepted, gets the resulting RemoteConnection object, otherwise null.
	/// </summary>
	public RemoteConnection? Connection { get; }

	/// <summary>
	/// If Response is either Accepted or Denied, gets the message returned by the other NetworkMessenger, otherwise null.
	/// </summary>
	public Message? Message { get; }

	/// <summary>
	/// Creates a new ConnectionResult.
	/// </summary>
	private ConnectionResult(ConnectionResponse response, RemoteConnection? connection, Message? message)
	{
		Response = response;
		Connection = connection;
		Message = message;
	}

	/// <summary>
	/// Creates a new ConnectionResult indicating that the connection request was accepted.
	/// </summary>
	public static ConnectionResult CreateAccepted(RemoteConnection connection, Message message)
	{
		return new ConnectionResult(ConnectionResponse.Accepted, connection, message);
	}

	/// <summary>
	/// Creates a new ConnectionResult indicating that the connection request was denied.
	/// </summary>
	public static ConnectionResult CreateDenied(Message message)
	{
		return new ConnectionResult(ConnectionResponse.Denied, null, message);
	}

	/// <summary>
	/// Creates a new ConnectionResult indicating that the connection request timed out.
	/// </summary>
	public static ConnectionResult CreateTimedOut()
	{
		return new ConnectionResult(ConnectionResponse.TimedOut, null, null);
	}

	/// <summary>
	/// Creates a new ConnectionResult indicating that the connection request was canceled.
	/// </summary>
	public static ConnectionResult CreateCanceled()
	{
		return new ConnectionResult(ConnectionResponse.Canceled, null, null);
	}
}
