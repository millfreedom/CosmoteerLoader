using System;
using System.Collections;
using System.Collections.Generic;
using Halfling.Pooling;

namespace Halfling.Network;

/// <summary>
/// Stores a collection of Connections and automatically notifies about and removes any connections that close.
/// </summary>
public class ConnectionSet : ConnectionSet<Connection>
{
	/// <summary>
	/// Creates a new empty ConnectionSet.
	/// </summary>
	public ConnectionSet()
	{
	}

	/// <summary>
	/// Creates a new ConnectionSet with the specified initial connections.
	/// </summary>
	public ConnectionSet(IEnumerable<Connection> connections)
		: base(connections)
	{
	}
}
/// <summary>
/// Stores a collection of Connections and automatically notifies about and removes any connections that close.
/// </summary>
public class ConnectionSet<TConnection> : IConnectionManager<TConnection>, IEnumerable<TConnection>, IEnumerable where TConnection : Connection
{
	private readonly Dictionary<MessengerID, TConnection> _connections = new Dictionary<MessengerID, TConnection>();

	/// <summary>
	/// Gets the number of connections in this set.
	/// </summary>
	public int ConnectionCount => _connections.Count;

	/// <summary>
	/// Gets the Connection object that represents the connection to the specified Messenger.
	/// </summary>
	public TConnection this[MessengerID messengerID] => _connections[messengerID];

	/// <summary>
	/// Returns a multicaster that allows sending to and receiving from all connections in this set at once.
	/// </summary>
	public ChannelMulticaster<TConnection> Multicaster { get; }

	/// <summary>
	/// Invoked when a connection has been added to this set.
	/// </summary>
	public event EventHandler<ConnectionEventArgs<TConnection>>? ConnectionAdded;

	/// <summary>
	/// Invoked when a connection in this set has been removed, either because it was closed or because it was manually removed.
	/// </summary>
	public event EventHandler<ConnectionClosedEventArgs<TConnection>>? ConnectionRemoved;

	/// <summary>
	/// Invoked when a Connection has been opened with this connection manager.
	/// </summary>
	event EventHandler<ConnectionEventArgs<TConnection>>? IConnectionManager<TConnection>.ConnectionOpened
	{
		add
		{
			ConnectionAdded += value;
		}
		remove
		{
			ConnectionAdded -= value;
		}
	}

	/// <summary>
	/// Invoked when a Connection with this connection manager has been closed.
	/// </summary>
	event EventHandler<ConnectionClosedEventArgs<TConnection>>? IConnectionManager<TConnection>.ConnectionClosed
	{
		add
		{
			ConnectionRemoved += value;
		}
		remove
		{
			ConnectionRemoved -= value;
		}
	}

	/// <summary>
	/// Creates a new empty ConnectionSet.
	/// </summary>
	public ConnectionSet()
	{
		Multicaster = new ChannelMulticaster<TConnection>(this);
	}

	/// <summary>
	/// Creates a new ConnectionSet with the specified initial connections.
	/// </summary>
	public ConnectionSet(IEnumerable<TConnection> connections)
	{
		AddRange(connections);
		Multicaster = new ChannelMulticaster<TConnection>(this);
	}

	/// <summary>
	/// Adds the specified connection to this set.
	/// </summary>
	public void Add(TConnection connection)
	{
		if (connection == null)
		{
			throw new ArgumentNullException("connection");
		}
		_connections.Add(connection.TargetID, connection);
		connection.Closed += OnConnectionClosed;
		ConnectionAdded?.Invoke(this, new ConnectionEventArgs<TConnection>(connection));
	}

	/// <summary>
	/// Adds the specified collection of connections to this set.
	/// </summary>
	public void AddRange(IEnumerable<TConnection> connections)
	{
		if (connections == null)
		{
			throw new ArgumentNullException("connections");
		}
		foreach (TConnection connection in connections)
		{
			Add(connection);
		}
	}

	/// <summary>
	/// Removes the specified connection from this set but does not close the connection itself.
	/// </summary>
	public void Remove(MessengerID id)
	{
		TConnection connection = _connections[id];
		_connections.Remove(id);
		connection.Closed -= OnConnectionClosed;
		ConnectionRemoved?.Invoke(this, new ConnectionClosedEventArgs<TConnection>(connection, DisconnectionCause.RemovedFromSet, NotRespondingCause.None, null));
	}

	/// <summary>
	/// Removes all connections from this set.
	/// </summary>
	public void Clear()
	{
		using TempList<MessengerID> list = TempList<MessengerID>.Alloc(_connections.Keys);
		foreach (MessengerID id in list)
		{
			Remove(id);
		}
	}

	/// <summary>
	/// Closes the specified connection.
	/// </summary>
	public void CloseConnection(MessengerID messengerID, MessageData? message = null)
	{
		_connections[messengerID].Close(message);
	}

	/// <summary>
	/// Closes all connections currently in this set.
	/// </summary>
	public void CloseAllConnections(MessageData? message = null)
	{
		using TempList<MessengerID> list = TempList<MessengerID>.Alloc(_connections.Keys);
		foreach (MessengerID id in list)
		{
			_connections[id].Close(message);
		}
	}

	/// <summary>
	/// Returns an enumerator that iterates through all the connections in this set.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all the connections in this set.
	/// </summary>
	public IEnumerator<TConnection> GetEnumerator()
	{
		return _connections.Values.GetEnumerator();
	}

	/// <summary>
	/// Returns whether this set contains the specified connection.
	/// </summary>
	public bool Contains(MessengerID messengerID)
	{
		return _connections.ContainsKey(messengerID);
	}

	/// <summary>
	/// Returns whether this set contains the specified connection.
	/// </summary>
	public bool Contains(TConnection connection)
	{
		if (_connections.TryGetValue(connection.TargetID, out var c))
		{
			return c == connection;
		}
		return false;
	}

	/// <summary>
	/// Returns whether there is currently a connection open to the specified Messenger.
	/// </summary>
	bool IConnectionManager<TConnection>.IsConnectedTo(MessengerID messengerID)
	{
		return Contains(messengerID);
	}

	/// <summary>
	/// Called when a connection has been closed.
	/// </summary>
	private void OnConnectionClosed(object? sender, ConnectionClosedEventArgs<Connection> e)
	{
		TConnection connection = (TConnection)e.Connection;
		_connections.Remove(connection.TargetID);
		connection.Closed -= OnConnectionClosed;
		ConnectionRemoved?.Invoke(this, new ConnectionClosedEventArgs<TConnection>(connection, e.Cause, e.NotRespondingCause, e.Message));
	}
}
