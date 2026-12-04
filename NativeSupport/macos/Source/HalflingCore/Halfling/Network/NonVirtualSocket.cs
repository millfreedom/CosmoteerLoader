using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;

namespace Halfling.Network;

/// <summary>
/// Implements IVirtualSocket by wrapping existing non-virtual sockets.
/// </summary>
public class NonVirtualSocket : IVirtualSocket, IDisposable
{
	private readonly UdpClient? _udpV4;

	private readonly UdpClient? _udpV6;

	private readonly bool _ownsSockets;

	private readonly ConcurrentStack<SocketAsyncEventArgs> _socketAsyncEventArgsPool = new ConcurrentStack<SocketAsyncEventArgs>();

	private volatile bool _closed;

	/// <summary>
	/// Gets the maximum size of a packet that can be sent.
	/// </summary>
	public int MaxPacketSize => 1200;

	/// <summary>
	/// Gets the EndPoint to which messages should be sent for broadcasting, or null if broadcasting isn't supported.
	/// </summary>
	public EndPoint? BroadcastEndPoint
	{
		get
		{
			if (_udpV4 == null)
			{
				return null;
			}
			return new IPEndPoint(IPAddress.Broadcast, ((IPEndPoint)_udpV4.Client.LocalEndPoint).Port);
		}
	}

	/// <summary>
	/// Invoked when a packet is received.
	/// May be called on any thread.
	/// </summary>
	public event PacketReceiveHandler? PacketReceivedAsync;

	/// <summary>
	/// Creates a new NonVirtualSocket that wraps the specified UdpClient sockets.
	/// </summary>
	/// <param name="udpV4">The IPV4 socket.</param>
	/// <param name="udpV6">The IPV6 socket.</param>
	/// <param name="ownsSockets">If true, calling Dispose() will close the passed sockets.</param>
	public NonVirtualSocket(UdpClient? udpV4, UdpClient? udpV6, bool ownsSockets)
	{
		if (udpV4 != null && udpV4.Client.AddressFamily != AddressFamily.InterNetwork)
		{
			throw new ArgumentException("'udpV4' must use IPV4.", "udpV4");
		}
		if (udpV6 != null && udpV6.Client.AddressFamily != AddressFamily.InterNetworkV6)
		{
			throw new ArgumentException("'udpV6' must use IPV6.", "udpV6");
		}
		_udpV4 = udpV4;
		_udpV6 = udpV6;
		_ownsSockets = ownsSockets;
		if (_udpV4 != null)
		{
			ReceiveAsyncFrom(_udpV4.Client, new IPEndPoint(IPAddress.Any, 0));
		}
		if (_udpV6 != null)
		{
			ReceiveAsyncFrom(_udpV6.Client, new IPEndPoint(IPAddress.IPv6Any, 0));
		}
	}

	/// <summary>
	/// If ownsSockets was true during construction, closes the underlying sockets.
	/// </summary>
	void IDisposable.Dispose()
	{
		Close();
	}

	/// <summary>
	/// If ownsSockets was true during construction, closes the underlying sockets.
	/// </summary>
	public void Close()
	{
		if (_ownsSockets)
		{
			_closed = true;
			_udpV4?.Close();
			_udpV6?.Close();
		}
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
		if (!(destination is IPEndPoint ipDest))
		{
			throw new ArgumentException("Destination must be an IPEndPoint.", "destination");
		}
		if (data.Length > MaxPacketSize)
		{
			throw new InvalidOperationException($"Cannot send packets larger than {MaxPacketSize} bytes. Attempted to send {data.Length} bytes.");
		}
		switch (ipDest.AddressFamily)
		{
		case AddressFamily.InterNetwork:
			if (_udpV4 != null)
			{
				return _udpV4.Send(data.GetStream().GetBuffer(), data.Length, ipDest) == data.Length;
			}
			throw new InvalidOperationException("Attempting to send to a IPV4 address but we have no IPV4 socket.");
		case AddressFamily.InterNetworkV6:
			if (_udpV6 != null)
			{
				return _udpV6.Send(data.GetStream().GetBuffer(), data.Length, ipDest) == data.Length;
			}
			throw new InvalidOperationException("Attempting to send to a IPV6 address but we have tno IPV6 socket.");
		default:
			throw new NotSupportedException($"IP address family '{ipDest.AddressFamily}' is not supported.");
		}
	}

	/// <summary>
	/// Starts receiving packets asynchronously from the specified IPEndPoint.
	/// </summary>
	private void ReceiveAsyncFrom(Socket socket, IPEndPoint receiveFrom)
	{
		bool handledSynchronously;
		do
		{
			if (!_socketAsyncEventArgsPool.TryPop(out SocketAsyncEventArgs e))
			{
				e = new SocketAsyncEventArgs();
				e.SetBuffer(new byte[MaxPacketSize], 0, MaxPacketSize);
				e.Completed += OnReceivedAsync;
			}
			e.RemoteEndPoint = receiveFrom;
			e.UserToken = receiveFrom;
			if (_closed)
			{
				_socketAsyncEventArgsPool.Push(e);
				break;
			}
			try
			{
				handledSynchronously = !socket.ReceiveFromAsync(e);
			}
			catch (ObjectDisposedException)
			{
				_socketAsyncEventArgsPool.Push(e);
				break;
			}
			if (handledSynchronously)
			{
				OnReceivedAsync(null, e);
			}
		}
		while (handledSynchronously);
	}

	/// <summary>
	/// Called when a UDP packet has been received.
	/// </summary>
	private void OnReceivedAsync(object? sender, SocketAsyncEventArgs e)
	{
		IPEndPoint receiveFrom = (IPEndPoint)e.UserToken;
		try
		{
			switch (e.SocketError)
			{
			case SocketError.Success:
			{
				using (MessageData data = MessageData.Alloc(e.Buffer, e.Offset, e.BytesTransferred))
				{
					PacketReceivedAsync?.Invoke(data, (IPEndPoint)e.RemoteEndPoint);
				}
				break;
			}
			case SocketError.OperationAborted:
				return;
			default:
				throw new SocketException((int)e.SocketError);
			case SocketError.MessageSize:
			case SocketError.NetworkReset:
			case SocketError.ConnectionReset:
				break;
			}
		}
		finally
		{
			_socketAsyncEventArgsPool.Push(e);
		}
		if (sender != null)
		{
			ReceiveAsyncFrom((Socket)sender, receiveFrom);
		}
	}
}
