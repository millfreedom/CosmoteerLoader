using System;
using System.IO;

namespace Halfling.Network;

/// <summary>
/// Implements the Stream class by sending and receiving messages through a network channel.
/// </summary>
public class ChannelStream : Stream
{
	private readonly IChannel _channel;

	private readonly bool _leaveOpen;

	private readonly byte _streamIndex;

	private readonly Predicate<MessengerID>? _connectionFilter;

	private readonly int _idealMessageLength;

	private readonly MemoryStream _outBuf = new MemoryStream();

	private readonly MemoryStream _inBuf = new MemoryStream();

	private bool _disposed;

	/// <summary>
	/// Gets a value indicating whether the current stream supports reading.
	/// Always true for network streams.
	/// </summary>
	public override bool CanRead => true;

	/// <summary>
	/// Gets a value indicating whether the current stream supports writing.
	/// Always true for network streams.
	/// </summary>
	public override bool CanWrite => true;

	/// <summary>
	/// Gets a value indicating whether the current stream supports seeking.
	/// Always false for network streams.
	/// </summary>
	public override bool CanSeek => false;

	/// <summary>
	/// Always throws an exception for network streams.
	/// </summary>
	/// <exception cref="T:System.NotSupportedException">A class derived from Stream does not support seeking.</exception>
	public override long Length
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	/// <summary>
	/// Always throws an exception for network streams.
	/// </summary>
	/// <exception cref="T:System.NotSupportedException">The stream does not support seeking.</exception>
	public override long Position
	{
		get
		{
			throw new NotSupportedException();
		}
		set
		{
			throw new NotSupportedException();
		}
	}

	/// <summary>
	/// Gets the total number of bytes sent. This is not necessarily the total number of bytes written
	/// because written bytes are buffered and may not be sent immediately even when flushed if there
	/// are too many bytes already in transit.
	/// </summary>
	public long BytesSent { get; private set; }

	/// <summary>
	/// Gets the total number of bytes sent and confirmed received.
	/// </summary>
	public long BytesSentConfirmed { get; private set; }

	/// <summary>
	/// Gets the total number of bytes received.
	/// </summary>
	public long BytesReceived { get; private set; }

	/// <summary>
	/// Gets or sets the approximate maximum number of unconfirmed sent bytes that can be in transit through
	/// the network at the same time. The default is 1 megabyte.
	/// </summary>
	public int MaxTransitingBytes { get; set; } = 1024000;

	/// <summary>
	/// Gets the number of bytes that have not yet been sent.
	/// </summary>
	public long UnsentBytes => (int)_outBuf.Length;

	/// <summary>
	/// Gets the number of bytes that have been received but not yet read.
	/// </summary>
	public long UnreadBytes => (int)(_inBuf.Length - _inBuf.Position);

	/// <summary>
	/// Creates a new ChannelStream that sends and receives messages through the specified network channel.
	/// </summary>
	/// <param name="leaveOpen">If true, closing this stream will not close the underlying channel.</param>
	/// <param name="streamIndex">The index of the stream in which the messages will be ordered.</param>
	/// <param name="connectionFilter">If not null, messages sent through this channel will be delivered only to the connections matching this filter.</param>
	public ChannelStream(IChannel channel, bool leaveOpen = false, byte streamIndex = 0, Predicate<MessengerID>? connectionFilter = null)
	{
		if (channel == null)
		{
			throw new ArgumentNullException("channel");
		}
		_channel = channel;
		_leaveOpen = leaveOpen;
		_streamIndex = streamIndex;
		_connectionFilter = connectionFilter;
		_channel.MessageReceived += OnMessageReceived;
		_idealMessageLength = _channel.GetIdealMessageLength(TransmitMode.Reliable) - 8;
	}

	/// <summary>
	/// Creates a new ChannelStream that sends and receives messages through the specified network channel.
	/// </summary>
	/// <param name="targetID">The MessengerID of the target to which the stream data is to be sent to and received from.</param>
	/// <param name="leaveOpen">If true, closing this stream will not close the underlying channel.</param>
	/// <param name="streamIndex">The index of the stream in which the messages will be ordered.</param>
	public ChannelStream(IChannel channel, MessengerID targetID, bool leaveOpen = false, byte streamIndex = 0)
		: this(channel, leaveOpen, streamIndex, (MessengerID id) => id == targetID)
	{
	}

	/// <summary>
	/// Clears all buffers for this stream and causes any buffered data to be written to the underlying channel.
	/// If too much data is already in transit then no data will be sent.
	/// </summary>
	public override void Flush()
	{
		Flush(force: true, forceOneMessage: false);
	}

	/// <summary>
	/// Reads a sequence of bytes from the current stream.
	/// </summary>
	/// <returns>
	/// The total number of bytes read into the buffer. This can be less than the number of bytes requested if that many bytes are not currently available.
	/// This call will never block and a return value of zero does not necessarily mean that the stream has been closed.
	/// </returns>
	/// <param name="buffer">
	/// An array of bytes. When this method returns, the buffer contains the specified byte array with the values between <paramref name="offset" /> and
	/// (<paramref name="offset" /> + <paramref name="count" /> - 1) replaced by the bytes read from the current source.
	/// </param>
	/// <param name="offset">The zero-based byte offset in <paramref name="buffer" /> at which to begin storing the data read from the current stream. </param>
	/// <param name="count">The maximum number of bytes to be read from the current stream. </param>
	public override int Read(byte[] buffer, int offset, int count)
	{
		return _inBuf.Read(buffer, offset, count);
	}

	/// <summary>
	/// Reads a byte from the stream, or returns -1 if at the end of the stream.
	/// </summary>
	/// <returns>
	/// The unsigned byte cast to an Int32, or -1 if at the end of the stream.
	/// </returns>
	public override int ReadByte()
	{
		return _inBuf.ReadByte();
	}

	/// <summary>
	/// Writes a sequence of bytes to the underlying channel.
	/// </summary>
	public override void Write(byte[] buffer, int offset, int count)
	{
		long pos = _outBuf.Position;
		_outBuf.Position = _outBuf.Length;
		_outBuf.Write(buffer, offset, count);
		_outBuf.Position = pos;
		Flush(force: false, forceOneMessage: false);
	}

	/// <summary>
	/// Writes a byte to the underlying channel.
	/// </summary>
	public override void WriteByte(byte value)
	{
		long pos = _outBuf.Position;
		_outBuf.Position = _outBuf.Length;
		_outBuf.WriteByte(value);
		_outBuf.Position = pos;
		Flush(force: false, forceOneMessage: false);
	}

	/// <summary>
	/// Always throws an exception for network streams.
	/// </summary>
	/// <exception cref="T:System.NotSupportedException">The stream does not support seeking.</exception>
	public override long Seek(long offset, SeekOrigin origin)
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Always throws an exception for network streams.
	/// </summary>
	/// <exception cref="T:System.NotSupportedException">The stream does not support seeking.</exception>
	public override void SetLength(long value)
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Releases the unmanaged resources used by the <see cref="T:System.IO.Stream" /> and optionally releases the managed resources.
	/// </summary>
	/// <param name="disposing">true to release both managed and unmanaged resources; false to release only unmanaged resources.</param>
	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			_channel.MessageReceived -= OnMessageReceived;
			if (!_leaveOpen)
			{
				_channel.Close();
			}
			_outBuf.Dispose();
			_inBuf.Dispose();
		}
	}

	/// <summary>
	/// Flushes the output buffer to the channel if there is enough data in it.
	/// </summary>
	/// <param name="force">If true, forces a flush of the entire output buffer regardless of how much data there is in it.</param>
	/// <param name="forceOneMessage">If true, at least one message is always sent.</param>
	private void Flush(bool force, bool forceOneMessage)
	{
		while (forceOneMessage || (_outBuf.Length - _outBuf.Position >= (force ? 1 : _idealMessageLength) && BytesSent - BytesSentConfirmed < MaxTransitingBytes))
		{
			int length = (int)Mathx.Min(_idealMessageLength, _outBuf.Length - _outBuf.Position);
			using MessageData data = MessageData.Alloc(_outBuf, length);
			BinaryWriter writer = data.GetWriter();
			data.GetStream().Position = data.Length;
			writer.Write(BytesReceived);
			_channel.SendMessage(data, TransmitMode.Reliable, _streamIndex, _connectionFilter);
			BytesSent += length;
			forceOneMessage = false;
		}
		TrimBuffer(_outBuf);
	}

	/// <summary>
	/// Called when a message is received through the channel.
	/// </summary>
	private void OnMessageReceived(object? sender, MessageReceivedEventArgs e)
	{
		if (_connectionFilter != null)
		{
			MessengerID? senderID = e.Message.SenderID;
			if (!senderID.HasValue)
			{
				return;
			}
			MessengerID senderID2 = senderID.GetValueOrDefault();
			if (!_connectionFilter(senderID2))
			{
				return;
			}
		}
		TrimBuffer(_inBuf);
		long pos = _inBuf.Position;
		_inBuf.Position = _inBuf.Length;
		MessageData data = e.Message.Data;
		int dataLength = data.Length - 8;
		MemoryStream stream = data.GetStream();
		_inBuf.Write(stream.GetBuffer(), 0, dataLength);
		stream.Position += dataLength;
		BytesReceived += dataLength;
		BinaryReader reader = data.GetReader(resetPosition: false);
		BytesSentConfirmed = Mathx.Max(reader.ReadInt64(), BytesSentConfirmed);
		_inBuf.Position = pos;
		Flush(_outBuf.Length < _idealMessageLength, BytesSent - BytesSentConfirmed == 0);
	}

	/// <summary>
	/// Trims the specified buffer if necessary to reduce its size.
	/// </summary>
	private void TrimBuffer(MemoryStream buffer)
	{
		if (buffer.Position > MaxTransitingBytes)
		{
			long newLength = buffer.Length - buffer.Position;
			byte[] buf = buffer.GetBuffer();
			Array.Copy(buf, buffer.Position, buf, 0L, newLength);
			buffer.SetLength(newLength);
			buffer.Position = 0L;
		}
	}
}
