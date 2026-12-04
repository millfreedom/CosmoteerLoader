using System;
using System.Collections;
using System.Collections.Generic;

namespace Halfling.Network;

/// <summary>
/// Exposes methods that allow a collection of Connections to be managed.
/// </summary>
public interface IConnectionManager<TConnection> : IEnumerable<TConnection>, IEnumerable where TConnection : Connection
{
	/// <summary>
	/// Gets the number of Messengers currently connected.
	/// </summary>
	int ConnectionCount { get; }

	/// <summary>
	/// Gets the Connection object that represents the connection to the specified Messenger.
	/// </summary>
	TConnection this[MessengerID messengerID] { get; }

	/// <summary>
	/// Invoked when a Connection has been opened with this connection manager.
	/// </summary>
	event EventHandler<ConnectionEventArgs<TConnection>> ConnectionOpened;

	/// <summary>
	/// Invoked when a Connection with this connection manager has been closed.
	/// </summary>
	event EventHandler<ConnectionClosedEventArgs<TConnection>> ConnectionClosed;

	/// <summary>
	/// Closes the specified Connection.
	/// </summary>
	void CloseConnection(MessengerID messengerID, MessageData? message = null);

	/// <summary>
	/// Closes all Connections currently active with this connection manager.
	/// </summary>
	void CloseAllConnections(MessageData? message = null);

	/// <summary>
	/// Returns whether there is currently a connection open to the specified Messenger.
	/// </summary>
	bool IsConnectedTo(MessengerID messengerID);
}
