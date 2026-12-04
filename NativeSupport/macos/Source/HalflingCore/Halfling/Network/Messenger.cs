using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Halfling.Timing;

namespace Halfling.Network;

/// <summary>
/// Connects with other Messenger objects, allowing messages to be sent to and received from those other Messengers.
/// </summary>
public class Messenger : IConnectionManager<Connection>, IEnumerable<Connection>, IEnumerable
{
	/// <summary>
	/// Implements the LocalConnection base class to be the local interface to another Messenger in the same application.
	/// </summary>
	private class InternalLocalConnection : LocalConnection
	{
		private InternalLocalConnection _target;

		private readonly Queue<Message> _queuedOutgoingMessages = new Queue<Message>();

		private readonly Queue<Message> _queuedIncomingMessages = new Queue<Message>();

		private readonly Queue<Message> _receivedMessages = new Queue<Message>();

		/// <summary>
		/// Gets the number of received messages in the message queue.
		/// </summary>
		public override int QueuedMessageCount => _receivedMessages.Count;

		/// <summary>
		/// Gets the Messenger to which this LocalConnection is an interface to.
		/// </summary>
		public override Messenger TargetMessenger => _target.LocalMessenger;

		/// <summary>
		/// Creates a new InternalLocalClient without a target.
		/// </summary>
		public InternalLocalConnection(MessengerID id, Messenger localMessenger)
			: base(id, localMessenger)
		{
			_target = null;
		}

		/// <summary>
		/// Creates a new InternalLocalClient with the specified target.
		/// </summary>
		public InternalLocalConnection(MessengerID id, Messenger localMessenger, InternalLocalConnection target)
			: this(id, localMessenger)
		{
			if (target._target == null)
			{
				target._target = this;
				_target = target;
				return;
			}
			throw new Exception("Internal Error: The specified target already has a target.");
		}

		/// <summary>
		/// Closes this Connection such that no more messages can be sent or received.
		/// </summary>
		public override void Close(MessageData? message = null)
		{
			if (IsOpen)
			{
				LocalMessenger._connections.Remove(TargetID);
				LocalMessenger.InvokeConnectionClosed(this, DisconnectionCause.DeliberateLocal, NotRespondingCause.None, null);
				LocalMessenger.LocalConnections.InvokeConnectionClosed(this, DisconnectionCause.DeliberateLocal, NotRespondingCause.None, null);
				InvokeClosed(DisconnectionCause.DeliberateLocal, NotRespondingCause.None, null);
				TargetMessenger._pendingDisconnections.Enqueue(LocalMessenger.UniqueID);
			}
		}

		/// <summary>
		/// Sends the specified message through this Connection.
		/// </summary>
		/// <param name="mode">What guarantees of reliability are required for the message.</param>
		/// <param name="streamIndex">The index of the stream in which the message will be ordered.</param>
		public override void SendMessage(MessageData data, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0)
		{
			if (data == null)
			{
				throw new ArgumentNullException("data");
			}
			if (!IsOpen)
			{
				throw new InvalidOperationException("Cannot send messages through an unopened connection.");
			}
			Message message = Message.Alloc(data, LocalMessenger.UniqueID, null, null, mode, streamIndex);
			_queuedOutgoingMessages.Enqueue(message);
		}

		/// <summary>
		/// Dequeues and returns a received message.
		/// The caller will own a reference to the returned Message object and is responsible for calling its Release() method when it is no longer in use.
		/// </summary>
		public override Message DequeueMessage()
		{
			if (!IsOpen)
			{
				throw new InvalidOperationException("Cannot send messages through an unopened connection.");
			}
			if (_receivedMessages.Count == 0)
			{
				throw new InvalidOperationException("There are no queued messages to receive.");
			}
			Message ret = _receivedMessages.Dequeue();
			InvokeMessageDequeued();
			return ret;
		}

		/// <summary>
		/// Receives all incoming messages from the matching InternalLocalConnection on the target Messenger.
		/// </summary>
		public void ReceiveMessages()
		{
			while (_queuedIncomingMessages.Count > 0)
			{
				Message message = _queuedIncomingMessages.Dequeue();
				InvokeMessageReceived(message, out var enqueue);
				if (enqueue)
				{
					_receivedMessages.Enqueue(message);
					InvokeMessageEnqueued();
				}
				else
				{
					message.Release();
				}
			}
		}

		/// <summary>
		/// Sends all outgoing messages to the matching InternalLocalConnection on the target Messenger.
		/// </summary>
		public void SendMessages()
		{
			while (_queuedOutgoingMessages.Count > 0)
			{
				Message message = _queuedOutgoingMessages.Dequeue();
				_target._queuedIncomingMessages.Enqueue(message);
			}
		}

		/// <summary>
		/// Returns the best-performing length of a message sent through this channel using the specified transmit mode.
		/// </summary>
		public override int GetIdealMessageLength(TransmitMode mode)
		{
			return int.MaxValue;
		}
	}

	/// <summary>
	/// A collection that contains only the LocalConnections active in the Messenger.
	/// </summary>
	public sealed class LocalConnectionManager : IConnectionManager<LocalConnection>, IEnumerable<LocalConnection>, IEnumerable
	{
		private readonly Messenger _mes;

		/// <summary>
		/// Gets the number of other Messengers currently connected.
		/// </summary>
		public int ConnectionCount => _mes._connections.Count;

		/// <summary>
		/// Gets the Connection object that represents the connection to the specified Messenger.
		/// </summary>
		public LocalConnection this[MessengerID messengerID] => _mes._connections[messengerID];

		/// <summary>
		/// Invoked when a LocalConnection has been opened with the Messenger.
		/// </summary>
		public event EventHandler<ConnectionEventArgs<LocalConnection>>? ConnectionOpened;

		/// <summary>
		/// Invoked when a LocalConnection with the Messenger has been closed.
		/// </summary>
		public event EventHandler<ConnectionClosedEventArgs<LocalConnection>>? ConnectionClosed;

		/// <summary>
		/// Creates a new LocalConnectionManager.
		/// </summary>
		internal LocalConnectionManager(Messenger mes)
		{
			_mes = mes;
		}

		/// <summary>
		/// Closes the specified LocalConnection.
		/// </summary>
		public void CloseConnection(MessengerID messengerID)
		{
			if (!IsConnectedTo(messengerID))
			{
				throw new InvalidOperationException("The specified LocalConnection is not connected to the Messenger");
			}
			_mes.CloseConnection(messengerID);
		}

		/// <summary>
		/// Closes the specified Connection.
		/// </summary>
		void IConnectionManager<LocalConnection>.CloseConnection(MessengerID messengerID, MessageData? message)
		{
			CloseConnection(messengerID);
		}

		/// <summary>
		/// Closes all LocalConnections currently active with the Messenger.
		/// </summary>
		public void CloseAllConnections()
		{
			foreach (LocalConnection lc in new List<LocalConnection>(this))
			{
				lc.Close();
			}
		}

		/// <summary>
		/// Closes all Connections currently active with this connection manager.
		/// </summary>
		void IConnectionManager<LocalConnection>.CloseAllConnections(MessageData? message)
		{
			CloseAllConnections();
		}

		/// <summary>
		/// Returns whether the specified LocalConnection is currently active for the Messenger.
		/// </summary>
		public bool IsConnectedTo(MessengerID messengerID)
		{
			return _mes._connections.ContainsKey(messengerID);
		}

		/// <summary>
		/// Returns an enumerator that iterates through the LocalConnections active for the Messenger.
		/// </summary>
		public IEnumerator<LocalConnection> GetEnumerator()
		{
			return _mes._connections.Values.GetEnumerator();
		}

		/// <summary>
		/// Returns an enumerator that iterates through the LocalConnections active for the Messenger.
		/// </summary>
		IEnumerator IEnumerable.GetEnumerator()
		{
			return GetEnumerator();
		}

		/// <summary>
		/// Invokes the ConnectionOpened event.
		/// </summary>
		internal void InvokeConnectionOpened(LocalConnection connection)
		{
			ConnectionOpened?.Invoke(this, new ConnectionEventArgs<LocalConnection>(connection));
		}

		/// <summary>
		/// Invokes the ConnectionClosed event.
		/// </summary>
		internal void InvokeConnectionClosed(LocalConnection connection, DisconnectionCause cause, NotRespondingCause notRespondingCause, Message? message)
		{
			ConnectionClosed?.Invoke(this, new ConnectionClosedEventArgs<LocalConnection>(connection, cause, notRespondingCause, message));
		}
	}

	private readonly Queue<InternalLocalConnection> _pendingConnections = new Queue<InternalLocalConnection>();

	private readonly Queue<MessengerID> _pendingDisconnections = new Queue<MessengerID>();

	private readonly Dictionary<MessengerID, InternalLocalConnection> _connections = new Dictionary<MessengerID, InternalLocalConnection>();

	private readonly RealTimeClock _clock = new RealTimeClock();

	private ChannelSplitter8? _multicastSplitter;

	/// <summary>
	/// Gets the number of other Messengers currently connected to this Messenger.
	/// </summary>
	public virtual int ConnectionCount => _connections.Count;

	/// <summary>
	/// Gets the Connection object that represents the connection to the specified Messenger.
	/// </summary>
	public virtual Connection this[MessengerID messengerID] => _connections[messengerID];

	/// <summary>
	/// Gets a collection of only the LocalConnections active for this Messenger.
	/// </summary>
	public LocalConnectionManager LocalConnections { get; }

	/// <summary>
	/// Gets the identifier unique within the entire world to this Messenger.
	/// </summary>
	public MessengerID UniqueID { get; } = MessengerID.NewRandom();

	/// <summary>
	/// Gets the ChannelMulticaster used to send and receive messages from all Connections.
	/// </summary>
	public ChannelMulticaster<Connection> Multicaster { get; }

	/// <summary>
	/// Gets the current time of the network clock.
	/// </summary>
	public Time ClockTime => _clock.Time;

	/// <summary>
	/// Invoked when a Connection has been opened.
	/// </summary>
	public event EventHandler<ConnectionEventArgs<Connection>>? ConnectionOpened;

	/// <summary>
	/// Invoked when a Connection has been closed.
	/// </summary>
	public event EventHandler<ConnectionClosedEventArgs<Connection>>? ConnectionClosed;

	/// <summary>
	/// Invoked immediately after messages are received.
	/// </summary>
	public event EventHandler<EventArgs>? BeforeReceiveMessages;

	/// <summary>
	/// Invokes immediately after messages are received.
	/// </summary>
	public event EventHandler<EventArgs>? AfterReceiveMessages;

	/// <summary>
	/// Invoked immediately before messages are sent.
	/// </summary>
	public event EventHandler<EventArgs>? BeforeSendMessages;

	/// <summary>
	/// Invoked immediately after messages are sent.
	/// </summary>
	public event EventHandler<EventArgs>? AfterSendMessages;

	/// <summary>
	/// Creates a new Messenger.
	/// </summary>
	public Messenger()
	{
		LocalConnections = new LocalConnectionManager(this);
		Multicaster = new ChannelMulticaster<Connection>(this);
	}

	/// <summary>
	/// Receives pending incoming messages.
	/// </summary>
	public void ReceiveMessages()
	{
		_clock.AdvanceRealTime();
		BeforeReceiveMessages?.Invoke(this, EventArgs.Empty);
		HandlePendingConnections();
		HandlePendingDisconnections();
		foreach (InternalLocalConnection lc in _connections.Values)
		{
			lc.ReceiveMessages();
		}
		SubclassReceiveMessages();
		AfterReceiveMessages?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Sends pending outgoing messages if enough time has elapsed since the last messages were sent.
	/// </summary>
	public void SendMessages()
	{
		_clock.AdvanceRealTime();
		BeforeSendMessages?.Invoke(this, EventArgs.Empty);
		foreach (InternalLocalConnection lc in _connections.Values)
		{
			lc.SendMessages();
		}
		SubclassSendMessages();
		AfterSendMessages?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Receives and then sends pending messages.
	/// This method is equivalent to calling ReceiveMessages()
	/// immediately followed by SendMessages().
	/// </summary>
	public void SendReceiveMessages()
	{
		ReceiveMessages();
		SendMessages();
	}

	/// <summary>
	/// Connects this Messenger to the specified other Messenger.
	/// </summary>
	/// <returns>The LocalConnection that is the interface to the specified Messenger.</returns>
	public LocalConnection ConnectTo(Messenger target)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		if (target == this)
		{
			throw new ArgumentException("Target Messenger cannot be this same Messenger.", "target");
		}
		if (_connections.ContainsKey(target.UniqueID) || _pendingConnections.Any((InternalLocalConnection c) => c.TargetID == target.UniqueID))
		{
			throw new ArgumentException($"Already connected to messenger with ID {target.UniqueID}.");
		}
		InternalLocalConnection toThem = new InternalLocalConnection(target.UniqueID, this);
		InternalLocalConnection toUs = new InternalLocalConnection(UniqueID, target, toThem);
		_connections.Add(toThem.TargetID, toThem);
		InvokeConnectionOpened(toThem);
		LocalConnections.InvokeConnectionOpened(toThem);
		target._pendingConnections.Enqueue(toUs);
		return toThem;
	}

	/// <summary>
	/// Closes the specified Connection.
	/// </summary>
	/// <param name="message">A message to send to the Messenger at the opposite end of the Connection.</param>
	public virtual void CloseConnection(MessengerID messengerID, MessageData? message = null)
	{
		if (!IsConnectedTo(messengerID))
		{
			throw new InvalidOperationException($"Connection {messengerID} is not open.");
		}
		InternalLocalConnection lc = _connections[messengerID];
		lc.Close();
	}

	/// <summary>
	/// Closes all Connections currently active for this Messenger.
	/// </summary>
	/// <param name="message">A message to send to the Messenger at the opposite end of the Connection.</param>
	public void CloseAllConnections(MessageData? message = null)
	{
		foreach (Connection c in new List<Connection>(this))
		{
			CloseConnection(c.TargetID, message);
		}
	}

	/// <summary>
	/// Returns whether there is currently a connection open to the specified Messenger.
	/// </summary>
	public virtual bool IsConnectedTo(MessengerID messengerID)
	{
		return _connections.ContainsKey(messengerID);
	}

	/// <summary>
	/// Returns an enumerator that iterates through the Connections active for this Messenger.
	/// </summary>
	public virtual IEnumerator<Connection> GetEnumerator()
	{
		return LocalConnections.Cast<Connection>().GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through the Connections active for this Messenger.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns the debug text to be printed by the Director.
	/// </summary>
	public virtual string GetDebugText()
	{
		StringBuilder ret = new StringBuilder();
		StringBuilder stringBuilder = ret;
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(1, 1, stringBuilder);
		handler.AppendFormatted(GetType().Name);
		handler.AppendLiteral("\n");
		stringBuilder2.Append(ref handler);
		using (IEnumerator<Connection> enumerator = GetEnumerator())
		{
			while (enumerator.MoveNext())
			{
				Connection c = enumerator.Current;
				stringBuilder = ret;
				StringBuilder stringBuilder3 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(14, 1, stringBuilder);
				handler.AppendLiteral("\tConnection: ");
				handler.AppendFormatted(c.GetDebugText());
				handler.AppendLiteral("\n");
				stringBuilder3.Append(ref handler);
			}
		}
		return ret.ToString();
	}

	/// <summary>
	/// Returns a ChannelByteSplitter attached to the Multicaster.
	/// If no such ChannelByteSplitter has been created, then it will be created.
	/// </summary>
	public ChannelSplitter8 GetMulticastSplitter()
	{
		return _multicastSplitter ?? (_multicastSplitter = new ChannelSplitter8(Multicaster));
	}

	/// <summary>
	/// Returns a task that is completed after the specified amount of time elapses.
	/// </summary>
	public Task UntilElapsed(Time elapsed)
	{
		return _clock.UntilElapsed(elapsed);
	}

	/// <summary>
	/// Returns a task that is completed on or after the specified time.
	/// </summary>
	public Task UntilTime(Time time)
	{
		return _clock.UntilTime(time);
	}

	/// <summary>
	/// Handles all pending local connections.
	/// </summary>
	private void HandlePendingConnections()
	{
		while (_pendingConnections.Count > 0)
		{
			InternalLocalConnection lc = _pendingConnections.Dequeue();
			_connections.Add(lc.TargetID, lc);
			InvokeConnectionOpened(lc);
			LocalConnections.InvokeConnectionOpened(lc);
		}
	}

	/// <summary>
	/// Handles all pending disconnections.
	/// </summary>
	private void HandlePendingDisconnections()
	{
		while (_pendingDisconnections.Count > 0)
		{
			MessengerID mid = _pendingDisconnections.Dequeue();
			if (IsConnectedTo(mid))
			{
				CloseConnection(mid);
			}
		}
	}

	/// <summary>
	/// Should be overridden by derived classes to receive messages.
	/// </summary>
	protected virtual void SubclassReceiveMessages()
	{
	}

	/// <summary>
	/// Should be overridden by derived classes to send messages.
	/// </summary>
	protected virtual void SubclassSendMessages()
	{
	}

	/// <summary>
	/// Invokes the ConnectionOpened event.
	/// </summary>
	protected void InvokeConnectionOpened(Connection connection)
	{
		ConnectionOpened?.Invoke(this, new ConnectionEventArgs<Connection>(connection));
	}

	/// <summary>
	/// Invokes the ConnectionClosed event.
	/// </summary>
	protected void InvokeConnectionClosed(Connection connection, DisconnectionCause cause, NotRespondingCause notRespondingCause, Message? message)
	{
		ConnectionClosed?.Invoke(this, new ConnectionClosedEventArgs<Connection>(connection, cause, notRespondingCause, message));
	}
}
