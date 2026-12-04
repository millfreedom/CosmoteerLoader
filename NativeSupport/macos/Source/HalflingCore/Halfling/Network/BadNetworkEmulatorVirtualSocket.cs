using System;
using System.Net;
using System.Threading;
using Halfling.Collections;
using Halfling.Random;
using Halfling.Timing;

namespace Halfling.Network;

/// <summary>
/// Wraps an IVirtualSocket to emulate poor network conditions.
/// </summary>
public class BadNetworkEmulatorVirtualSocket : IVirtualSocket
{
	/// <summary>
	/// Stores a single queued message along with its time and end-point.
	/// </summary>
	private readonly struct QueuedMessage(MessageData data, Time time, EndPoint endPoint) : IComparable<QueuedMessage>
	{
		public readonly MessageData Data = data;

		public readonly Time Time = time;

		public readonly EndPoint EndPoint = endPoint;

		public int CompareTo(QueuedMessage other)
		{
			return Time.CompareTo(other.Time);
		}
	}

	private readonly RealTimeClock _clock = new RealTimeClock();

	private readonly FastRand _rand = new FastRand();

	private readonly IVirtualSocket _socket;

	private readonly bool _ownsSocket;

	private bool _closed;

	private readonly MinQueue<QueuedMessage> _receiveQueue = new MinQueue<QueuedMessage>();

	private readonly MinQueue<QueuedMessage> _sendQueue = new MinQueue<QueuedMessage>();

	/// <summary>
	/// Gets or sets the chance (as a number between 0 and 1) that a sent packet will be dropped.
	/// </summary>
	public float SentPacketLoss
	{
		get;
		set
		{
			if (value < 0f || value > 1f)
			{
				throw new ArgumentOutOfRangeException("value");
			}
			field = value;
		}
	}

	/// <summary>
	/// Gets or sets the chance (as a number between 0 and 1) that a received packet will be dropped.
	/// </summary>
	public float ReceivedPacketLoss
	{
		get;
		set
		{
			if (value < 0f || value > 1f)
			{
				throw new ArgumentOutOfRangeException("value");
			}
			field = value;
		}
	}

	/// <summary>
	/// Gets or sets a random delay that will be added to every sent packet.
	/// </summary>
	public Range<Time> SentPacketDelay
	{
		get;
		set
		{
			if (value.Min < 0f || value.Max < 0f || value.Min > value.Max)
			{
				throw new ArgumentOutOfRangeException("value");
			}
			field = value;
		}
	}

	/// <summary>
	/// Gets or sets a random delay that will be added to every received packet.
	/// </summary>
	public Range<Time> ReceivedPacketDelay
	{
		get;
		set
		{
			if (value.Min < 0f || value.Max < 0f || value.Min > value.Max)
			{
				throw new ArgumentOutOfRangeException("value");
			}
			field = value;
		}
	}

	/// <summary>
	/// Gets or sets the chance (as a number between 0 and 1) that the data in a sent packet will be slightly randomly "corrupted".
	/// </summary>
	public float SentPacketCorruption
	{
		get;
		set
		{
			if (value < 0f || value > 1f)
			{
				throw new ArgumentOutOfRangeException("value");
			}
			field = value;
		}
	}

	/// <summary>
	/// Gets or sets the chance (as a number between 0 and 1) that the data in a received packet will be slightly randomly "corrupted".
	/// </summary>
	public float ReceivedPacketCorruption
	{
		get;
		set
		{
			if (value < 0f || value > 1f)
			{
				throw new ArgumentOutOfRangeException("value");
			}
			field = value;
		}
	}

	/// <summary>
	/// Gets or sets the chance (as a number between 0 and 1) that a sent packet will be duplicated.
	/// Every duplicated packet has the same chance of again being duplicated.
	/// </summary>
	public float SentPacketDuplication
	{
		get;
		set
		{
			if (value < 0f || value > 1f)
			{
				throw new ArgumentOutOfRangeException("value");
			}
			field = value;
		}
	}

	/// <summary>
	/// Gets or sets the chance (as a number between 0 and 1) that a received packet will be duplicated.
	/// Every duplicated packet has the same chance of again being duplicated.
	/// </summary>
	public float ReceivedPacketDuplication
	{
		get;
		set
		{
			if (value < 0f || value > 1f)
			{
				throw new ArgumentOutOfRangeException("value");
			}
			field = value;
		}
	}

	/// <summary>
	/// Gets the maximum size of a packet that can be sent.
	/// </summary>
	public int MaxPacketSize => _socket.MaxPacketSize;

	/// <summary>
	/// Gets the EndPoint to which messages should be sent for broadcasting, or null if broadcasting isn't supported.
	/// </summary>
	public EndPoint? BroadcastEndPoint => _socket.BroadcastEndPoint;

	/// <summary>
	/// Invoked when a packet is received.
	/// May be called on any thread.
	/// </summary>
	public event PacketReceiveHandler? PacketReceivedAsync;

	/// <summary>
	/// Creates a new BadNetworkEmulatorVirtualSocket that wraps the specified IVirtualSocket.
	/// </summary>
	/// <param name="ownsSocket">If true, calling Close() will close the passed IVirtualSocket.</param>
	public BadNetworkEmulatorVirtualSocket(IVirtualSocket socket, bool ownsSocket = true)
	{
		if (socket == null)
		{
			throw new ArgumentNullException("socket");
		}
		_socket = socket;
		_ownsSocket = ownsSocket;
		Thread thread = new Thread(QueueProcessThread);
		thread.Name = "Bad Network Emulator";
		thread.Start();
		socket.PacketReceivedAsync += OnPacketReceivedAsync;
	}

	/// <summary>
	/// Closes this virtual socket.
	/// </summary>
	public void Close()
	{
		if (_closed)
		{
			throw new ObjectDisposedException("BadNetworkEmulatorVirtualSocket");
		}
		_closed = true;
		_socket.PacketReceivedAsync -= OnPacketReceivedAsync;
		if (_ownsSocket)
		{
			_socket.Close();
		}
	}

	/// <summary>
	/// Returns diagnostic text from the wrapped socket.
	/// </summary>
	public string? GetDiagnosticText(EndPoint destination)
	{
		return _socket.GetDiagnosticText(destination);
	}

	/// <summary>
	/// Sends a packet to the specified destination.
	/// </summary>
	public bool SendPacket(MessageData data, EndPoint destination)
	{
		if (data == null)
		{
			throw new ArgumentNullException("data");
		}
		if (destination == null)
		{
			throw new ArgumentNullException("destination");
		}
		if (_closed)
		{
			throw new ObjectDisposedException("BadNetworkEmulatorVirtualSocket");
		}
		if (SentPacketLoss > 0f && _rand.Single() <= SentPacketLoss)
		{
			return true;
		}
		MessageData corruptedData = null;
		if (SentPacketCorruption > 0f && _rand.Single() <= SentPacketCorruption)
		{
			corruptedData = MessageData.Alloc(data);
			byte[] buf = corruptedData.GetStream().GetBuffer();
			buf[_rand.Int32(0, buf.Length - 1)] = _rand.UInt8();
			data = corruptedData;
		}
		Time delay = ((!(SentPacketDelay.Min != 0f) && !(SentPacketDelay.Max != 0f)) ? Time.Zero : _rand.Time(SentPacketDelay));
		do
		{
			if (delay > Time.Zero)
			{
				data.Retain();
				lock (_sendQueue)
				{
					_sendQueue.Enqueue(new QueuedMessage(data, _clock.Time + delay, destination));
				}
			}
			else if (!_socket.SendPacket(data, destination))
			{
				lock (_sendQueue)
				{
					_sendQueue.Enqueue(new QueuedMessage(data, _clock.Time, destination));
				}
			}
		}
		while (SentPacketDuplication > 0f && _rand.Single() <= SentPacketDuplication);
		corruptedData?.Release();
		return true;
	}

	/// <summary>
	/// Continuously processes the message queues.
	/// </summary>
	private void QueueProcessThread()
	{
		while (!_closed)
		{
			_clock.AdvanceRealTime();
			QueuedMessage qm;
			while (TryDequeue(_sendQueue, out qm))
			{
				if (!_socket.SendPacket(qm.Data, qm.EndPoint))
				{
					lock (_sendQueue)
					{
						_sendQueue.Enqueue(qm);
					}
					break;
				}
				qm.Data.Release();
			}
			QueuedMessage qm2;
			while (TryDequeue(_receiveQueue, out qm2))
			{
				PacketReceivedAsync?.Invoke(qm2.Data, qm2.EndPoint);
				qm2.Data.Release();
			}
			Thread.Sleep(1);
		}
	}

	/// <summary>
	/// Attempts to dequeue a message from the specified queue.
	/// </summary>
	private bool TryDequeue(MinQueue<QueuedMessage> queue, out QueuedMessage qm)
	{
		lock (queue)
		{
			if (queue.Count > 0 && queue.Peek().Time <= _clock.Time)
			{
				qm = queue.Dequeue();
				return true;
			}
			qm = default;
			return false;
		}
	}

	/// <summary>
	/// Called when a packet is received from the underlying socket.
	/// </summary>
	private void OnPacketReceivedAsync(MessageData data, EndPoint sender)
	{
		if (_closed || (ReceivedPacketLoss > 0f && _rand.Single() <= ReceivedPacketLoss))
		{
			return;
		}
		MessageData corruptedData = null;
		if (ReceivedPacketCorruption > 0f && _rand.Single() <= ReceivedPacketCorruption)
		{
			corruptedData = MessageData.Alloc(data);
			byte[] buf = corruptedData.GetStream().GetBuffer();
			buf[_rand.Int32(0, buf.Length - 1)] = _rand.UInt8();
			data = corruptedData;
		}
		Time delay = ((!(ReceivedPacketDelay.Min != 0f) && !(ReceivedPacketDelay.Max != 0f)) ? Time.Zero : _rand.Time(ReceivedPacketDelay));
		do
		{
			if (delay > Time.Zero)
			{
				data.Retain();
				lock (_receiveQueue)
				{
					_receiveQueue.Enqueue(new QueuedMessage(data, _clock.Time + delay, sender));
				}
			}
			else
			{
				PacketReceivedAsync?.Invoke(data, sender);
			}
		}
		while (ReceivedPacketDuplication > 0f && _rand.Single() <= ReceivedPacketDuplication);
		corruptedData?.Release();
	}
}
