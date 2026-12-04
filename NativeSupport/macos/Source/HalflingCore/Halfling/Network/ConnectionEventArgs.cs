using System;

namespace Halfling.Network;

/// <summary>
/// Stores data for a Connection-related event.
/// </summary>
public class ConnectionEventArgs<TConnection> : EventArgs where TConnection : Connection
{
	/// <summary>
	/// Gets the Connection that is the subject of this event.
	/// </summary>
	public TConnection Connection { get; }

	/// <summary>
	/// Creates a new ConnectionEventArgs.
	/// </summary>
	public ConnectionEventArgs(TConnection connection)
	{
		if (connection == null)
		{
			throw new ArgumentNullException("connection");
		}
		Connection = connection;
	}
}
