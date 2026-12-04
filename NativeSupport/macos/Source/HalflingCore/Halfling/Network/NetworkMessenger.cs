using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Halfling.Collections;
using Halfling.IO;
using Halfling.Logging;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Timing;

namespace Halfling.Network;

/// <summary>
/// Extends the Messenger class to allow Connections with other NetworkMessenger across a network.
/// </summary>
public class NetworkMessenger : Messenger
{
	/// <summary>
	/// Specifies how a single message should be interpreted.
	/// </summary>
	private enum MessageType : byte
	{
		ConnectionRequest,
		ConnectionAccept,
		ConnectionDeny,
		ConnectionClose,
		ReliableUserMessage,
		UnreliableUserMessage,
		UnreliableUnorderedUserMessage,
		ReliableSplitMessageHeader,
		ReliableSplitMessageFragment,
		UnreliableSplitMessageHeader,
		UnreliableSplitMessageFragment,
		UnreliableUnorderedSplitMessageHeader,
		UnreliableUnorderedSplitMessageFragment,
		Ack,
		Ping,
		PingReturn
	}

	/// <summary>
	/// Stores flags that specify how a message is written.
	/// </summary>
	[Flags]
	private enum MessageFlags : byte
	{
		/// <summary>
		/// The mask to apply to the flags byte to get the MessageType.
		/// </summary>
		TypeMask = 0x1F,
		IsConsecutiveID = 0x80,
		IsSamePrevReliableID = 0x40,
		IsPreviousMessagePrevReliable = 0x20
	}

	/// <summary>
	/// Stores the state for a particular session with a particular remote messenger.
	/// </summary>
	private class SessionState(EndPoint endPoint, Time now)
	{
		public EndPoint EndPoint = endPoint;

		public InternalRemoteConnection? Connection;

		public readonly Dictionary<byte, SessionStreamState> Streams = new Dictionary<byte, SessionStreamState>();

		public readonly LinkedList<QueuedMessage> OutgoingQueue = new LinkedList<QueuedMessage>();

		public Time LastSentTime = now;

		public Time LastReceivedTime = now;

		public Time LastAckReceivedTime = Time.MinValue;

		public long SendFailures;

		public Time LastSendFailureTime = Time.MinValue;

		public long BytesSentThisSecond;

		public long BytesSentLastSecond;

		public long TotalBytesSent;

		public long BytesReceivedThisSecond;

		public long BytesReceivedLastSecond;

		public long UnreliableMessagesReceivedThisSecond;

		public long UnreliableMessagesDroppedThisSecond;

		public float CurrentUnreliableMessageLossRate;

		public long TotalUnreliableMessagesReceived;

		public long TotalUnreliableMessagesDropped;

		public long TotalBytesReceived;

		public readonly Dictionary<Time, TaskCompletionSource<Time?>> AwaitingStandalonePingReturns = new Dictionary<Time, TaskCompletionSource<Time?>>();

		public SessionStreamState GetStreamState(byte streamIndex)
		{
			if (!Streams.TryGetValue(streamIndex, out SessionStreamState sss))
			{
				sss = new SessionStreamState();
				Streams.Add(streamIndex, sss);
			}
			return sss;
		}

		public string GetDebugText(Time time, NetworkMessenger mes)
		{
			StringBuilder sb;
			using (TempStringBuilder.Alloc(out sb))
			{
				StringBuilder stringBuilder;
				StringBuilder.AppendInterpolatedStringHandler handler;
				if (Connection != null)
				{
					stringBuilder = sb;
					StringBuilder stringBuilder2 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(14, 1, stringBuilder);
					handler.AppendLiteral("\t\tConnection: ");
					handler.AppendFormatted(Connection.TargetID);
					stringBuilder2.AppendLine(ref handler);
					stringBuilder = sb;
					StringBuilder stringBuilder3 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(32, 3, stringBuilder);
					handler.AppendLiteral("\t\tLatency: ");
					handler.AppendFormatted(Connection.Latency, "0.000");
					handler.AppendLiteral("(avg)/");
					handler.AppendFormatted(Connection.MinLatency, "0.000");
					handler.AppendLiteral("(min) (Resend=");
					handler.AppendFormatted(mes.GetResendDelay(this), "0.000");
					handler.AppendLiteral(")");
					stringBuilder3.AppendLine(ref handler);
				}
				stringBuilder = sb;
				StringBuilder stringBuilder4 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(22, 1, stringBuilder);
				handler.AppendLiteral("\t\tLast Sent Time: ");
				handler.AppendFormatted(time - LastSentTime, "0.0");
				handler.AppendLiteral(" ago");
				stringBuilder4.AppendLine(ref handler);
				stringBuilder = sb;
				StringBuilder stringBuilder5 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(26, 1, stringBuilder);
				handler.AppendLiteral("\t\tLast Received Time: ");
				handler.AppendFormatted(time - LastReceivedTime, "0.0");
				handler.AppendLiteral(" ago");
				stringBuilder5.AppendLine(ref handler);
				stringBuilder = sb;
				StringBuilder stringBuilder6 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(17, 1, stringBuilder);
				handler.AppendLiteral("\t\tOutgoingQueue: ");
				handler.AppendFormatted(OutgoingQueue.Count);
				stringBuilder6.AppendLine(ref handler);
				QueuedMessage firstOutgoing = OutgoingQueue.First?.Value;
				if (firstOutgoing != null)
				{
					stringBuilder = sb;
					StringBuilder stringBuilder7 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(22, 2, stringBuilder);
					handler.AppendLiteral("\t\tOldest Outgoing: ");
					handler.AppendFormatted(time - firstOutgoing.TimeEnqueued, "0.0");
					handler.AppendLiteral(" (");
					handler.AppendFormatted(firstOutgoing.Type);
					handler.AppendLiteral(")");
					stringBuilder7.AppendLine(ref handler);
				}
				else
				{
					sb.AppendLine("\t\tOldest Outgoing: none");
				}
				using TempList<KeyValuePair<byte, SessionStreamState>> streams = TempList<KeyValuePair<byte, SessionStreamState>>.Alloc();
				streams.AddRange(Streams);
				streams.Sort((KeyValuePair<byte, SessionStreamState> kvp1, KeyValuePair<byte, SessionStreamState> kvp2) => kvp1.Key.CompareTo(kvp2.Key));
				foreach (var (streamIndex, sss) in streams)
				{
					if (sss.IncomingUnprocessedQueue.Count > 0)
					{
						stringBuilder = sb;
						StringBuilder stringBuilder8 = stringBuilder;
						handler = new StringBuilder.AppendInterpolatedStringHandler(39, 5, stringBuilder);
						handler.AppendLiteral("\t\tStream ");
						handler.AppendFormatted(streamIndex);
						handler.AppendLiteral(": (In=");
						handler.AppendFormatted(sss.IncomingUnprocessedQueue.Count);
						handler.AppendLiteral(", Oldest=");
						handler.AppendFormatted(time - sss.IncomingUnprocessedQueue.First().Value.TimeEnqueued, ".0");
						handler.AppendLiteral(", Half=");
						handler.AppendFormatted(sss.IncomingHalfProcessedQueue.Count);
						handler.AppendLiteral(", Acks=");
						handler.AppendFormatted(sss.OutgoingAcks.Count);
						handler.AppendLiteral(")");
						stringBuilder8.AppendLine(ref handler);
					}
					else
					{
						stringBuilder = sb;
						StringBuilder stringBuilder9 = stringBuilder;
						handler = new StringBuilder.AppendInterpolatedStringHandler(43, 4, stringBuilder);
						handler.AppendLiteral("\t\tStream ");
						handler.AppendFormatted(streamIndex);
						handler.AppendLiteral(": (In=");
						handler.AppendFormatted(sss.IncomingUnprocessedQueue.Count);
						handler.AppendLiteral(", Oldest=None, Half=");
						handler.AppendFormatted(sss.IncomingHalfProcessedQueue.Count);
						handler.AppendLiteral(", Acks=");
						handler.AppendFormatted(sss.OutgoingAcks.Count);
						handler.AppendLiteral(")");
						stringBuilder9.AppendLine(ref handler);
					}
				}
				return sb.ToString();
			}
		}
	}

	/// <summary>
	/// Stores the state of a particular session stream index.
	/// </summary>
	private class SessionStreamState
	{
		public MsgID NextOutgoingMessageID = default(MsgID) + 1;

		public MsgID LastSentReliableID;

		public MsgID LastReceivedID;

		public MsgID LastReceivedOrderedID;

		public readonly SortedDictionary<MsgID, QueuedMessage> IncomingUnprocessedQueue = new SortedDictionary<MsgID, QueuedMessage>();

		public readonly SortedDictionary<MsgID, QueuedMessage> IncomingHalfProcessedQueue = new SortedDictionary<MsgID, QueuedMessage>();

		public readonly SortedDictionary<MsgID, Time> OutgoingAcks = new SortedDictionary<MsgID, Time>();

		public Time LastAckReceivedTime = Time.MinValue;
	}

	/// <summary>
	/// Stores data about a message queued to be sent.
	/// </summary>
	private class QueuedMessage : ReferenceCounted
	{
		public MsgID ID { get; private set; }

		public byte StreamIndex { get; private set; }

		public MessageType Type { get; private set; }

		public MessageData? Data { get; private set; }

		public Time TimeEnqueued { get; set; }

		public MsgID PrevReliableID { get; private set; }

		public Time DontSendUntil { get; set; }

		public byte QueuePriority { get; set; }

		/// <summary>
		/// Static constructor.
		/// </summary>
		static QueuedMessage()
		{
			ObjectPool<QueuedMessage>.Allocator = () => new QueuedMessage();
			ObjectPool<QueuedMessage>.NewBatchCount = 32;
		}

		/// <summary>
		/// Private constructor to enforce recycle pattern.
		/// </summary>
		private QueuedMessage()
		{
		}

		/// <summary>
		/// Returns an existing recycled QueuedMessage object, or creates a new one if there are none available.
		/// </summary>
		public static QueuedMessage Alloc(MsgID id, byte streamIndex, MessageType type, MessageData? data, Time timeEnqueued, MsgID prevReliableID, Time dontSendUntil, byte queuePriority)
		{
			QueuedMessage qm = ObjectPool<QueuedMessage>.Alloc();
			qm._refCount = 1;
			qm.ID = id;
			qm.StreamIndex = streamIndex;
			qm.Type = type;
			qm.Data = data;
			qm.Data?.Retain();
			qm.TimeEnqueued = timeEnqueued;
			qm.PrevReliableID = prevReliableID;
			qm.DontSendUntil = dontSendUntil;
			qm.QueuePriority = queuePriority;
			return qm;
		}

		/// <summary>
		/// Will be called when this object's reference count becomes zero.
		/// </summary>
		protected override void Destroy()
		{
			ID = default;
			StreamIndex = 0;
			Type = MessageType.ConnectionRequest;
			if (Data != null)
			{
				Data.Release();
				Data = null;
			}
			TimeEnqueued = Time.Zero;
			PrevReliableID = default;
			DontSendUntil = Time.Zero;
			QueuePriority = 0;
		}
	}

	/// <summary>
	/// Wraps the IP endpoint of a pending connection with its TaskCompletionSource.
	/// </summary>
	private class PendingConnection(EndPoint endPoint, SessionID sessionID)
	{
		public readonly EndPoint EndPoint = endPoint;

		public readonly SessionID SessionID = sessionID;

		public readonly TaskCompletionSource<ConnectionResult> CompletionSource = new TaskCompletionSource<ConnectionResult>();
	}

	/// <summary>
	/// Identifies a message using a 4-byte integer that is allowed to "wrap".
	/// </summary>
	private readonly struct MsgID : IEquatable<MsgID>, IComparable<MsgID>
	{
		private readonly uint _id;

		private const uint HALF = 2147483648u;

		public const int WRAP_PREVENTION_DELTA = 1073741824;

		/// <summary>
		/// Initializes a new MsgID.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private MsgID(uint id)
		{
			_id = id;
		}

		/// <summary>
		/// Returns whether this MsgID is equal to the specified other MsgID.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public bool Equals(MsgID other)
		{
			return _id == other._id;
		}

		/// <summary>
		/// Returns whether this MsgID is equal to the specified other object.
		/// </summary>
		public override bool Equals(object? obj)
		{
			if (obj == null)
			{
				return false;
			}
			if (obj is MsgID id)
			{
				return Equals(id);
			}
			return false;
		}

		/// <summary>
		/// Returns the hash code for this MsgID.
		/// </summary>
		public override int GetHashCode()
		{
			return _id.GetHashCode();
		}

		/// <summary>
		/// Compares this MsgID to the specified other MsgID.
		/// </summary>
		public int CompareTo(MsgID other)
		{
			return Mathx.Sign(this - other);
		}

		/// <summary>
		/// Returns the string representation of this MsgID.
		/// </summary>
		public override string ToString()
		{
			return _id.ToString();
		}

		/// <summary>
		/// Writes this MsgID to the specified BinaryWriter.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public void WriteTo(BinaryWriter writer)
		{
			writer.Write(_id);
		}

		/// <summary>
		/// Reads a MsgID value from the specified BinaryReader.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static MsgID ReadFrom(BinaryReader reader)
		{
			return new MsgID(reader.ReadUInt32());
		}

		/// <summary>
		/// Returns whether the specified MsgID values are equal.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator ==(MsgID left, MsgID right)
		{
			return left._id == right._id;
		}

		/// <summary>
		/// Returns whether the specified MsgID values are not equal.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator !=(MsgID left, MsgID right)
		{
			return left._id != right._id;
		}

		/// <summary>
		/// Returns whether the left-hand MsgID is "greater than" the right-hand MsgID, taking into account possible wrapping.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator >(MsgID left, MsgID right)
		{
			if (left._id <= right._id || left._id - right._id > 2147483648u)
			{
				if (left._id < right._id)
				{
					return right._id - left._id > 2147483648u;
				}
				return false;
			}
			return true;
		}

		/// <summary>
		/// Returns whether the left-hand MsgID is "less than" the right-hand MsgID, taking into account possible wrapping.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator <(MsgID left, MsgID right)
		{
			if (left._id >= right._id || right._id - left._id > 2147483648u)
			{
				if (left._id > right._id)
				{
					return left._id - right._id > 2147483648u;
				}
				return false;
			}
			return true;
		}

		/// <summary>
		/// Returns whether the left-hand MsgID is "greater than or equal to" the right-hand MsgID, taking into account possible wrapping.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator >=(MsgID left, MsgID right)
		{
			if (left._id < right._id || left._id - right._id > 2147483648u)
			{
				if (left._id <= right._id)
				{
					return right._id - left._id > 2147483648u;
				}
				return false;
			}
			return true;
		}

		/// <summary>
		/// Returns whether the left-hand MsgID is "less than or equal to" the right-hand MsgID, taking into account possible wrapping.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator <=(MsgID left, MsgID right)
		{
			if (left._id > right._id || right._id - left._id > 2147483648u)
			{
				if (left._id >= right._id)
				{
					return left._id - right._id > 2147483648u;
				}
				return false;
			}
			return true;
		}

		/// <summary>
		/// Adds the specified number to a MsgID value.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static MsgID operator +(MsgID left, int right)
		{
			return new MsgID((uint)(left._id + right));
		}

		/// <summary>
		/// Subtracts the specified number from a MsgID value.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static MsgID operator -(MsgID left, int right)
		{
			return new MsgID((uint)(left._id - right));
		}

		/// <summary>
		/// Adds one to the specified MsgID value.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static MsgID operator ++(MsgID msgID)
		{
			return new MsgID(msgID._id + 1);
		}

		/// <summary>
		/// Subtracts one from the specified MsgID value.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static MsgID operator --(MsgID msgID)
		{
			return new MsgID(msgID._id - 1);
		}

		/// <summary>
		/// Returns the smallest difference between the specified message IDs.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static long operator -(MsgID left, MsgID right)
		{
			long delta = (long)left._id - (long)right._id;
			if (Mathx.Abs(delta) <= 2147483648u)
			{
				return delta;
			}
			return (int)left._id + int.MinValue - ((int)right._id + int.MinValue);
		}
	}

	/// <summary>
	/// Implements the RemoteConnection base class to be the local interface to a remote NetworkMessenger on the network.
	/// </summary>
	private class InternalRemoteConnection : RemoteConnection
	{
		private readonly Queue<Message> _receivedMessages = new Queue<Message>();

		private readonly Queue<Time> _returnedPings = new Queue<Time>();

		private readonly Time _timeOpened;

		private Time _latency = Time.NaN;

		private Time _minLatency = Time.NaN;

		/// <summary>
		/// Gets the SessionState backing this connection.
		/// </summary>
		public SessionState SessionState { get; }

		/// <summary>
		/// Returns the target IP end point of this Connection.
		/// </summary>
		public override EndPoint TargetEndPoint => SessionState.EndPoint;

		/// <summary>
		/// Gets the number of received messages in the message queue.
		/// </summary>
		public override int QueuedMessageCount => _receivedMessages.Count;

		/// <summary>
		/// Gets or sets the last time at which a ping message was sent.
		/// </summary>
		public Time LastPingSentTime { get; set; }

		/// <summary>
		/// Gets or sets whether a ping return has been received for the most recent ping.
		/// </summary>
		public bool HasReceivedPingReturn { get; set; } = true;

		/// <summary>
		/// Gets the current rolling-average round-trip time it takes for a message to be sent to and then back from the connected NetworkMessenger.
		/// </summary>
		public override Time Latency => _latency;

		/// <summary>
		/// Gets the round-trip latency as a minimum of the current rolling-average window.
		/// </summary>
		public Time MinLatency => _minLatency;

		/// <summary>
		/// Gets the current rolling-average number of bytes sent per second through this RemoteConnection.
		/// </summary>
		public override long CurrentBytesSentPerSecond => SessionState.BytesSentLastSecond;

		/// <summary>
		/// Gets the current rolling-average number of bytes received per second through this RemoteConnection.
		/// </summary>
		public override long CurrentBytesReceivedPerSecond => SessionState.BytesReceivedLastSecond;

		/// <summary>
		/// Gets the average number of bytes sent per second over the lifetime of this NetworkMessenger.
		/// </summary>
		public override long AverageBytesSentPerSecond => (long)(TotalBytesSent / (LocalMessenger.ClockTime - _timeOpened));

		/// <summary>
		/// Gets the average number of bytes received per second over the lifetime of this NetworkMessenger.
		/// </summary>
		public override long AverageBytesReceivedPerSecond => (long)(TotalBytesReceived / (LocalMessenger.ClockTime - _timeOpened));

		/// <summary>
		/// Gets the total number of bytes sent through this RemoteConnection.
		/// </summary>
		public override long TotalBytesSent => SessionState.TotalBytesSent;

		/// <summary>
		/// Gets the total number of bytes received through this RemoteConnection.
		/// </summary>
		public override long TotalBytesReceived => SessionState.TotalBytesReceived;

		/// <summary>
		/// Gets the current fraction of unreliable messages sent through this RemoteConnection that have been lost.
		/// </summary>
		public override float CurrentUnreliableMessageLossRate => SessionState.CurrentUnreliableMessageLossRate;

		/// <summary>
		/// Gets the average fraction of unreliable messages sent through this RemoteConnection that have been lost over its lifetime.
		/// </summary>
		public override float AverageUnreliableMessageLossRate
		{
			get
			{
				float val = (float)SessionState.TotalUnreliableMessagesDropped / (float)(SessionState.TotalUnreliableMessagesReceived + SessionState.TotalUnreliableMessagesDropped);
				if (!float.IsNaN(val))
				{
					return val;
				}
				return 0f;
			}
		}

		/// <summary>
		/// Creates a new InternalRemoteConnection.
		/// </summary>
		public InternalRemoteConnection(SessionState ss, MessengerID id, NetworkMessenger localMessenger)
			: base(id, localMessenger)
		{
			SessionState = ss;
			_timeOpened = localMessenger.ClockTime;
			LastPingSentTime = Time.MinValue;
		}

		/// <summary>
		/// Closes this Connection such that no more messages can be sent or received.
		/// </summary>
		public override void Close(MessageData? message = null)
		{
			if (IsOpen)
			{
				LocalMessenger.EnqueueMessage(MessageType.ConnectionClose, message, SessionState, 0, 0);
				OnClosed(null, DisconnectionCause.DeliberateLocal, NotRespondingCause.None, SessionState);
			}
		}

		/// <summary>
		/// Should be called after this connection has been closed, either because it was closed remotely or it timed out.
		/// </summary>
		public void OnClosed(Message? message, DisconnectionCause cause, NotRespondingCause notRespondingCause, SessionState ss)
		{
			if (IsOpen)
			{
				LocalMessenger._connections.Remove(TargetID);
				ss.Connection = null;
				LocalMessenger.RemoteConnectionClosed?.Invoke(LocalMessenger, new ConnectionClosedEventArgs<RemoteConnection>(this, cause, notRespondingCause, message));
				LocalMessenger.InvokeConnectionClosed(this, cause, notRespondingCause, message);
				LocalMessenger.RemoteConnections.InvokeConnectionClosed(this, cause, notRespondingCause, message);
				InvokeClosed(cause, notRespondingCause, message);
			}
		}

		/// <summary>
		/// Sends the specified message through this Connection.
		/// </summary>
		/// <param name="mode">What guarantees of reliability are required for the message.</param>
		/// <param name="streamIndex">The index of the stream in which the message will be ordered.</param>
		public override void SendMessage(MessageData data, TransmitMode mode = TransmitMode.Reliable, byte streamIndex = 0)
		{
			if (!IsOpen)
			{
				throw new InvalidOperationException("Cannot send messages through an unopened connection.");
			}
			if (streamIndex > 253)
			{
				throw new ArgumentException($"The stream index must be between 0 and {253}.");
			}
			MessageType type = mode switch
			{
				TransmitMode.Reliable => MessageType.ReliableUserMessage, 
				TransmitMode.Unreliable => MessageType.UnreliableUserMessage, 
				TransmitMode.UnreliableUnordered => MessageType.UnreliableUnorderedUserMessage, 
				_ => throw new NotSupportedException($"TransmitMode '{mode}' is not supported."), 
			};
			using (LocalMessenger._lockObj.EnterScope())
			{
				LocalMessenger.EnqueueMessage(type, data, SessionState, streamIndex, 0);
			}
		}

		/// <summary>
		/// Dequeues and returns a received message.
		/// The caller will own a reference to the returned Message object and is responsible for calling its Release() method when it is no longer in use.
		/// </summary>
		public override Message DequeueMessage()
		{
			if (!IsOpen)
			{
				throw new InvalidOperationException("Cannot receive messages through an unopened connection.");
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
		/// Receives the specified message, calling events and possibly inserting it into the received queue.
		/// </summary>
		public void ReceiveMessage(MessageData? data, TransmitMode mode, byte streamIndex)
		{
			Message message = Message.Alloc(data, TargetID, TargetEndPoint, null, mode, streamIndex);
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

		/// <summary>
		/// Receives a returned ping with the specified elapsed time.
		/// </summary>
		public void ReceivePingReturn(Time elapsed)
		{
			if (_returnedPings.Count >= 20)
			{
				_returnedPings.Dequeue();
			}
			_returnedPings.Enqueue(elapsed);
			Time totalLatency = Time.Zero;
			_minLatency = Time.PositiveInfinity;
			foreach (Time t in _returnedPings)
			{
				totalLatency += t;
				_minLatency = Mathx.Min(_minLatency, t);
			}
			_latency = totalLatency / _returnedPings.Count;
			HasReceivedPingReturn = true;
		}

		/// <summary>
		/// Returns the best-performing length of a message sent through this channel using the specified transmit mode.
		/// </summary>
		public override int GetIdealMessageLength(TransmitMode mode)
		{
			return LocalMessenger.GetMaxMessageLength(isBroadcast: false);
		}
	}

	/// <summary>
	/// Implements the Broadcaster base class.
	/// </summary>
	private class InternalBroadcaster : Broadcaster
	{
		private readonly Queue<Message> _receivedMessages = new Queue<Message>();

		/// <summary>
		/// Gets the number of received messages in the message queue.
		/// </summary>
		public override int QueuedMessageCount => _receivedMessages.Count;

		/// <summary>
		/// Gets or sets whether broadcast messages can be received.
		/// The default is false, to prevent unintended queueing of received broadcast messages.
		/// </summary>
		public override bool EnableReceiving
		{
			get;
			set
			{
				if (value != field)
				{
					field = value;
					if (field)
					{
						InvokeReceivingEnabled();
					}
					else
					{
						InvokeReceivingDisabled();
					}
				}
			}
		}

		/// <summary>
		/// Gets the EndPoint to and from which broadcast messages are sent and received.
		/// </summary>
		public override EndPoint BroadcastEndPoint { get; }

		/// <summary>
		/// Creates a new InternalRemoteConnection.
		/// </summary>
		public InternalBroadcaster(NetworkMessenger localMessenger, EndPoint broadcastEndPoint)
			: base(localMessenger)
		{
			BroadcastEndPoint = broadcastEndPoint;
		}

		/// <summary>
		/// Broadcasts the specified message.
		/// </summary>
		public override void BroadcastMessage(MessageData data)
		{
			SendDirectMessage(BroadcastEndPoint, data);
		}

		/// <summary>
		/// Sends a message directly to the specified target.
		/// The message will be received by its Broadcaster.
		/// </summary>
		public override void SendDirectMessage(EndPoint target, MessageData data)
		{
			if (target == null)
			{
				throw new ArgumentNullException("target");
			}
			if (data == null)
			{
				throw new ArgumentNullException("data");
			}
			if (!GetIsOpen())
			{
				throw new InvalidOperationException("Cannot broadcast messages after the NetworkMessenger is shut down.");
			}
			using (LocalMessenger._lockObj.EnterScope())
			{
				SessionID sid = new SessionID(target);
				SessionState ss = LocalMessenger.GetAndUpdateSessionState(sid, target);
				LocalMessenger.EnqueueMessage(MessageType.UnreliableUnorderedUserMessage, data, ss, 0, 0, isBroadcast: true);
			}
		}

		/// <summary>
		/// Dequeues and returns a received message.
		/// The caller will own a reference to the returned Message object and is responsible for calling its Release() method when it is no longer in use.
		/// </summary>
		public override Message DequeueMessage()
		{
			if (!GetIsOpen())
			{
				throw new InvalidOperationException("Cannot receive messages through an unopened connection.");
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
		/// Receives the specified message, calling events and possibly inserting it into the received queue.
		/// </summary>
		public void ReceiveMessage(MessageData? data, EndPoint sender)
		{
			if (EnableReceiving)
			{
				Message message = Message.Alloc(data, null, sender, null, TransmitMode.UnreliableUnordered, 0);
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
		/// Returns the best-performing length of a message sent through this channel.
		/// </summary>
		public override int GetIdealMessageLength()
		{
			return LocalMessenger.GetMaxMessageLength(isBroadcast: true);
		}

		/// <summary>
		/// Gets whether this Broadcaster is currently open.
		/// </summary>
		protected override bool GetIsOpen()
		{
			return LocalMessenger.State == NetworkMessengerState.Initialized;
		}

		/// <summary>
		/// Invokes the Closed event.
		/// </summary>
		public new void InvokeClosed()
		{
			base.InvokeClosed();
		}
	}

	/// <summary>
	/// A collection that contains only the RemoteConnections active in the NetworkMessenger.
	/// </summary>
	public sealed class RemoteConnectionManager : IConnectionManager<RemoteConnection>, IEnumerable<RemoteConnection>, IEnumerable
	{
		private readonly NetworkMessenger _mes;

		/// <summary>
		/// Gets the number of other Messengers currently connected.
		/// </summary>
		public int ConnectionCount => _mes._connections.Count;

		/// <summary>
		/// Gets the Connection object that represents the connection to the specified NetworkMessenger.
		/// </summary>
		public RemoteConnection this[MessengerID messengerID] => _mes._connections[messengerID];

		/// <summary>
		/// Gets the Connection object that represents the connection to the specified NetworkMessenger.
		/// </summary>
		public RemoteConnection this[EndPoint endPoint] => _mes[endPoint];

		/// <summary>
		/// Invoked when a RemoteConnection has been opened with the NetworkMessenger.
		/// </summary>
		public event EventHandler<ConnectionEventArgs<RemoteConnection>>? ConnectionOpened;

		/// <summary>
		/// Invoked when a RemoteConnection with the NetworkMessenger has been closed.
		/// </summary>
		public event EventHandler<ConnectionClosedEventArgs<RemoteConnection>>? ConnectionClosed;

		/// <summary>
		/// Creates a new RemoteNetworkMessenger.
		/// </summary>
		internal RemoteConnectionManager(NetworkMessenger mes)
		{
			_mes = mes;
		}

		/// <summary>
		/// Closes the specified RemoteConnection.
		/// </summary>
		public void CloseConnection(MessengerID messengerID, MessageData? message = null)
		{
			if (!IsConnectedTo(messengerID))
			{
				throw new InvalidOperationException("The specified RemoteConnection is not connected to the NetworkMessenger.");
			}
			_mes.CloseConnection(messengerID, message);
		}

		/// <summary>
		/// Closes the specified RemoteConnection.
		/// </summary>
		public void CloseConnection(EndPoint endPoint, MessageData? message = null)
		{
			if (!IsConnectedTo(endPoint))
			{
				throw new InvalidOperationException("The specified RemoteConnection is not connected to the NetworkMessenger.");
			}
			_mes.CloseConnection(endPoint, message);
		}

		/// <summary>
		/// Closes all RemoteConnections currently active with the NetworkMessenger.
		/// </summary>
		public void CloseAllConnections(MessageData? message = null)
		{
			foreach (RemoteConnection rc in new List<RemoteConnection>(this))
			{
				rc.Close(message);
			}
		}

		/// <summary>
		/// Returns whether there is currently a connection open to the specified NetworkMessenger.
		/// </summary>
		public bool IsConnectedTo(MessengerID messengerID)
		{
			return _mes._connections.ContainsKey(messengerID);
		}

		/// <summary>
		/// Returns whether there is currently a connection open to the specified NetworkMessenger.
		/// </summary>
		public bool IsConnectedTo(EndPoint endPoint)
		{
			return _mes.IsConnectedTo(endPoint);
		}

		/// <summary>
		/// Returns an enumerator that iterates through the RemoteConnections active for the NetworkMessenger.
		/// </summary>
		public IEnumerator<RemoteConnection> GetEnumerator()
		{
			return _mes._connections.Values.GetEnumerator();
		}

		/// <summary>
		/// Returns an enumerator that iterates through the RemoteConnections active for the NetworkMessenger.
		/// </summary>
		IEnumerator IEnumerable.GetEnumerator()
		{
			return GetEnumerator();
		}

		/// <summary>
		/// Invokes the ConnectionOpened event.
		/// </summary>
		internal void InvokeConnectionOpened(RemoteConnection connection)
		{
			ConnectionOpened?.Invoke(this, new ConnectionEventArgs<RemoteConnection>(connection));
		}

		/// <summary>
		/// Invokes the ConnectionClosed event.
		/// </summary>
		internal void InvokeConnectionClosed(RemoteConnection connection, DisconnectionCause cause, NotRespondingCause notRespondingCause, Message? message)
		{
			ConnectionClosed?.Invoke(this, new ConnectionClosedEventArgs<RemoteConnection>(connection, cause, notRespondingCause, message));
		}
	}

	/// <summary>
	/// Identifies a session using an EndPoint and/or an ID number.
	/// Only broadcast sessions should use the endpoint, and those session should have a SessionID of 0.
	/// </summary>
	private readonly struct SessionID : IEquatable<SessionID>
	{
		/// <summary>
		/// The EndPoint unique to the Messenger to which the session is opened.
		/// </summary>
		public readonly EndPoint? BroadcastEndPoint;

		/// <summary>
		/// The identifier unique to the particular connection session.
		/// </summary>
		public readonly ulong ID;

		/// <summary>
		/// Creates a new SessionID for the specified broadcast endpoint.
		/// </summary>
		public SessionID(EndPoint broadcastEndPoint)
		{
			BroadcastEndPoint = broadcastEndPoint;
			ID = 0uL;
		}

		/// <summary>
		/// Creates a new SessionID with the specified ID number.
		/// </summary>
		public SessionID(ulong id)
		{
			BroadcastEndPoint = null;
			ID = id;
		}

		/// <summary>
		/// Returns a new randomly-generated non-broadcast SessionID.
		/// </summary>
		public static SessionID NewRandom()
		{
			ulong id;
			do
			{
				id = CryptoRand.Instance.UInt64();
			}
			while (id == 0L);
			return new SessionID(id);
		}

		/// <summary>
		/// Returns whether this SessionID is equal to the specified object.
		/// </summary>
		public override bool Equals(object? obj)
		{
			if (obj is SessionID sid)
			{
				return Equals(sid);
			}
			return false;
		}

		/// <summary>
		/// Returns whether this SessionID is equal to the specified SessionID.
		/// </summary>
		public bool Equals(SessionID sid)
		{
			if (object.Equals(BroadcastEndPoint, sid.BroadcastEndPoint))
			{
				return ID == sid.ID;
			}
			return false;
		}

		/// <summary>
		/// Returns the hash code for this SessionID.
		/// </summary>
		public override int GetHashCode()
		{
			int hash = 17;
			hash = hash * 23 + (BroadcastEndPoint?.GetHashCode() ?? 0);
			return hash * 23 + ID.GetHashCode();
		}

		/// <summary>
		/// Returns the string representation of this SessionID.
		/// </summary>
		public override string? ToString()
		{
			if (BroadcastEndPoint != null)
			{
				return BroadcastEndPoint.ToString();
			}
			return ID.ToString("X16");
		}

		public static bool operator ==(SessionID left, SessionID right)
		{
			return left.Equals(right);
		}

		public static bool operator !=(SessionID left, SessionID right)
		{
			return !left.Equals(right);
		}
	}

	private const int PROTOCOL_ID = 20240328;

	private const int IP_UDP_HEADER_LENGTH = 28;

	private const int OVERHEAD_PER_PACKET = 14;

	private const int MAX_OVERHEAD_PER_MESSAGE = 12;

	private const int SPLIT_MESSAGE_HEADER_OVERHEAD = 5;

	private static readonly Regex IPV6_WITH_PORT_RE = new Regex("^(\\[.+\\]):([^:]+)$", RegexOptions.Compiled);

	private static readonly Regex HOST_WITH_PORT_RE = new Regex("^([^:]+):([^:]+)$", RegexOptions.Compiled);

	private static readonly Time SESSION_TIMEOUT = 10f;

	private static readonly Time DEAD_SESSION_TIMEOUT = 60f;

	private static readonly Time PING_INTERVAL = 0.25f;

	private const int MAX_PING_MEMORY = 20;

	private const byte CONNECTION_STREAM_INDEX = 0;

	private const byte ACK_STREAM_INDEX = byte.MaxValue;

	private const byte PING_STREAM_INDEX = 254;

	private const byte MAX_USER_STREAM_INDEX = 253;

	private const byte QUEUE_PRIORITY_NORMAL = 0;

	private const byte QUEUE_PRIORITY_CONNECTION = 0;

	private const byte QUEUE_PRIORITY_PING = 1;

	private const byte QUEUE_PRIORITY_ACK = 2;

	private readonly Lock _lockObj = new Lock();

	private readonly Crc32 _crc = new Crc32();

	private IVirtualSocket? _socket;

	private IVirtualSocket? _broadcastReceiveSocket;

	private bool _ownsSockets;

	private InternalBroadcaster? _broadcaster;

	private readonly Dictionary<SessionID, SessionState> _sessions = new Dictionary<SessionID, SessionState>();

	private readonly Dictionary<SessionID, Time> _deadSessions = new Dictionary<SessionID, Time>();

	private readonly Dictionary<MessengerID, InternalRemoteConnection> _connections = new Dictionary<MessengerID, InternalRemoteConnection>();

	private readonly List<PendingConnection> _pendingConnections = new List<PendingConnection>();

	private long _bytesSentThisSecond;

	private Time _lastSendTime;

	private Time _lastSentResetTime = Time.MinValue;

	private long _bytesReceivedThisSecond;

	private long _sendBytesRemaining;

	private long _unreliableMessagesReceivedThisSecond;

	private long _unreliableMessagesDroppedThisSecond;

	private long _totalUnreliableMessagesReceived;

	private long _totalUnreliableMessagesDropped;

	private Time _lastReceivedResetTime = Time.MinValue;

	private TaskCompletionSource? _shutdownCompletionSource;

	private readonly ConcurrentQueue<(MessageData Data, EndPoint Sender)> _receivedPackets = new ConcurrentQueue<(MessageData, EndPoint)>();

	private readonly FastRand _rand = new FastRand();

	/// <summary>
	/// Gets the current networking state of this NetworkMessenger.
	/// </summary>
	public NetworkMessengerState State { get; private set; }

	/// <summary>
	/// Gets whether networking is currently initialized.
	/// </summary>
	[MemberNotNullWhen(true, "_socket")]
	public bool IsNetworkingInitialized
	{
		[MemberNotNullWhen(true, "_socket")]
		get
		{
			return State == NetworkMessengerState.Initialized;
		}
	}

	/// <summary>
	/// Gets the number of other Messengers currently connected to this NetworkMessenger.
	/// </summary>
	public override int ConnectionCount => base.ConnectionCount + _connections.Count;

	/// <summary>
	/// Gets the Connection object that represents the connection to the specified Messenger.
	/// </summary>
	public override Connection this[MessengerID messengerID]
	{
		get
		{
			if (base.IsConnectedTo(messengerID))
			{
				return base[messengerID];
			}
			return _connections[messengerID];
		}
	}

	/// <summary>
	/// Gets the Connection object that represents the connection to the specified NetworkMessenger.
	/// </summary>
	public RemoteConnection this[EndPoint endPoint]
	{
		get
		{
			RemoteConnection rc = _connections.Values.FirstOrDefault((InternalRemoteConnection c) => object.Equals(c.TargetEndPoint, endPoint));
			if (rc == null)
			{
				throw new KeyNotFoundException($"Connection {endPoint} is not open.");
			}
			return rc;
		}
	}

	/// <summary>
	/// Gets the IP end points of all pending connection requests.
	/// </summary>
	public IEnumerable<EndPoint> PendingConnections => _pendingConnections.Select((PendingConnection pc) => pc.EndPoint);

	/// <summary>
	/// Gets a collection of only the RemoteConnections active for this NetworkMessenger.
	/// </summary>
	public RemoteConnectionManager RemoteConnections { get; }

	/// <summary>
	/// Gets the Broadcaster channel used to send and receive broadcast messages across a local area network.
	/// This will be null if networking is not initialized or broadcasting isn't supported.
	/// </summary>
	public Broadcaster? Broadcaster => _broadcaster;

	/// <summary>
	/// Gets the port that this NetworkMessenger is currently using to communicate with remote NetworkMessengers when using IPV4.
	/// This will be 0 if networking is not initialized.
	/// </summary>
	public int IPV4Port { get; private set; }

	/// <summary>
	/// Gets the port that this NetworkMessenger is currently using to communicate with remote NetworkMessengers when using IPV6.
	/// This will be 0 if networking is not initialized.
	/// </summary>
	public int IPV6Port { get; private set; }

	/// <summary>
	/// Gets the identifier used to prevent the current application from inadvertently connecting with different applications.
	/// This will be 0 if networking is not initialized.
	/// </summary>
	public int ApplicationID { get; private set; }

	/// <summary>
	/// Gets the current rolling-average number of bytes sent per second.
	/// </summary>
	public long CurrentBytesSentPerSecond { get; private set; }

	/// <summary>
	/// Gets the current rolling-average number of bytes received per second.
	/// </summary>
	public long CurrentBytesReceivedPerSecond { get; private set; }

	/// <summary>
	/// Gets the average number of bytes sent per second over the lifetime of this NetworkMessenger.
	/// </summary>
	public long AverageBytesSentPerSecond => (long)(TotalBytesSent / ClockTime);

	/// <summary>
	/// Gets the average number of bytes received per second over the lifetime of this NetworkMessenger.
	/// </summary>
	public long AverageBytesReceivedPerSecond => (long)(TotalBytesReceived / ClockTime);

	/// <summary>
	/// Gets the total number of bytes sent.
	/// </summary>
	public long TotalBytesSent { get; private set; }

	/// <summary>
	/// Gets the total number of bytes received.
	/// </summary>
	public long TotalBytesReceived { get; private set; }

	/// <summary>
	/// Gets the current fraction of unreliable messages sent to this NetworkMessenger that have been lost.
	/// </summary>
	public float CurrentUnreliableMessageLossRate { get; private set; }

	/// <summary>
	/// Gets the average fraction of unreliable messages sent to this NetworkMessenger that have been lost over its lifetime.
	/// </summary>
	public float AverageUnreliableMessageLossRate
	{
		get
		{
			float val = (float)_totalUnreliableMessagesDropped / (float)(_totalUnreliableMessagesReceived + _totalUnreliableMessagesDropped);
			if (!float.IsNaN(val))
			{
				return val;
			}
			return 0f;
		}
	}

	/// <summary>
	/// Gets or sets the amount of time to wait before resending a potentially-lost message as a fraction of the estimated round-trip latency.
	/// The computed delay will then be clamped between ResendDelayMin and ResendDelayMax.
	/// Setting this value lower will increase bandwidth usage but decrease latency when packets are being dropped.
	/// </summary>
	public Time ResendDelayLatencyFraction { get; set; } = 0.5f;

	/// <summary>
	/// Gets or sets the minimum amount of time to wait before resending a potentially-lost message.
	/// Setting this value lower will increase bandwidth usage but decrease latency when packets are being dropped.
	/// </summary>
	public Time ResendDelayMin { get; set; } = 0.01f;

	/// <summary>
	/// Gets or sets the maximum amount of time to wait before resending a potentially-lost message.
	/// Setting this value lower will increase bandwidth usage but decrease latency when packets are being dropped.
	/// </summary>
	public Time ResendDelayMax { get; set; } = 0.1f;

	/// <summary>
	/// Gets or sets the maximum rate as which messages can be sent, in bytes per second.
	/// </summary>
	public long MaxSendRate { get; set; } = long.MaxValue;

	/// <summary>
	/// Invoked when the networking is about to be initialized.
	/// </summary>
	public event EventHandler<EventArgs>? NetworkingInitializing;

	/// <summary>
	/// Invoked when the networking has been initialized.
	/// </summary>
	public event EventHandler<EventArgs>? NetworkingInitialized;

	/// <summary>
	/// Invoked when the networking is about to be shut down.
	/// </summary>
	public event EventHandler<EventArgs>? NetworkingShuttingDown;

	/// <summary>
	/// Invoked when the networking has been shut down.
	/// </summary>
	public event EventHandler<EventArgs>? NetworkingShutDown;

	/// <summary>
	/// Invoked when a request to connect to a remote NetworkMessenger has timed out.
	/// </summary>
	public event EventHandler<EndPointEventArgs>? ConnectionRequestTimedOut;

	/// <summary>
	/// Invoked when a request to connect to a remote NetworkMessenger has been accepted by that NetworkMessenger.
	/// </summary>
	public event EventHandler<ConnectionAcceptedEventArgs>? ConnectionAccepted;

	/// <summary>
	/// Invoked when a request to connect to a remote NetworkMessenger has been denied by that NetworkMessenger.
	/// </summary>
	public event EventHandler<ConnectionDeniedEventArgs>? ConnectionDenied;

	/// <summary>
	/// Invoked when a request from a remote NetworkMessenger to connect with this NetworkMessenger has been received.
	/// </summary>
	public event EventHandler<ConnectionRequestedEventArgs>? ConnectionRequested;

	/// <summary>
	/// Invoked when a connection with a remote NetworkMessenger has been closed.
	/// </summary>
	public event EventHandler<ConnectionClosedEventArgs<RemoteConnection>>? RemoteConnectionClosed;

	/// <summary>
	/// Creates a new NetworkMessenger. Networking must be initialized by calling InitializeNetworking().
	/// </summary>
	public NetworkMessenger()
	{
		RemoteConnections = new RemoteConnectionManager(this);
	}

	/// <summary>
	/// Creates a new NetworkMessenger using the specified port for both IPV4 and IPV6.
	/// </summary>
	/// <param name="appID">The identifier used to prevent the current application from inadvertently connecting with different applications.</param>
	/// <param name="port">The local UDP port to use for networking. Specify 0 to use any available port.</param>
	/// <param name="broadcastPort">The local UDP port to use for broadcasting. Specify 0 to use the same port as non-broadcast.</param>
	/// <param name="wrapSocket">If not null, will be called to wrap the internally-created virtual sockets.</param>
	/// <param name="wrapReceiveBroadcastSocket">If not null, will be called to wrap the internally-created virtual broadcast receiving socket, if any.</param>
	/// <param name="throwOnBindError">If true, then any error binding the network sockets will be propagated to the caller as an exception.</param>
	public NetworkMessenger(int appID, int port = 0, int broadcastPort = 0, Func<IVirtualSocket, IVirtualSocket>? wrapSocket = null, Func<IVirtualSocket, IVirtualSocket>? wrapReceiveBroadcastSocket = null, bool throwOnBindError = true)
		: this()
	{
		InitializeNetworking(appID, port, broadcastPort, wrapSocket, wrapReceiveBroadcastSocket, throwOnBindError);
	}

	/// <summary>
	/// Creates a new NetworkMessenger using the specified virtual sockets.
	/// </summary>
	/// <param name="appID">The identifier used to prevent the current application from inadvertently connecting with different applications.</param>
	/// <param name="socket">The virtual socket to use for non-broadcast messages.</param>
	/// <param name="ownsSockets">If true, calling ShutdownNetworking() will close the passed virtual sockets.</param>
	public NetworkMessenger(int appID, IVirtualSocket socket, bool ownsSockets = true)
		: this()
	{
		InitializeNetworking(appID, socket, ownsSockets);
	}

	/// <summary>
	/// Initializes networking, opening UDP sockets using the specified local UDP port.
	/// </summary>
	/// <param name="appID">The identifier used to prevent the current application from inadvertently connecting with different applications.</param>
	/// <param name="port">The local UDP port to use for networking. Specify 0 to use any available port.</param>
	/// <param name="broadcastPort">The local UDP port to use for broadcasting. Specify 0 to use the same port as non-broadcast.</param>
	/// <param name="wrapSocket">If not null, will be called to wrap the internally-created virtual socket.</param>
	/// <param name="wrapReceiveBroadcastSocket">If not null, will be called to wrap the internally-created virtual broadcast receiving socket, if any.</param>
	/// <param name="throwOnBindError">If true, then any error binding the network sockets will be propagated to the caller as an exception.</param>
	public void InitializeNetworking(int appID, int port = 0, int broadcastPort = 0, Func<IVirtualSocket, IVirtualSocket>? wrapSocket = null, Func<IVirtualSocket, IVirtualSocket>? wrapReceiveBroadcastSocket = null, bool throwOnBindError = true)
	{
		if (State != NetworkMessengerState.NotInitialized)
		{
			throw new InvalidOperationException("Networking is already initialized.");
		}
		State = NetworkMessengerState.Initializing;
		UdpClient? udpV4 = null;
		UdpClient? udpV6 = null;
		UdpClient? udpBroadcast = null;
		try
		{
			NetworkingInitializing?.Invoke(this, EventArgs.Empty);
			ApplicationID = appID;
			udpV4 = _CreateUdpClient(AddressFamily.InterNetwork);
			IPV4Port = (udpV4?.Client.LocalEndPoint as IPEndPoint)?.Port ?? 0;
			udpV6 = _CreateUdpClient(AddressFamily.InterNetworkV6);
			IPV6Port = (udpV6?.Client.LocalEndPoint as IPEndPoint)?.Port ?? 0;
			if (broadcastPort == 0)
			{
				broadcastPort = IPV4Port;
			}
			// The primary IPv4 socket already receives broadcast traffic addressed to its port.
			if (broadcastPort != 0 && broadcastPort != IPV4Port)
			{
				udpBroadcast = new UdpClient(AddressFamily.InterNetwork);
				udpBroadcast.ExclusiveAddressUse = false;
				udpBroadcast.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, optionValue: true);
				udpBroadcast.Client.Bind(new IPEndPoint(IPAddress.Any, broadcastPort));
			}

			_socket = new NonVirtualSocket(udpV4, udpV6, ownsSockets: true);
			if (wrapSocket != null)
			{
				_socket = wrapSocket(_socket) ?? throw new InvalidOperationException("The socket wrapper returned null.");
			}
			_broadcaster = new InternalBroadcaster(this, new IPEndPoint(IPAddress.Broadcast, broadcastPort));
			if (udpBroadcast != null)
			{
				_broadcastReceiveSocket = new NonVirtualSocket(udpBroadcast, null, ownsSockets: true);
				if (wrapReceiveBroadcastSocket != null)
				{
					_broadcastReceiveSocket = wrapReceiveBroadcastSocket(_broadcastReceiveSocket)
						?? throw new InvalidOperationException("The broadcast socket wrapper returned null.");
				}
			}
			_socket.PacketReceivedAsync += OnReceivedAsync;
			if (_broadcastReceiveSocket != null)
			{
				_broadcastReceiveSocket.PacketReceivedAsync += OnReceivedAsync;
			}
		}
		catch
		{
			_CloseFailedSocket(_socket);
			_CloseFailedSocket(_broadcastReceiveSocket);
			udpV4?.Dispose();
			udpV6?.Dispose();
			udpBroadcast?.Dispose();
			_socket = null;
			_broadcastReceiveSocket = null;
			_broadcaster = null;
			_ownsSockets = false;
			IPV4Port = 0;
			IPV6Port = 0;
			ApplicationID = 0;
			State = NetworkMessengerState.NotInitialized;
			throw;
		}
		_ownsSockets = true;
		State = NetworkMessengerState.Initialized;
		NetworkingInitialized?.Invoke(this, EventArgs.Empty);
		UdpClient? _CreateUdpClient(AddressFamily addressFamily)
		{
			UdpClient? udp = null;
			try
			{
				udp = new UdpClient(addressFamily);
				IPAddress address = addressFamily == AddressFamily.InterNetwork ? IPAddress.Any : IPAddress.IPv6Any;
				udp.Client.Bind(new IPEndPoint(address, port));
				return udp;
			}
			catch (Exception ex)
			{
				udp?.Dispose();
				if (throwOnBindError)
				{
					throw;
				}
				Logger.Log(ex.ToString());
				return null;
			}
		}
		void _CloseFailedSocket(IVirtualSocket? socket)
		{
			if (socket == null)
			{
				return;
			}
			try
			{
				try
				{
					socket.PacketReceivedAsync -= OnReceivedAsync;
				}
				finally
				{
					socket.Close();
				}
			}
			catch (Exception)
			{
				// A wrapper may fail to close. Still dispose the underlying UDP sockets and report the startup error.
			}
		}
	}

	/// <summary>
	/// Initializes networking using the specified virtual sockets.
	/// </summary>
	/// <param name="appID">The identifier used to prevent the current application from inadvertently connecting with different applications.</param>
	/// <param name="socket">The virtual socket to use for non-broadcast messages.</param>
	/// <param name="ownsSocket">If true, calling ShutdownNetworking() will close the passed virtual sockets.</param>
	public void InitializeNetworking(int appID, IVirtualSocket socket, bool ownsSocket = true)
	{
		if (socket == null)
		{
			throw new ArgumentNullException("socket");
		}
		if (State != NetworkMessengerState.NotInitialized)
		{
			throw new InvalidOperationException("Networking is already initialized.");
		}
		State = NetworkMessengerState.Initializing;
		NetworkingInitializing?.Invoke(this, EventArgs.Empty);
		ApplicationID = appID;
		_ownsSockets = ownsSocket;
		_socket = socket;
		if (socket.BroadcastEndPoint != null)
		{
			_broadcaster = new InternalBroadcaster(this, socket.BroadcastEndPoint);
		}
		_socket.PacketReceivedAsync += OnReceivedAsync;
		if (_broadcastReceiveSocket != null)
		{
			_broadcastReceiveSocket.PacketReceivedAsync += OnReceivedAsync;
		}
		State = NetworkMessengerState.Initialized;
		NetworkingInitialized?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Shuts down networking and closes the UDP sockets.
	/// </summary>
	/// <param name="immediate">
	/// If true, then the network sockets will be closed immediately.
	/// If false, then the network sockets will be closed once all pending messages have been successfully sent and acked.
	/// </param>
	public async Task ShutdownNetworking(bool immediate = false)
	{
		if (!IsNetworkingInitialized)
		{
			throw new InvalidOperationException("Networking is not initialized.");
		}
		CancelAllConnectionRequests();
		RemoteConnections.CloseAllConnections();
		SendMessages();
		State = NetworkMessengerState.ShuttingDown;
		NetworkingShuttingDown?.Invoke(this, EventArgs.Empty);
		if (!immediate && _sessions.Count > 0)
		{
			_shutdownCompletionSource = new TaskCompletionSource();
			await _shutdownCompletionSource.Task;
			_shutdownCompletionSource = null;
		}
		IPV4Port = 0;
		IPV6Port = 0;
		ApplicationID = 0;
		if (_ownsSockets)
		{
			_socket.Close();
			_broadcastReceiveSocket?.Close();
		}
		_socket = null;
		_broadcastReceiveSocket = null;
		_broadcaster?.InvokeClosed();
		_broadcaster = null;
		State = NetworkMessengerState.NotInitialized;
		NetworkingShutDown?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Measures the round-trip communications latency to the specified target
	/// by sending it one message and measuring how long it takes to receive a response.
	/// </summary>
	/// <param name="target">The IP address and port of the remote NetworkMessenger.</param>
	/// <returns>
	/// A task that is completed when the ping is returned.
	/// The value of the task will either be the round-trip ping time, or null if the ping was not successful.
	/// </returns>
	public Task<Time?> Ping(EndPoint target)
	{
		if (State != NetworkMessengerState.Initialized)
		{
			throw new InvalidOperationException("Networking is not initialized.");
		}
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		SessionID sid = SessionID.NewRandom();
		SessionState ss = GetAndUpdateSessionState(sid, target);
		Time time = EnqueuePing(ss);
		TaskCompletionSource<Time?> tcs = new TaskCompletionSource<Time?>();
		ss.AwaitingStandalonePingReturns.Add(time, tcs);
		return tcs.Task;
	}

	/// <summary>
	/// Measures the round-trip communications latency to the specified target
	/// by sending it one message and measuring how long it takes to receive a response.
	/// </summary>
	/// <param name="target">The IP address of the remote NetworkMessenger.</param>
	/// <returns>
	/// A task that is completed when the ping is returned.
	/// The value of the task will either be the round-trip ping time, or null if the ping was not successful.
	/// </returns>
	public Task<Time?> Ping(IPAddress target, int? port = null)
	{
		return Ping(new IPEndPoint(target, port ?? GetPort(target.AddressFamily)));
	}

	/// <summary>
	/// Measures the round-trip communications latency to the specified target
	/// by sending it one message and measuring how long it takes to receive a response.
	/// </summary>
	/// <param name="target">The IP address or hostname of the RemoteClient.</param>
	/// <param name="defaultPort">The default port if 'target' does not contain a port, or null to use the current port.</param>
	/// <returns>
	/// A task that is completed when the ping is returned.
	/// The value of the task will either be the round-trip ping time, or null if the ping was not successful.
	/// </returns>
	public Task<Time?> Ping(string target, int? defaultPort = null)
	{
		return Ping(ParseIPEndPoint(target, defaultPort));
	}

	/// <summary>
	/// Sends a request to connect to the specified remote NetworkMessenger.
	/// </summary>
	/// <param name="target">The IP address and port of the remote NetworkMessenger.</param>
	/// <param name="message">An optional message to attach to the connection request.</param>
	public Task<ConnectionResult> ConnectTo(EndPoint target, MessageData? message = null)
	{
		if (State != NetworkMessengerState.Initialized)
		{
			throw new InvalidOperationException("Networking is not initialized.");
		}
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		if (IsConnectedTo(target))
		{
			throw new InvalidOperationException($"Already connected to '{target}'.");
		}
		if (IsConnectingTo(target))
		{
			throw new InvalidOperationException($"Already connecting to '{target}'.");
		}
		SessionID sid = SessionID.NewRandom();
		PendingConnection pc = new PendingConnection(target, sid);
		_pendingConnections.Add(pc);
		using MessageData actualMessage = MessageData.Alloc();
		BinaryWriter writer = actualMessage.GetWriter();
		writer.Write(UniqueID);
		message?.WriteTo(writer, writeLength: false);
		SessionState ss = GetAndUpdateSessionState(sid, target);
		EnqueueMessage(MessageType.ConnectionRequest, actualMessage, ss, 0, 0);
		return pc.CompletionSource.Task;
	}

	/// <summary>
	/// Sends a request to connect to the specified remote NetworkMessenger. The target port will be the same port
	/// used by this NetworkMessenger.
	/// </summary>
	/// <param name="target">The IP address of the remote NetworkMessenger.</param>
	/// <param name="message">An optional message to attach to the connection request.</param>
	public Task<ConnectionResult> ConnectTo(IPAddress target, int? port = null, MessageData? message = null)
	{
		return ConnectTo(new IPEndPoint(target, port ?? GetPort(target.AddressFamily)), message);
	}

	/// <summary>
	/// Sends a request to connect to the specified RemoteClient.
	/// </summary>
	/// <param name="target">The IP address or hostname of the RemoteClient.</param>
	/// <param name="message">An optional message to attach to the connection request.</param>
	/// <param name="defaultPort">The default port if 'target' does not contain a port, or null to use the current port.</param>
	public Task<ConnectionResult> ConnectTo(string target, MessageData? message = null, int? defaultPort = null)
	{
		return ConnectTo(ParseIPEndPoint(target, defaultPort), message);
	}

	/// <summary>
	/// Returns an IPEndPoint parsed from the specified target string, which may be an ip address,
	/// ip address and port number combination, hostname, or hostname and port number combination.
	/// </summary>
	/// <param name="defaultPort">The port to use if the string doesn't specify a port, or null to use this NetworkMessenger's port.</param>
	public IPEndPoint ParseIPEndPoint(string target, int? defaultPort = null)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		target = target.Trim();
		Match m = IPV6_WITH_PORT_RE.Match(target);
		int port;
		IPAddress ip;
		if (m.Success)
		{
			ip = IPAddress.Parse(m.Groups[1].Value);
			if (!int.TryParse(m.Groups[2].Value, out port))
			{
				throw new InvalidOperationException("Unable to parse port number.");
			}
			return new IPEndPoint(ip, port);
		}
		if (IPAddress.TryParse(target, out ip))
		{
			return new IPEndPoint(ip, defaultPort ?? GetPort(ip.AddressFamily));
		}
		m = HOST_WITH_PORT_RE.Match(target);
		if (m.Success)
		{
			string host = m.Groups[1].Value;
			if (!IPAddress.TryParse(host, out ip))
			{
				ip = Dns.GetHostEntry(host).AddressList[0];
			}
			if (!int.TryParse(m.Groups[2].Value, out port))
			{
				throw new InvalidOperationException("Unable to parse port number.");
			}
			return new IPEndPoint(ip, port);
		}
		if (!IPAddress.TryParse(target, out ip))
		{
			ip = Dns.GetHostEntry(target).AddressList[0];
		}
		return new IPEndPoint(ip, defaultPort ?? GetPort(ip.AddressFamily));
	}

	/// <summary>
	/// Returns whether this NetworkMessenger is currently attempting to connect to the specified remote NetworkMessenger.
	/// </summary>
	public bool IsConnectingTo(EndPoint target)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		return _pendingConnections.Any((PendingConnection pc) => object.Equals(pc.EndPoint, target));
	}

	/// <summary>
	/// Returns whether this NetworkMessenger is currently attempting to connect to the specified remote NetworkMessenger.
	/// </summary>
	public bool IsConnectingTo(IPAddress target, int? port = null)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		return IsConnectingTo(new IPEndPoint(target, port ?? GetPort(target.AddressFamily)));
	}

	/// <summary>
	/// Returns whether this NetworkMessenger is currently attempting to connect to the specified remote NetworkMessenger.
	/// </summary>
	/// <param name="defaultPort">The default port if 'target' does not contain a port, or null to use the current port.</param>
	public bool IsConnectingTo(string target, int? defaultPort = null)
	{
		return IsConnectingTo(ParseIPEndPoint(target, defaultPort));
	}

	/// <summary>
	/// Cancels a request to connect to the specified remote NetworkMessenger.
	/// </summary>
	public void CancelConnectionRequest(EndPoint target)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		if (State != NetworkMessengerState.Initialized && State != NetworkMessengerState.ShuttingDown)
		{
			throw new InvalidOperationException("Networking is not initialized.");
		}
		if (!_pendingConnections.TryFind((PendingConnection pendingConnection) => pendingConnection.EndPoint.Equals(target), out var pc))
		{
			return;
		}
		if (_sessions.TryGetValue(pc.SessionID, out SessionState ss) && ss.Streams.TryGetValue(0, out SessionStreamState sss))
		{
			MsgID id = sss.NextOutgoingMessageID++;
			using MessageData data = MessageData.Alloc();
			using QueuedMessage qm = QueuedMessage.Alloc(id, 0, MessageType.ConnectionClose, data, ClockTime, sss.LastSentReliableID, Time.Zero, 0);
			SendPacket(pc.SessionID, ss, new LinkedListNode<QueuedMessage>(qm));
		}
		_pendingConnections.Remove(pc);
		_sessions.Remove(pc.SessionID);
		_deadSessions.Add(pc.SessionID, ClockTime);
		pc.CompletionSource.SetResult(ConnectionResult.CreateCanceled());
	}

	/// <summary>
	/// Cancels a request to connect to the specified remote NetworkMessenger.
	/// </summary>
	public void CancelConnectionRequest(IPAddress target, int? port = null)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		CancelConnectionRequest(new IPEndPoint(target, port ?? GetPort(target.AddressFamily)));
	}

	/// <summary>
	/// Cancels a request to connect to the specified remote NetworkMessenger.
	/// </summary>
	/// <param name="defaultPort">The default port if 'target' does not contain a port, or null to use the current port.</param>
	public void CancelConnectionRequest(string target, int? defaultPort = null)
	{
		CancelConnectionRequest(ParseIPEndPoint(target, defaultPort));
	}

	/// <summary>
	/// Cancels all pending requests to connect to remote NetworkMessengers.
	/// </summary>
	public void CancelAllConnectionRequests()
	{
		if (State != NetworkMessengerState.Initialized && State != NetworkMessengerState.ShuttingDown)
		{
			throw new InvalidOperationException("Networking is not initialized.");
		}
		List<EndPoint> pendingConnections = new List<EndPoint>(PendingConnections);
		foreach (EndPoint ep in pendingConnections)
		{
			CancelConnectionRequest(ep);
		}
	}

	/// <summary>
	/// Closes the specified Connection.
	/// </summary>
	/// <param name="message">The message to send to the remote NetworkMessenger before disconnecting.</param>
	public override void CloseConnection(MessengerID messengerID, MessageData? message = null)
	{
		if (base.IsConnectedTo(messengerID))
		{
			base.CloseConnection(messengerID, message);
			return;
		}
		if (!_connections.TryGetValue(messengerID, out InternalRemoteConnection rc))
		{
			throw new InvalidOperationException($"Connection {messengerID} is not open.");
		}
		rc.Close(message);
	}

	/// <summary>
	/// Closes the specified Connection.
	/// </summary>
	/// <param name="message">The message to send to the remote NetworkMessenger before disconnecting.</param>
	public void CloseConnection(EndPoint endPoint, MessageData? message = null)
	{
		if (endPoint == null)
		{
			throw new ArgumentNullException("endPoint");
		}
		this[endPoint].Close(message);
	}

	/// <summary>
	/// Returns whether there is currently a connection open to the specified Messenger.
	/// </summary>
	public override bool IsConnectedTo(MessengerID messengerID)
	{
		if (!base.IsConnectedTo(messengerID))
		{
			return _connections.ContainsKey(messengerID);
		}
		return true;
	}

	/// <summary>
	/// Returns whether there is currently a connection open to the specified NetworkMessenger.
	/// </summary>
	public bool IsConnectedTo(EndPoint endPoint)
	{
		if (endPoint == null)
		{
			throw new ArgumentNullException("endPoint");
		}
		return _connections.Values.Any((InternalRemoteConnection c) => object.Equals(c.TargetEndPoint, endPoint));
	}

	/// <summary>
	/// Returns an enumerator that iterates through all the Connections currently active for this NetworkMessenger.
	/// </summary>
	public override IEnumerator<Connection> GetEnumerator()
	{
		foreach (Connection item in EnumerateBaseConnections())
		{
			yield return item;
		}
		foreach (InternalRemoteConnection value in _connections.Values)
		{
			yield return value;
		}
	}

	/// <summary>
	/// Sends an empty, meaningless message to the specified remote NetworkMessenger.
	/// This can be useful for opening ports in NATs.
	/// </summary>
	public void SendEmptyMessage(EndPoint target)
	{
		if (State != NetworkMessengerState.Initialized)
		{
			throw new InvalidOperationException("Networking is not initialized.");
		}
		using (_lockObj.EnterScope())
		{
			SessionID sid = new SessionID(target);
			SessionState ss = GetAndUpdateSessionState(sid, target);
			SendPacket(sid, ss, null);
		}
	}

	/// <summary>
	/// Gets the debug text to be printed by the Director.
	/// </summary>
	public override string GetDebugText()
	{
		StringBuilder sb;
		using (TempStringBuilder.Alloc(out sb))
		{
			sb.Append(base.GetDebugText());
			StringBuilder stringBuilder = sb;
			StringBuilder stringBuilder2 = stringBuilder;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(17, 1, stringBuilder);
			handler.AppendLiteral("\tSend Rate: ");
			handler.AppendFormatted(CurrentBytesSentPerSecond);
			handler.AppendLiteral(" bps\n");
			stringBuilder2.Append(ref handler);
			stringBuilder = sb;
			StringBuilder stringBuilder3 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(20, 1, stringBuilder);
			handler.AppendLiteral("\tReceive Rate: ");
			handler.AppendFormatted(CurrentBytesReceivedPerSecond);
			handler.AppendLiteral(" bps\n");
			stringBuilder3.Append(ref handler);
			stringBuilder = sb;
			StringBuilder stringBuilder4 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(22, 1, stringBuilder);
			handler.AppendLiteral("\tReceive Loss Rate: ");
			handler.AppendFormatted((int)(CurrentUnreliableMessageLossRate * 100f));
			handler.AppendLiteral("%\n");
			stringBuilder4.Append(ref handler);
			foreach (var (sid, ss) in _sessions)
			{
				if (sid.ID != 0L)
				{
					stringBuilder = sb;
					StringBuilder stringBuilder5 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(4, 2, stringBuilder);
					handler.AppendLiteral("\t");
					handler.AppendFormatted(ss.EndPoint);
					handler.AppendLiteral(" (");
					handler.AppendFormatted(sid.ID, "X16");
					handler.AppendLiteral(")");
					stringBuilder5.AppendLine(ref handler);
				}
				else
				{
					stringBuilder = sb;
					StringBuilder stringBuilder6 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(1, 1, stringBuilder);
					handler.AppendLiteral("\t");
					handler.AppendFormatted(ss.EndPoint);
					stringBuilder6.AppendLine(ref handler);
				}
				sb.Append(ss.GetDebugText(ClockTime, this));
			}
			return sb.ToString();
		}
	}

	/// <summary>
	/// Returns the local port used for the specified IP address family.
	/// </summary>
	private int GetPort(AddressFamily family)
	{
		return family switch
		{
			AddressFamily.InterNetwork => IPV4Port, 
			AddressFamily.InterNetworkV6 => IPV6Port, 
			_ => throw new InvalidOperationException($"Cannot get the current port for address family {family}."), 
		};
	}

	/// <summary>
	/// Receives pending incoming messages.
	/// </summary>
	protected override void SubclassReceiveMessages()
	{
		if (State == NetworkMessengerState.Initialized || State == NetworkMessengerState.ShuttingDown)
		{
			ProcessReceivedPackets();
			ProcessReceivedMessages();
			ProcessUnresponsiveSessions();
			ForgetDeadSessions();
		}
		UpdateReceivedPerSecond();
	}

	/// <summary>
	/// Immediately sends pending outgoing messages.
	/// </summary>
	protected override void SubclassSendMessages()
	{
		if (State == NetworkMessengerState.Initialized || State == NetworkMessengerState.ShuttingDown)
		{
			Time dt = Mathx.Min(ClockTime - _lastSendTime, 1.0);
			long sendBytes = (long)((float)MaxSendRate * (float)dt);
			_sendBytesRemaining = Mathx.Min(_sendBytesRemaining + sendBytes, sendBytes);
			EnqueueOutgoingAcks();
			EnqueuePings();
			SendPackets();
			UpdateSentPerSecond();
			if (_shutdownCompletionSource != null && _sessions.Count == 0)
			{
				_shutdownCompletionSource.SetResult();
			}
		}
		_lastSendTime = ClockTime;
	}

	/// <summary>
	/// Updates the current number of received bytes/packets/messages per second.
	/// </summary>
	private void UpdateReceivedPerSecond()
	{
		if (!(ClockTime >= _lastReceivedResetTime + 1f))
		{
			return;
		}
		Time elapsed = ClockTime - _lastReceivedResetTime;
		CurrentBytesReceivedPerSecond = (int)(_bytesReceivedThisSecond / elapsed);
		_bytesReceivedThisSecond = 0L;
		CurrentUnreliableMessageLossRate = ((_unreliableMessagesDroppedThisSecond == 0L) ? 0f : ((float)_unreliableMessagesDroppedThisSecond / (float)(_unreliableMessagesReceivedThisSecond + _unreliableMessagesDroppedThisSecond)));
		if (float.IsNaN(CurrentUnreliableMessageLossRate))
		{
			CurrentUnreliableMessageLossRate = 0f;
		}
		_unreliableMessagesReceivedThisSecond = 0L;
		_unreliableMessagesDroppedThisSecond = 0L;
		foreach (SessionState ss in _sessions.Values)
		{
			ss.BytesReceivedLastSecond = (int)(ss.BytesReceivedThisSecond / elapsed);
			ss.BytesReceivedThisSecond = 0L;
			ss.CurrentUnreliableMessageLossRate = (float)ss.UnreliableMessagesDroppedThisSecond / (float)(ss.UnreliableMessagesReceivedThisSecond + ss.UnreliableMessagesDroppedThisSecond);
			if (float.IsNaN(ss.CurrentUnreliableMessageLossRate))
			{
				ss.CurrentUnreliableMessageLossRate = 0f;
			}
			ss.UnreliableMessagesReceivedThisSecond = 0L;
			ss.UnreliableMessagesDroppedThisSecond = 0L;
		}
		_lastReceivedResetTime = ClockTime;
	}

	/// <summary>
	/// Updates the current number of sent bytes/packets/messages per second.
	/// </summary>
	private void UpdateSentPerSecond()
	{
		if (!(ClockTime >= _lastSentResetTime + 1f))
		{
			return;
		}
		Time elapsed = ClockTime - _lastSentResetTime;
		CurrentBytesSentPerSecond = (int)(_bytesSentThisSecond / elapsed);
		_bytesSentThisSecond = 0L;
		foreach (SessionState ss in _sessions.Values)
		{
			ss.BytesSentLastSecond = (int)(ss.BytesSentThisSecond / elapsed);
			ss.BytesSentThisSecond = 0L;
		}
		_lastSentResetTime = ClockTime;
	}

	/// <summary>
	/// Enumerates the Connections in the base type.
	/// </summary>
	private IEnumerable<Connection> EnumerateBaseConnections()
	{
		using IEnumerator<Connection> connections = base.GetEnumerator();
		while (connections.MoveNext())
		{
			yield return connections.Current;
		}
	}

	/// <summary>
	/// Called when a UDP packet has been received.
	/// </summary>
	private void OnReceivedAsync(MessageData data, EndPoint sender)
	{
		if (State == NetworkMessengerState.Initialized || State == NetworkMessengerState.ShuttingDown)
		{
			data.Retain();
			_receivedPackets.Enqueue((data, sender));
		}
	}

	/// <summary>
	/// Processes all of the received packets.
	/// </summary>
	private void ProcessReceivedPackets()
	{
		(MessageData, EndPoint) packet;
		while (_receivedPackets.TryDequeue(out packet))
		{
			using (packet.Item1)
			{
				ProcessReceivedPacket(packet.Item1, packet.Item2);
			}
		}
	}

	/// <summary>
	/// Processes the specified received packet.
	/// </summary>
	private void ProcessReceivedPacket(MessageData data, EndPoint sender)
	{
		int totalLength = data.Length + 28;
		_bytesReceivedThisSecond += totalLength;
		TotalBytesReceived += totalLength;
		MemoryStream stream = data.GetStream(resetPosition: false);
		BinaryReader reader = data.GetReader(resetPosition: false);
		int crcWithAppID = reader.ReadInt32();
		_crc.Initialize();
		uint computedCrc = _crc.ComputeCrc(stream.GetBuffer(), (int)stream.Position, (int)(stream.Length - stream.Position));
		int computedCrcWithAppID = (int)(computedCrc ^ (uint)ApplicationID ^ 0x134D7C8);
		if (crcWithAppID != computedCrcWithAppID)
		{
			return;
		}
		ulong sidNum = reader.ReadUInt64();
		if (sidNum == 0L)
		{
			if (_broadcaster == null || !_broadcaster.EnableReceiving)
			{
				return;
			}
			MessengerID mid = reader.ReadMessengerID();
			if (mid == UniqueID)
			{
				return;
			}
		}
		SessionID sid = ((sidNum != 0L) ? new SessionID(sidNum) : new SessionID(sender));
		if (_deadSessions.ContainsKey(sid))
		{
			return;
		}
		SessionState ss = GetAndUpdateSessionState(sid, sender);
		ss.BytesReceivedThisSecond += (int)stream.Length;
		ss.TotalBytesReceived += (int)stream.Length;
		ss.LastReceivedTime = ClockTime;
		ushort messageCount = reader.ReadUInt16();
		MsgID lastMessageID = default;
		byte lastMessageStreamIndex = 0;
		MsgID lastPrevReliableID = default;
		for (int i = 0; i < messageCount; i++)
		{
			byte flagsAndType = reader.ReadByte();
			MessageType type = (MessageType)(flagsAndType & 0x1F);
			bool isConsecutiveID = (flagsAndType & 0x80) != 0;
			bool isSamePrevReliableID = (flagsAndType & 0x40) != 0;
			bool isPrevMessagePrevReliable = (flagsAndType & 0x20) != 0;
			MsgID messageID = (isConsecutiveID ? (lastMessageID + 1) : MsgID.ReadFrom(reader));
			byte streamIndex = (isConsecutiveID ? lastMessageStreamIndex : reader.ReadByte());
			SessionStreamState sss = ss.GetStreamState(streamIndex);
			if (IsTypeReliable(type) || sss.OutgoingAcks.Count > 0)
			{
				sss.OutgoingAcks[messageID] = ClockTime;
			}
			MsgID prevReliableID;
			if (isSamePrevReliableID)
			{
				prevReliableID = lastPrevReliableID;
			}
			else
			{
				prevReliableID = (isPrevMessagePrevReliable ? lastMessageID : MsgID.ReadFrom(reader));
			}
			int length = (int)reader.ReadVariableLengthUInt32();
			MessageData newData = MessageData.Alloc(stream, length);
			if ((messageID > sss.LastReceivedOrderedID || IsTypeUnordered(type)) && !sss.IncomingUnprocessedQueue.ContainsKey(messageID))
			{
				QueuedMessage qm = QueuedMessage.Alloc(messageID, streamIndex, type, newData, ClockTime, prevReliableID, 0f, 0);
				sss.IncomingUnprocessedQueue.Add(qm.ID, qm);
			}
			newData.Release();
			lastMessageID = messageID;
			lastMessageStreamIndex = streamIndex;
			lastPrevReliableID = prevReliableID;
		}
	}

	/// <summary>
	/// Processes all received messages in all sessions until there are messages that cannot be processed
	/// because they depend on earlier unreceived messages.
	/// </summary>
	private void ProcessReceivedMessages()
	{
		using TempList<KeyValuePair<SessionID, SessionState>> sessions = TempList<KeyValuePair<SessionID, SessionState>>.Alloc();
		using TempList<KeyValuePair<byte, SessionStreamState>> streams = TempList<KeyValuePair<byte, SessionStreamState>>.Alloc();
		sessions.AddRange(_sessions);
		foreach (var (sid, ss) in sessions)
		{
			if (!_sessions.ContainsKey(sid))
			{
				continue;
			}
			streams.AddRange(ss.Streams);
			bool processedAny = false;
			byte key;
			SessionStreamState value;
			foreach (KeyValuePair<byte, SessionStreamState> item in streams)
			{
				item.Deconstruct(out key, out value);
				byte streamIndex = key;
				SessionStreamState sss = value;
				if (sss.IncomingUnprocessedQueue.Count > 0)
				{
					ProcessReceivedMessages(sid, streamIndex, ss, sss, ref processedAny);
				}
			}
			if (processedAny)
			{
				foreach (KeyValuePair<byte, SessionStreamState> item2 in streams)
				{
					item2.Deconstruct(out key, out value);
					SessionStreamState sss2 = value;
					foreach (QueuedMessage qm2 in sss2.IncomingUnprocessedQueue.Values)
					{
						qm2.TimeEnqueued = ClockTime;
					}
				}
			}
			streams.Clear();
		}
	}

	/// <summary>
	/// Processes all received messages for the specified session until there are messages that cannot be processed
	/// because they depend on earlier unreceived messages.
	/// </summary>
	private void ProcessReceivedMessages(SessionID sid, byte streamIndex, SessionState ss, SessionStreamState sss, ref bool processedAny)
	{
		int initUnprocessedCount = sss.IncomingUnprocessedQueue.Count;
		QueuedMessage qm;
		while (sss.IncomingUnprocessedQueue.Count > 0 && ((qm = sss.IncomingUnprocessedQueue.First().Value).PrevReliableID <= sss.LastReceivedOrderedID || IsTypeUnordered(qm.Type)))
		{
			if (sid.ID != 0L && qm.ID > sss.LastReceivedID)
			{
				if (!IsTypeReliable(qm.Type))
				{
					_unreliableMessagesReceivedThisSecond++;
					_totalUnreliableMessagesReceived++;
					ss.UnreliableMessagesReceivedThisSecond++;
					ss.TotalUnreliableMessagesReceived++;
				}
				long unreliableMessagesDropped = qm.ID - sss.LastReceivedID - 1;
				_unreliableMessagesDroppedThisSecond += unreliableMessagesDropped;
				_totalUnreliableMessagesDropped += unreliableMessagesDropped;
				ss.UnreliableMessagesDroppedThisSecond += unreliableMessagesDropped;
				ss.TotalUnreliableMessagesDropped += unreliableMessagesDropped;
			}
			if (!sss.IncomingUnprocessedQueue.Remove(qm.ID))
			{
				StringBuilder sb = new StringBuilder("Failed to remove message from unprocessed queue.\n");
				sb.AppendLine("Message ID: " + qm.ID);
				sb.AppendLine("Queued messages: " + sss.IncomingUnprocessedQueue.Count);
				foreach (MsgID key in sss.IncomingUnprocessedQueue.Keys)
				{
					sb.AppendLine("\t" + key);
				}
				throw new Exception(sb.ToString());
			}
			if (!IsTypeUnordered(qm.Type))
			{
				sss.LastReceivedOrderedID = qm.ID;
			}
			else if (qm.ID - 1073741824 > sss.LastReceivedOrderedID)
			{
				sss.LastReceivedOrderedID = qm.ID - 1073741824;
			}
			if (qm.ID > sss.LastReceivedID)
			{
				sss.LastReceivedID = qm.ID;
			}
			sss.IncomingHalfProcessedQueue.Add(qm.ID, qm);
		}
		if (sss.IncomingUnprocessedQueue.Count < initUnprocessedCount)
		{
			processedAny = true;
		}
		while (sss.IncomingHalfProcessedQueue.Count > 0)
		{
			qm = sss.IncomingHalfProcessedQueue.First().Value;
			switch (qm.Type)
			{
			case MessageType.ReliableSplitMessageHeader:
			case MessageType.UnreliableSplitMessageHeader:
			case MessageType.UnreliableUnorderedSplitMessageHeader:
			{
				BinaryReader reader = qm.Data.GetReader();
				int count = reader.ReadInt32();
				MessageType combinedType = (MessageType)reader.ReadByte();
				MessageType fragmentType = qm.Type + 1;
				if (HasAllMessages(sss, qm.ID + 1, count - 1, fragmentType))
				{
					QueuedMessage combinedQM = RebuildSplitMessage(sss, qm.Data, qm.ID, qm.StreamIndex, count, combinedType);
					ProcessReceivedMessage(combinedQM, sid, streamIndex, ss);
					combinedQM.Release();
					RemoveAllMessages(sss, qm.ID, count);
				}
				else
				{
					if (qm.Type == MessageType.ReliableSplitMessageHeader)
					{
						return;
					}
					RemoveAllMessages(sss, qm.ID, count);
				}
				break;
			}
			case MessageType.ReliableSplitMessageFragment:
				if (!sss.IncomingHalfProcessedQueue.Remove(qm.ID))
				{
					throw new Exception("Internal Error: Failed to remove message from half-processed queue.");
				}
				qm.Release();
				break;
			case MessageType.UnreliableSplitMessageFragment:
			case MessageType.UnreliableUnorderedSplitMessageFragment:
				if (!sss.IncomingHalfProcessedQueue.Remove(qm.ID))
				{
					throw new Exception("Internal Error: Failed to remove message from half-processed queue.");
				}
				qm.Release();
				break;
			default:
				ProcessReceivedMessage(qm, sid, streamIndex, ss);
				if (!sss.IncomingHalfProcessedQueue.Remove(qm.ID))
				{
					throw new Exception("Internal Error: Failed to remove message from half-processed queue.");
				}
				qm.Release();
				break;
			}
		}
	}

	/// <summary>
	/// Returns whether the specified SessionState's incoming message queue has all of the specified messages in it. Also validates their type.
	/// </summary>
	private static bool HasAllMessages(SessionStreamState sss, MsgID startID, int count, MessageType type)
	{
		for (MsgID id = startID; id < startID + count; ++id)
		{
			if (!sss.IncomingHalfProcessedQueue.TryGetValue(id, out QueuedMessage _))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Removes the specified range of messages from the specified queue.
	/// </summary>
	private static void RemoveAllMessages(SessionStreamState sss, MsgID startID, int count)
	{
		for (MsgID id = startID; id < startID + count; ++id)
		{
			if (sss.IncomingHalfProcessedQueue.TryGetValue(id, out QueuedMessage qm))
			{
				if (!sss.IncomingHalfProcessedQueue.Remove(qm.ID))
				{
					throw new Exception("Internal Error: Failed to remove message from half-processed queue.");
				}
				qm.Release();
			}
		}
	}

	/// <summary>
	/// Rebuilds a message from multiple split message fragments.
	/// </summary>
	private QueuedMessage RebuildSplitMessage(SessionStreamState sss, MessageData headerData, MsgID headerID, byte streamIndex, int count, MessageType combinedType)
	{
		MemoryStream headerStream = headerData.GetStream(resetPosition: false);
		MessageData newData = MessageData.Alloc();
		MemoryStream newDataStream = newData.GetStream();
		newDataStream.Write(headerStream.GetBuffer(), (int)headerStream.Position, (int)(headerStream.Length - headerStream.Position));
		for (MsgID id = headerID + 1; id < headerID + count; ++id)
		{
			QueuedMessage qm = sss.IncomingHalfProcessedQueue[id];
			MemoryStream qmDataStream = qm.Data.GetStream();
			newDataStream.Write(qmDataStream.GetBuffer(), 0, (int)qmDataStream.Length);
		}
		QueuedMessage ret = QueuedMessage.Alloc(headerID, streamIndex, combinedType, newData, ClockTime, default, Time.Zero, 0);
		newData.Release();
		return ret;
	}

	/// <summary>
	/// Processes the specified received message.
	/// </summary>
	private void ProcessReceivedMessage(QueuedMessage qm, SessionID sid, byte streamIndex, SessionState ss)
	{
		switch (qm.Type)
		{
		case MessageType.ConnectionRequest:
			ProcessConnectionRequestMessage(qm, streamIndex, ss);
			return;
		case MessageType.ConnectionAccept:
			ProcessConnectionAcceptMessage(qm, sid, streamIndex, ss);
			return;
		case MessageType.ConnectionDeny:
			ProcessConnectionDenyMessage(qm, sid, streamIndex, ss);
			return;
		case MessageType.ConnectionClose:
			ProcessConnectionCloseMessage(qm, streamIndex, ss);
			return;
		case MessageType.ReliableUserMessage:
		case MessageType.UnreliableUserMessage:
		case MessageType.UnreliableUnorderedUserMessage:
			ProcessReceivedUserMessage(qm, sid, streamIndex, ss);
			return;
		case MessageType.Ack:
			ProcessAckMessage(qm, ss);
			return;
		case MessageType.Ping:
			ProcessPingMessage(qm, ss);
			return;
		case MessageType.PingReturn:
			ProcessPingReturnMessage(qm, ss);
			return;
		}
		throw new NotSupportedException($"Message type '{qm.Type}' is not supported.");
	}

	/// <summary>
	/// Processes the specified connection request message.
	/// </summary>
	private void ProcessConnectionRequestMessage(QueuedMessage qm, byte streamIndex, SessionState ss)
	{
		bool acceptedOrDenied = false;
		if (State == NetworkMessengerState.ShuttingDown)
		{
			_DenyCallback(null);
			return;
		}
		BinaryReader reader = qm.Data.GetReader();
		MessengerID messengerID = reader.ReadMessengerID();
		InternalRemoteConnection rc;
		if (!_connections.ContainsKey(messengerID) && !IsConnectedTo(ss.EndPoint))
		{
			rc = new InternalRemoteConnection(ss, messengerID, this);
			TransmitMode mode = GetTransmitMode(qm.Type);
			Message message;
			using (MessageData subData = MessageData.Alloc(qm.Data, (int)reader.BaseStream.Position, (int)reader.BaseStream.Length - (int)reader.BaseStream.Position))
			{
				message = Message.Alloc(subData, messengerID, ss.EndPoint, null, mode, streamIndex);
			}
			ConnectionRequested?.Invoke(this, new ConnectionRequestedEventArgs(rc, message, _AcceptCallback, _DenyCallback));
			message.Release();
			if (!acceptedOrDenied)
			{
				_DenyCallback(null);
			}
		}
		void _AcceptCallback(MessageData? returnMessage)
		{
			if (acceptedOrDenied)
			{
				throw new InvalidOperationException("The connection request has already been explicitly accepted or denied.");
			}
			acceptedOrDenied = true;
			using (MessageData actualReturnMessage = MessageData.Alloc())
			{
				BinaryWriter writer = actualReturnMessage.GetWriter();
				writer.Write(UniqueID);
				returnMessage?.WriteTo(writer, writeLength: false);
				EnqueueMessage(MessageType.ConnectionAccept, actualReturnMessage, ss, 0, 0);
			}
			_connections.Add(messengerID, rc);
			ss.Connection = rc;
			RemoteConnections.InvokeConnectionOpened(rc);
			InvokeConnectionOpened(rc);
		}
		void _DenyCallback(MessageData? returnMessage)
		{
			if (acceptedOrDenied)
			{
				throw new InvalidOperationException("The connection request has already been explicitly accepted or denied.");
			}
			acceptedOrDenied = true;
			if (returnMessage == null)
			{
				returnMessage = MessageData.Alloc();
			}
			else
			{
				returnMessage.Retain();
			}
			EnqueueMessage(MessageType.ConnectionDeny, returnMessage, ss, 0, 0);
			returnMessage.Release();
		}
	}

	/// <summary>
	/// Processes the specified connection accept message.
	/// </summary>
	private void ProcessConnectionAcceptMessage(QueuedMessage qm, SessionID sid, byte streamIndex, SessionState ss)
	{
		BinaryReader reader = qm.Data.GetReader();
		MessengerID messengerID = reader.ReadMessengerID();
		if (!_connections.ContainsKey(messengerID) && _pendingConnections.TryFind((PendingConnection pendingConnection) => pendingConnection.SessionID == sid, out var pc))
		{
			InternalRemoteConnection rc = new InternalRemoteConnection(ss, messengerID, this);
			_connections.Add(messengerID, rc);
			ss.Connection = rc;
			_pendingConnections.Remove(pc);
			TransmitMode mode = GetTransmitMode(qm.Type);
			Message message;
			using (MessageData subData = MessageData.Alloc(qm.Data, (int)reader.BaseStream.Position, (int)reader.BaseStream.Length - (int)reader.BaseStream.Position))
			{
				message = Message.Alloc(subData, messengerID, ss.EndPoint, null, mode, streamIndex);
			}
			ConnectionAccepted?.Invoke(this, new ConnectionAcceptedEventArgs(rc, message));
			RemoteConnections.InvokeConnectionOpened(rc);
			InvokeConnectionOpened(rc);
			pc.CompletionSource.SetResult(ConnectionResult.CreateAccepted(rc, message));
			message.Release();
		}
	}

	/// <summary>
	/// Processes the specified connection deny message.
	/// </summary>
	private void ProcessConnectionDenyMessage(QueuedMessage qm, SessionID sid, byte streamIndex, SessionState ss)
	{
		if (ss.Connection == null && _pendingConnections.TryFind((PendingConnection pendingConnection) => pendingConnection.SessionID == sid, out var pc))
		{
			_pendingConnections.Remove(pc);
			TransmitMode mode = GetTransmitMode(qm.Type);
			Message message = Message.Alloc(qm.Data, null, ss.EndPoint, null, mode, streamIndex);
			ConnectionDenied?.Invoke(this, new ConnectionDeniedEventArgs(ss.EndPoint, message));
			pc.CompletionSource.SetResult(ConnectionResult.CreateDenied(message));
			message.Release();
		}
	}

	/// <summary>
	/// Processes the specified connection close message.
	/// </summary>
	private static void ProcessConnectionCloseMessage(QueuedMessage qm, byte streamIndex, SessionState ss)
	{
		if (ss.Connection != null)
		{
			TransmitMode mode = GetTransmitMode(qm.Type);
			Message message = Message.Alloc(qm.Data, ss.Connection.TargetID, ss.EndPoint, null, mode, streamIndex);
			ss.Connection.OnClosed(message, DisconnectionCause.DeliberateRemote, NotRespondingCause.None, ss);
			message.Release();
		}
	}

	/// <summary>
	/// Processes the specified received user message.
	/// </summary>
	private void ProcessReceivedUserMessage(QueuedMessage qm, SessionID sid, byte streamIndex, SessionState ss)
	{
		if (sid.ID == 0L)
		{
			_broadcaster?.ReceiveMessage(qm.Data, ss.EndPoint);
		}
		else if (ss.Connection != null)
		{
			TransmitMode mode = GetTransmitMode(qm.Type);
			ss.Connection.ReceiveMessage(qm.Data, mode, streamIndex);
		}
	}

	/// <summary>
	/// Processes the specified acknowledgment message.
	/// </summary>
	private void ProcessAckMessage(QueuedMessage qm, SessionState ss)
	{
		BinaryReader reader = qm.Data.GetReader(resetPosition: false);
		MsgID firstID = MsgID.ReadFrom(reader);
		ushort additionalIDs = reader.ReadUInt16();
		byte streamIndex = reader.ReadByte();
		MsgID lastID = firstID + additionalIDs;
		ss.LastAckReceivedTime = ClockTime;
		ss.GetStreamState(streamIndex).LastAckReceivedTime = ClockTime;
		LinkedListNode<QueuedMessage> lln = ss.OutgoingQueue.First;
		while (lln != null)
		{
			QueuedMessage qm2 = lln.Value;
			LinkedListNode<QueuedMessage> next = lln.Next;
			if (qm2.StreamIndex == streamIndex)
			{
				if (qm2.ID >= firstID && qm2.ID <= lastID)
				{
					qm2.Release();
					ss.OutgoingQueue.Remove(lln);
				}
				else
				{
					qm2.TimeEnqueued = ClockTime;
				}
			}
			lln = next;
		}
	}

	/// <summary>
	/// Processes the specified ping message. Enqueues a ping return message.
	/// </summary>
	private void ProcessPingMessage(QueuedMessage qm, SessionState ss)
	{
		BinaryReader reader = qm.Data.GetReader();
		Time time = reader.ReadDouble();
		EnqueuePingReturn(time, ss);
	}

	/// <summary>
	/// Processes the specified ping return message.
	/// </summary>
	private void ProcessPingReturnMessage(QueuedMessage qm, SessionState ss)
	{
		BinaryReader reader = qm.Data.GetReader();
		Time sentTime = reader.ReadDouble();
		Time elapsed = ClockTime - sentTime;
		ss.Connection?.ReceivePingReturn(elapsed);
		if (ss.AwaitingStandalonePingReturns.TryGetValue(sentTime, out TaskCompletionSource<Time?> tcs))
		{
			tcs.SetResult(elapsed);
			ss.AwaitingStandalonePingReturns.Remove(sentTime);
		}
	}

	/// <summary>
	/// Checks each session to see if it's been too long since a response was received.
	/// </summary>
	private void ProcessUnresponsiveSessions()
	{
		using TempList<(SessionID, SessionState, NotRespondingCause, byte?)> unresponsiveSessions = TempList<(SessionID, SessionState, NotRespondingCause, byte?)>.Alloc();
		foreach (var (sid, ss) in _sessions)
		{
			bool unresponsive = false;
			NotRespondingCause cause = NotRespondingCause.None;
			byte? stream = null;
			foreach (var (index, sss) in ss.Streams)
			{
				if (sss.IncomingUnprocessedQueue.Count > 0 && sss.IncomingUnprocessedQueue.First().Value.TimeEnqueued < ClockTime - SESSION_TIMEOUT)
				{
					unresponsive = true;
					cause = NotRespondingCause.WaitingForEarlierMessage;
					stream = index;
				}
			}
			foreach (Time time in ss.AwaitingStandalonePingReturns.Keys)
			{
				if (time < ClockTime - SESSION_TIMEOUT)
				{
					unresponsive = true;
					cause = NotRespondingCause.WaitingForPingReturn;
				}
			}
			LinkedListNode<QueuedMessage> node = ss.OutgoingQueue.First;
			if (node != null && node.Value.TimeEnqueued < ClockTime - SESSION_TIMEOUT)
			{
				unresponsive = true;
				cause = NotRespondingCause.WaitingForAck;
				stream = node.Value.StreamIndex;
			}
			if (Mathx.Max(ss.LastSentTime, ss.LastReceivedTime) < ClockTime - SESSION_TIMEOUT)
			{
				unresponsive = true;
				cause = NotRespondingCause.NoActivity;
			}
			if (unresponsive)
			{
				unresponsiveSessions.Add((sid, ss, cause, stream));
			}
		}
		foreach (var (sid2, ss2, cause2, stream2) in unresponsiveSessions)
		{
			ProcessUnresponsiveSession(sid2, ss2, cause2, stream2);
		}
	}

	/// <summary>
	/// Processes the specified session that has been determined to be unresponsive.
	/// </summary>
	private void ProcessUnresponsiveSession(SessionID sid, SessionState ss, NotRespondingCause notRespondingCause, byte? stream)
	{
		if (ss.Connection != null)
		{
			Logger.Log($"Lost connection to {ss.Connection.TargetID}:");
			Logger.Log($"\tCause: {notRespondingCause}");
			if (stream.HasValue)
			{
				Logger.Log($"\tStream: {stream}");
			}
			Logger.Log($"\tLast Sent Time: {ClockTime - ss.LastSentTime} ago");
			Logger.Log($"\tLast Received Time: {ClockTime - ss.LastReceivedTime} ago");
			Logger.Log("\tLast Ack Received: " + FormatTimeAgo(ss.LastAckReceivedTime));
			if (ss.OutgoingQueue.Count > 0)
			{
				Logger.Log($"\tOldest Outgoing: {ClockTime - ss.OutgoingQueue.First.Value.TimeEnqueued} ago ({ss.OutgoingQueue.First.Value.Type})");
			}
			Logger.Log($"\tOutgoing Queue: {ss.OutgoingQueue.Count} messages");
			Logger.Log($"\tSend Failures: {ss.SendFailures} (last {FormatTimeAgo(ss.LastSendFailureTime)})");
			Logger.Log($"\tSend Budget Remaining: {_sendBytesRemaining} bytes (max rate {MaxSendRate} bytes/sec)");
			Logger.Log($"\tLatency: {ss.Connection.Latency} (min {ss.Connection.MinLatency}, resend delay {GetResendDelay(ss)})");
			Logger.Log($"\tLast Ping Sent: {FormatTimeAgo(ss.Connection.LastPingSentTime)} (return received: {ss.Connection.HasReceivedPingReturn})");
			Logger.Log($"\tAvg Packet Loss: {ss.Connection.AverageUnreliableMessageLossRate}");
			Logger.Log($"\tCur Packet Loss: {ss.Connection.CurrentUnreliableMessageLossRate}");
			Logger.Log($"\tAvg Send Rate: {ss.Connection.AverageBytesSentPerSecond}");
			Logger.Log($"\tCur Send Rate: {ss.Connection.CurrentBytesSentPerSecond}");
			Logger.Log($"\tAvg Receive Rate: {ss.Connection.AverageBytesReceivedPerSecond}");
			Logger.Log($"\tCur Receive Rate: {ss.Connection.CurrentBytesReceivedPerSecond}");
			LogStreamDiagnostics(ss);
			string transportText = _socket?.GetDiagnosticText(ss.EndPoint);
			if (transportText != null)
			{
				Logger.Log("\tTransport layer status at disconnection:");
				string[] array = transportText.Split('\n');
				foreach (string line in array)
				{
					Logger.Log("\t\t" + line.TrimEnd('\r'));
				}
			}
		}
		foreach (SessionStreamState sss in ss.Streams.Values)
		{
			foreach (QueuedMessage qm in sss.IncomingUnprocessedQueue.Values)
			{
				qm.Release();
			}
			sss.IncomingUnprocessedQueue.Clear();
		}
		ss.Streams.Clear();
		foreach (QueuedMessage qm2 in ss.OutgoingQueue)
		{
			qm2.Release();
		}
		ss.OutgoingQueue.Clear();
		_sessions.Remove(sid);
		if (sid.ID != 0L)
		{
			_deadSessions.Add(sid, ClockTime);
		}
		PendingConnection pc;
		if (ss.Connection != null)
		{
			ss.Connection.OnClosed(null, DisconnectionCause.NotResponding, notRespondingCause, ss);
		}
		else if (_pendingConnections.TryFind((PendingConnection pendingConnection) => pendingConnection.SessionID == sid, out pc))
		{
			_pendingConnections.Remove(pc);
			ConnectionRequestTimedOut?.Invoke(this, new EndPointEventArgs(pc.EndPoint));
			pc.CompletionSource.SetResult(ConnectionResult.CreateTimedOut());
		}
		foreach (TaskCompletionSource<Time?> tcs in ss.AwaitingStandalonePingReturns.Values)
		{
			tcs.SetResult(null);
		}
		ss.AwaitingStandalonePingReturns.Clear();
	}

	/// <summary>
	/// Logs per-stream diagnostics for the specified session: unacked outgoing messages, pending incoming messages, and ack timing.
	/// </summary>
	private void LogStreamDiagnostics(SessionState ss)
	{
		using TempDictionary<byte, (int, Time)> outgoingCounts = TempDictionary<byte, (int, Time)>.Alloc();
		foreach (QueuedMessage qm in ss.OutgoingQueue)
		{
			if (outgoingCounts.TryGetValue(qm.StreamIndex, out var existing))
			{
				outgoingCounts[qm.StreamIndex] = (existing.Item1 + 1, Mathx.Min(existing.Item2, qm.TimeEnqueued));
			}
			else
			{
				outgoingCounts[qm.StreamIndex] = (1, qm.TimeEnqueued);
			}
		}
		using TempList<byte> streamIndices = TempList<byte>.Alloc();
		streamIndices.AddRange(ss.Streams.Keys);
		foreach (byte index in outgoingCounts.Keys)
		{
			if (!streamIndices.Contains(index))
			{
				streamIndices.Add(index);
			}
		}
		streamIndices.Sort();
		foreach (byte index2 in streamIndices)
		{
			StringBuilder sb;
			using (TempStringBuilder.Alloc(out sb))
			{
				StringBuilder stringBuilder = sb;
				StringBuilder stringBuilder2 = stringBuilder;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(10, 1, stringBuilder);
				handler.AppendLiteral("\tStream ");
				handler.AppendFormatted(index2);
				handler.AppendLiteral(": ");
				stringBuilder2.Append(ref handler);
				if (outgoingCounts.TryGetValue(index2, out var outgoing))
				{
					stringBuilder = sb;
					StringBuilder stringBuilder3 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(24, 2, stringBuilder);
					handler.AppendLiteral("Unacked=");
					handler.AppendFormatted(outgoing.Item1);
					handler.AppendLiteral(" (oldest ");
					handler.AppendFormatted(ClockTime - outgoing.Item2);
					handler.AppendLiteral(" ago), ");
					stringBuilder3.Append(ref handler);
				}
				else
				{
					sb.Append("Unacked=0, ");
				}
				if (ss.Streams.TryGetValue(index2, out SessionStreamState sss))
				{
					stringBuilder = sb;
					StringBuilder stringBuilder4 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(10, 1, stringBuilder);
					handler.AppendLiteral("LastAck=");
					handler.AppendFormatted(FormatTimeAgo(sss.LastAckReceivedTime));
					handler.AppendLiteral(", ");
					stringBuilder4.Append(ref handler);
					stringBuilder = sb;
					StringBuilder stringBuilder5 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(22, 1, stringBuilder);
					handler.AppendLiteral("PendingOutgoingAcks=");
					handler.AppendFormatted(sss.OutgoingAcks.Count);
					handler.AppendLiteral(", ");
					stringBuilder5.Append(ref handler);
					stringBuilder = sb;
					StringBuilder stringBuilder6 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(20, 1, stringBuilder);
					handler.AppendLiteral("IncomingUnprocessed=");
					handler.AppendFormatted(sss.IncomingUnprocessedQueue.Count);
					stringBuilder6.Append(ref handler);
					if (sss.IncomingUnprocessedQueue.Count > 0)
					{
						QueuedMessage first = sss.IncomingUnprocessedQueue.First().Value;
						stringBuilder = sb;
						StringBuilder stringBuilder7 = stringBuilder;
						handler = new StringBuilder.AppendInterpolatedStringHandler(48, 4, stringBuilder);
						handler.AppendLiteral(" (oldest ");
						handler.AppendFormatted(ClockTime - first.TimeEnqueued);
						handler.AppendLiteral(" ago, ID ");
						handler.AppendFormatted(first.ID);
						handler.AppendLiteral(", waiting for ");
						handler.AppendFormatted(first.PrevReliableID);
						handler.AppendLiteral(", last ordered ");
						handler.AppendFormatted(sss.LastReceivedOrderedID);
						handler.AppendLiteral(")");
						stringBuilder7.Append(ref handler);
					}
					stringBuilder = sb;
					StringBuilder stringBuilder8 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(24, 1, stringBuilder);
					handler.AppendLiteral(", IncomingHalfProcessed=");
					handler.AppendFormatted(sss.IncomingHalfProcessedQueue.Count);
					stringBuilder8.Append(ref handler);
				}
				Logger.Log(sb.ToString());
			}
		}
	}

	/// <summary>
	/// Formats the specified past time as an "ago" string, or "never" if the time was never set.
	/// </summary>
	private string FormatTimeAgo(Time time)
	{
		if (!(time == Time.MinValue))
		{
			return $"{ClockTime - time} ago";
		}
		return "never";
	}

	/// <summary>
	/// Forgets any dead sessions so that we don't slowly leak memory.
	/// </summary>
	private void ForgetDeadSessions()
	{
		using TempList<SessionID> toForget = TempList<SessionID>.Alloc();
		foreach (var (sid, time2) in _deadSessions)
		{
			if (ClockTime > time2 + DEAD_SESSION_TIMEOUT)
			{
				toForget.Add(sid);
			}
		}
		foreach (SessionID sid2 in toForget)
		{
			_deadSessions.Remove(sid2);
		}
	}

	/// <summary>
	/// Returns the SessionState for the specified session ID.
	/// </summary>
	private SessionState GetAndUpdateSessionState(SessionID sid, EndPoint endPoint)
	{
		if (_sessions.TryGetValue(sid, out SessionState ss))
		{
			ss.EndPoint = endPoint;
			return ss;
		}
		ss = new SessionState(endPoint, ClockTime);
		_sessions.Add(sid, ss);
		return ss;
	}

	/// <summary>
	/// Enqueues a message to be sent to the destination of the specified session.
	/// </summary>
	private void EnqueueMessage(MessageType type, MessageData? data, SessionState ss, byte streamIndex, byte queuePriority, bool isBroadcast = false)
	{
		if (data == null)
		{
			data = MessageData.Alloc();
		}
		else
		{
			data.Retain();
		}
		int maxMessageLength = GetMaxMessageLength(isBroadcast);
		if (data.Length > maxMessageLength)
		{
			SplitAndEnqueueMessage(type, data, ss, streamIndex, queuePriority, maxMessageLength);
			return;
		}
		SessionStreamState sss = ss.GetStreamState(streamIndex);
		MsgID id = sss.NextOutgoingMessageID++;
		QueuedMessage qm = QueuedMessage.Alloc(id, streamIndex, type, data, ClockTime, sss.LastSentReliableID, Time.Zero, queuePriority);
		LinkedListNode<QueuedMessage> addAfter = _GetAddAfter();
		if (addAfter != null)
		{
			ss.OutgoingQueue.AddAfter(addAfter, qm);
		}
		else
		{
			ss.OutgoingQueue.AddFirst(qm);
		}
		if (IsTypeReliable(type))
		{
			sss.LastSentReliableID = id;
		}
		else if (id - sss.LastSentReliableID > 1073741824)
		{
			sss.LastSentReliableID = id - 1073741824;
		}
		data.Release();
		LinkedListNode<QueuedMessage>? _GetAddAfter()
		{
			for (LinkedListNode<QueuedMessage> lln = ss.OutgoingQueue.Last; lln != null; lln = lln.Previous)
			{
				if (queuePriority <= lln.Value.QueuePriority)
				{
					return lln;
				}
			}
			return null;
		}
	}

	/// <summary>
	/// Splits a message into multiple messages and enqueues each.
	/// </summary>
	private void SplitAndEnqueueMessage(MessageType type, MessageData data, SessionState ss, byte streamIndex, byte queuePriority, int maxLength)
	{
		MemoryStream stream = data.GetStream(resetPosition: false);
		int length = (int)stream.Length;
		if (length <= maxLength)
		{
			EnqueueMessage(type, data, ss, streamIndex, queuePriority);
			return;
		}
		int l = length;
		int count = 0;
		while (l > 0)
		{
			l = ((count != 0) ? (l - maxLength) : (l - (maxLength - 5)));
			count++;
		}
		int startIndex = 0;
		for (int i = 0; i < count; i++)
		{
			if (i == 0)
			{
				MessageData newData = MessageData.Alloc();
				BinaryWriter writer = newData.GetWriter();
				writer.Write(count);
				writer.Write((byte)type);
				int bytesToSend = Mathx.Min(length, maxLength - 5);
				writer.Write(stream.GetBuffer(), startIndex, bytesToSend);
				startIndex += bytesToSend;
				length -= bytesToSend;
				MessageType subType;
				if (IsTypeReliable(type))
				{
					subType = MessageType.ReliableSplitMessageHeader;
				}
				else
				{
					subType = ((!IsTypeUnordered(type)) ? MessageType.UnreliableSplitMessageHeader : MessageType.UnreliableUnorderedSplitMessageHeader);
				}
				EnqueueMessage(subType, newData, ss, streamIndex, queuePriority);
				newData.Release();
			}
			else
			{
				int bytesToSend2 = Mathx.Min(length, maxLength);
				MessageData newData2 = MessageData.Alloc();
				newData2.GetStream().Write(stream.GetBuffer(), startIndex, bytesToSend2);
				MessageType subType2;
				if (IsTypeReliable(type))
				{
					subType2 = MessageType.ReliableSplitMessageFragment;
				}
				else
				{
					subType2 = ((!IsTypeUnordered(type)) ? MessageType.UnreliableSplitMessageFragment : MessageType.UnreliableUnorderedSplitMessageFragment);
				}
				EnqueueMessage(subType2, newData2, ss, streamIndex, queuePriority);
				newData2.Release();
				startIndex += bytesToSend2;
				length -= bytesToSend2;
			}
		}
	}

	/// <summary>
	/// Combines and enqueues all outgoing acks.
	/// </summary>
	private void EnqueueOutgoingAcks()
	{
		foreach (SessionState ss in _sessions.Values)
		{
			ss.GetStreamState(byte.MaxValue);
			InternalRemoteConnection connection = ss.Connection;
			Time timeout = ((connection != null && !Time.IsNaN(connection.Latency)) ? ((Time)Mathx.Min((float)connection.Latency * 2f, SESSION_TIMEOUT)) : SESSION_TIMEOUT);
			foreach (var (streamIndex, sss) in ss.Streams)
			{
				EnqueueOutgoingAcks(ss, sss, streamIndex, timeout);
			}
		}
	}

	/// <summary>
	/// Combines and enqueues all outgoing acks for the specified session.
	/// </summary>
	private void EnqueueOutgoingAcks(SessionState ss, SessionStreamState sss, byte streamIndex, Time timeout)
	{
		TempList<MsgID> toRemove = null;
		Time curTime = ClockTime;
		MsgID startID = default;
		int totalIDs = 0;
		foreach (var (id, time2) in sss.OutgoingAcks)
		{
			if ((totalIDs == 0 || id != startID + totalIDs) && time2 + timeout < curTime && time2 <= _lastSendTime)
			{
				if (toRemove == null)
				{
					toRemove = TempList<MsgID>.Alloc();
				}
				toRemove.Add(id);
			}
			else if (totalIDs == 0)
			{
				startID = id;
				totalIDs = 1;
			}
			else if (totalIDs <= 65535 && id == startID + totalIDs)
			{
				totalIDs++;
			}
			else
			{
				EnqueueAck(startID, (ushort)(totalIDs - 1), streamIndex, ss);
				startID = id;
				totalIDs = 1;
			}
		}
		if (totalIDs > 0)
		{
			EnqueueAck(startID, (ushort)(totalIDs - 1), streamIndex, ss);
		}
		if (toRemove == null)
		{
			return;
		}
		foreach (MsgID id2 in toRemove)
		{
			sss.OutgoingAcks.Remove(id2);
		}
		toRemove.Dispose();
	}

	/// <summary>
	/// Enqueues an acknowledgment for the specified message.
	/// </summary>
	private void EnqueueAck(MsgID firstID, ushort additionalIDs, byte streamIndex, SessionState ss)
	{
		MessageData data = MessageData.Alloc();
		BinaryWriter writer = data.GetWriter();
		firstID.WriteTo(writer);
		writer.Write(additionalIDs);
		writer.Write(streamIndex);
		EnqueueMessage(MessageType.Ack, data, ss, byte.MaxValue, 2);
		data.Release();
	}

	/// <summary>
	/// Enqueues ping messages for all open connections that have not sent pings in a while.
	/// </summary>
	private void EnqueuePings()
	{
		foreach (InternalRemoteConnection rc in _connections.Values)
		{
			if (rc.HasReceivedPingReturn && ClockTime >= rc.LastPingSentTime + PING_INTERVAL)
			{
				EnqueuePing(rc.SessionState);
				rc.LastPingSentTime = ClockTime;
				rc.HasReceivedPingReturn = false;
			}
		}
	}

	/// <summary>
	/// Enqueues a ping message for the specified session.
	/// </summary>
	/// <returns>The time at which the ping was sent.</returns>
	private Time EnqueuePing(SessionState ss)
	{
		MessageData data = MessageData.Alloc();
		BinaryWriter writer = data.GetWriter();
		writer.Write((double)ClockTime);
		EnqueueMessage(MessageType.Ping, data, ss, 254, 1);
		data.Release();
		return ClockTime;
	}

	/// <summary>
	/// Enqueues a ping return message with the specified original send time for the specified session.
	/// </summary>
	private void EnqueuePingReturn(Time time, SessionState ss)
	{
		MessageData data = MessageData.Alloc();
		BinaryWriter writer = data.GetWriter();
		writer.Write((double)time);
		EnqueueMessage(MessageType.PingReturn, data, ss, 254, 1);
		data.Release();
	}

	/// <summary>
	/// Sends messages packets for each session.
	/// </summary>
	private void SendPackets()
	{
		using TempList<KeyValuePair<SessionID, SessionState>> sessions = TempList<KeyValuePair<SessionID, SessionState>>.Alloc(_sessions);
		_rand.RandomizeOrder(sessions);
		foreach (var (sid, ss) in sessions)
		{
			for (LinkedListNode<QueuedMessage> firstMessage = GetSendableMessage(ss.OutgoingQueue.First); firstMessage != null; firstMessage = SendPacket(sid, ss, firstMessage))
			{
			}
		}
	}

	/// <summary>
	/// Sends a packet containing 0 or more messages to the specified destination.
	/// </summary>
	/// <returns>The next unsent message.</returns>
	private LinkedListNode<QueuedMessage>? SendPacket(SessionID sid, SessionState ss, LinkedListNode<QueuedMessage>? firstMessage)
	{
		MessageData data = MessageData.Alloc();
		MemoryStream stream = data.GetStream();
		BinaryWriter writer = data.GetWriter(resetPosition: false);
		int bytesRemaining = _socket.MaxPacketSize - 14;
		if (sid.ID == 0L)
		{
			bytesRemaining -= 8;
		}
		ushort messageCount = 0;
		LinkedListNode<QueuedMessage> prevLln = null;
		for (LinkedListNode<QueuedMessage> node = firstMessage; node != null; node = GetSendableMessage(node.Next))
		{
			int messageLength = node.Value.Data.Length + GetOverheadForMessage(node.Value, prevLln?.Value);
			if (messageLength > bytesRemaining)
			{
				break;
			}
			messageCount++;
			bytesRemaining -= messageLength;
			prevLln = node;
		}
		writer.Write(0u);
		long posAfterCrc = stream.Position;
		writer.Write(sid.ID);
		if (sid.ID == 0L)
		{
			writer.Write(UniqueID);
		}
		writer.Write(messageCount);
		MsgID lastMessageID = default;
		byte lastStreamIndex = 0;
		MsgID lastPrevReliableID = default;
		using TempList<QueuedMessage> sentReliableMessages = TempList<QueuedMessage>.Alloc();
		int i = 0;
		LinkedListNode<QueuedMessage> lln = firstMessage;
		for (; i < messageCount; i++)
		{
			if (lln == null)
			{
				break;
			}
			QueuedMessage qm = lln.Value;
			MemoryStream qmDataStream = qm.Data.GetStream();
			bool isConsecutiveID = i > 0 && qm.ID == lastMessageID + 1 && qm.StreamIndex == lastStreamIndex;
			bool isSamePrevReliableID = i > 0 && qm.PrevReliableID == lastPrevReliableID && qm.StreamIndex == lastStreamIndex;
			bool isPrevMessagePrevReliable = i > 0 && qm.PrevReliableID == lastMessageID && qm.StreamIndex == lastStreamIndex;
			byte flagsAndType = (byte)qm.Type;
			if (isConsecutiveID)
			{
				flagsAndType |= 0x80;
			}
			if (isSamePrevReliableID)
			{
				flagsAndType |= 0x40;
			}
			if (isPrevMessagePrevReliable)
			{
				flagsAndType |= 0x20;
			}
			writer.Write(flagsAndType);
			if (!isConsecutiveID)
			{
				qm.ID.WriteTo(writer);
				writer.Write(qm.StreamIndex);
			}
			if (!isSamePrevReliableID && !isPrevMessagePrevReliable)
			{
				qm.PrevReliableID.WriteTo(writer);
			}
			writer.WriteVariableLength((uint)qmDataStream.Length);
			writer.Write(qmDataStream.GetBuffer(), 0, (int)qmDataStream.Length);
			lastMessageID = qm.ID;
			lastStreamIndex = qm.StreamIndex;
			lastPrevReliableID = qm.PrevReliableID;
			if (!IsTypeReliable(qm.Type))
			{
				LinkedListNode<QueuedMessage> oldLln = lln;
				lln = GetSendableMessage(lln.Next);
				ss.OutgoingQueue.Remove(oldLln);
				oldLln.Value.Release();
			}
			else
			{
				sentReliableMessages.Add(lln.Value);
				lln = GetSendableMessage(lln.Next);
			}
		}
		_crc.Initialize();
		uint crc = _crc.ComputeCrc(stream.GetBuffer(), (int)posAfterCrc, (int)(stream.Length - posAfterCrc));
		int crcWithAppID = (int)(crc ^ (uint)ApplicationID ^ 0x134D7C8);
		stream.Position = 0L;
		writer.Write(crcWithAppID);
		ss.BytesSentThisSecond += (int)stream.Length;
		ss.TotalBytesSent += (int)stream.Length;
		ss.LastSentTime = ClockTime;
		bool sent = SendRawPacket(data, ss.EndPoint);
		data.Release();
		if (sent)
		{
			Time dontSendUntil = ClockTime + GetResendDelay(ss);
			for (int j = 0; j < sentReliableMessages.Count; j++)
			{
				sentReliableMessages[j].DontSendUntil = dontSendUntil;
			}
			return lln;
		}
		for (lln = firstMessage; lln != null; lln = lln.Next)
		{
			lln.Value.TimeEnqueued = ClockTime;
		}
		ss.SendFailures++;
		ss.LastSendFailureTime = ClockTime;
		return null;
	}

	/// <summary>
	/// Returns the first sendable message in the chain of messages started with the specified node.
	/// </summary>
	private LinkedListNode<QueuedMessage>? GetSendableMessage(LinkedListNode<QueuedMessage>? lln)
	{
		while (lln != null && lln.Value.DontSendUntil > ClockTime)
		{
			lln = lln.Next;
		}
		return lln;
	}

	/// <summary>
	/// Returns the overhead for the specified QueuedMessage.
	/// </summary>
	private static int GetOverheadForMessage(QueuedMessage qm, QueuedMessage? prevQM)
	{
		int size = 1;
		if (prevQM == null || qm.ID != prevQM.ID + 1 || qm.StreamIndex != prevQM.StreamIndex)
		{
			size += 5;
		}
		if (prevQM == null || (qm.PrevReliableID != prevQM.PrevReliableID && qm.PrevReliableID != prevQM.ID) || qm.StreamIndex != prevQM.StreamIndex)
		{
			size += 4;
		}
		return size + ((uint)qm.Data.Length).GetVariableLengthBytes();
	}

	/// <summary>
	/// Sends a packet without the standard packet header.
	/// </summary>
	/// <returns>True if the packet was successfully sent.</returns>
	private bool SendRawPacket(MessageData data, EndPoint dest)
	{
		if (_sendBytesRemaining < 0)
		{
			return false;
		}
		MemoryStream stream = data.GetStream();
		int length = (int)stream.Length;
		int totalLength = length + 28;
		_bytesSentThisSecond += totalLength;
		_sendBytesRemaining -= totalLength;
		TotalBytesSent += totalLength;
		try
		{
			return _socket.SendPacket(data, dest);
		}
		catch
		{
			return false;
		}
	}

	/// <summary>
	/// Returns whether the specified message type is reliable.
	/// </summary>
	private static bool IsTypeReliable(MessageType type)
	{
		switch (type)
		{
		case MessageType.ConnectionRequest:
		case MessageType.ConnectionAccept:
		case MessageType.ConnectionDeny:
		case MessageType.ConnectionClose:
		case MessageType.ReliableUserMessage:
		case MessageType.ReliableSplitMessageHeader:
		case MessageType.ReliableSplitMessageFragment:
		case MessageType.Ping:
		case MessageType.PingReturn:
			return true;
		default:
			return false;
		}
	}

	/// <summary>
	/// Returns whether the specified message type is unordered.
	/// </summary>
	private static bool IsTypeUnordered(MessageType type)
	{
		if (type == MessageType.UnreliableUnorderedUserMessage || type - 11 <= MessageType.ConnectionDeny)
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns the TransmitMode that was used to send the specified type of message.
	/// </summary>
	private static TransmitMode GetTransmitMode(MessageType type)
	{
		if (IsTypeReliable(type))
		{
			return TransmitMode.Reliable;
		}
		if (IsTypeUnordered(type))
		{
			return TransmitMode.UnreliableUnordered;
		}
		return TransmitMode.Unreliable;
	}

	/// <summary>
	/// Gets the maximum size of a message sent to the specified socket.
	/// </summary>
	private int GetMaxMessageLength(bool isBroadcast)
	{
		int ret = _socket.MaxPacketSize - 14 - 12;
		if (isBroadcast)
		{
			ret -= 8;
		}
		return ret;
	}

	/// <summary>
	/// Returns the resend delay for the specified session.
	/// </summary>
	private Time GetResendDelay(SessionState ss)
	{
		Time latency = ss.Connection?.MinLatency ?? Time.NaN;
		if (!Time.IsNaN(latency))
		{
			return Mathx.Clamp((double)latency * (double)ResendDelayLatencyFraction, ResendDelayMin, ResendDelayMax);
		}
		return ResendDelayMax;
	}
}
