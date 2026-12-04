using System;
using System.IO;
using Halfling.Graphics;

namespace Halfling.IO;

/// <summary>
/// Implements the Stream class by embedding data into the low-order bits of the color channels of a TextureData object.
/// </summary>
public class TextureDataStream : Stream
{
	private const int OVERHEAD_BYTES = 4;

	private readonly TextureData _data;

	/// <summary>
	/// Gets the number of low-order bits in the red channel used to store stream data.
	/// </summary>
	public int RBits { get; }

	/// <summary>
	/// Gets the number of low-order bits in the green channel used to store stream data.
	/// </summary>
	public int GBits { get; }

	/// <summary>
	/// Gets the number of low-order bits in the blue channel used to store stream data.
	/// </summary>
	public int BBits { get; }

	/// <summary>
	/// Gets the number of low-order bits in the alpha channel used to store stream data.
	/// </summary>
	public int ABits { get; }

	/// <summary>
	/// Returns the total number of bits that are stored per pixel.
	/// </summary>
	public int BitsPerPixel => RBits + GBits + BBits + ABits;

	/// <summary>
	/// Gets a value indicating whether the current stream supports reading.
	/// </summary>
	public override bool CanRead => true;

	/// <summary>
	/// Gets a value indicating whether the current stream supports seeking.
	/// </summary>
	public override bool CanSeek => true;

	/// <summary>
	/// Gets a value indicating whether the current stream supports writing.
	/// </summary>
	public override bool CanWrite => true;

	/// <summary>
	/// Gets the length in bytes of the stream.
	/// </summary>
	public override long Length => GetByte(-1) | (GetByte(-2) << 8) | (GetByte(-3) << 16) | (GetByte(-4) << 24);

	/// <summary>
	/// Gets the maximum length of the stream in bytes as determined by the size of the TextureData and the number of bits used per color channel.
	/// </summary>
	public long MaxLength => _data.PixelSize.X * _data.PixelSize.Y * BitsPerPixel / 8 - 4;

	/// <summary>
	/// Gets or sets the position within the current stream.
	/// </summary>
	public override long Position
	{
		get;
		set
		{
			if (value < 0 || value > Length)
			{
				throw new ArgumentOutOfRangeException("value");
			}
			field = value;
		}
	}

	/// <summary>
	/// Creates a new TextureDataStream that stores data in the low-order bits of the specified TextureData.
	/// </summary>
	/// <param name="data">The TextureData object in which stream data is stored. </param>
	/// <param name="setZeroLength">If true, the length of the stream as stored in the TextureData will be reset to 0 upon construction.</param>
	/// <param name="rBits">The number of low-order bits in the red channel used to store stream data.</param>
	/// <param name="gBits">The number of low-order bits in the green channel used to store stream data.</param>
	/// <param name="bBits">The number of low-order bits in the blue channel used to store stream data.</param>
	/// <param name="aBits">The number of low-order bits in the alpha channel used to store stream data.</param>
	public TextureDataStream(TextureData data, bool setZeroLength, int rBits = 2, int gBits = 2, int bBits = 2, int aBits = 0)
	{
		if (data == null)
		{
			throw new ArgumentNullException("data");
		}
		if (data.Format != TextureFormat.B8G8R8A8)
		{
			throw new ArgumentException("The specified TextureData object must not be compressed.");
		}
		if (rBits < 0)
		{
			throw new ArgumentOutOfRangeException("rBits", "rBits parameter must not be negative.");
		}
		if (gBits < 0)
		{
			throw new ArgumentOutOfRangeException("gBits", "gBits parameter must not be negative.");
		}
		if (bBits < 0)
		{
			throw new ArgumentOutOfRangeException("bBits", "bBits parameter must not be negative.");
		}
		if (aBits < 0)
		{
			throw new ArgumentOutOfRangeException("aBits", "aBits parameter must not be negative.");
		}
		RBits = rBits;
		GBits = gBits;
		BBits = bBits;
		ABits = aBits;
		_data = data;
		if (BitsPerPixel < 1)
		{
			throw new ArgumentException("The number of bits used per pixel must be at least one.");
		}
		if (MaxLength <= 0)
		{
			throw new ArgumentException("The specified TextureData isn't large enough to store even a single byte.", "data");
		}
		if (setZeroLength)
		{
			SetLength(0L);
		}
	}

	/// <summary>
	/// Does nothing.
	/// </summary>
	public override void Flush()
	{
	}

	/// <summary>
	/// Sets the position within the current stream.
	/// </summary>
	/// <returns>
	/// The new position within the current stream.
	/// </returns>
	/// <param name="offset">A byte offset relative to the <paramref name="origin" /> parameter.</param>
	/// <param name="origin">A value of type <see cref="T:System.IO.SeekOrigin" /> indicating the reference point used to obtain the new position.</param>
	public override long Seek(long offset, SeekOrigin origin)
	{
		switch (origin)
		{
		case SeekOrigin.Begin:
			Position = offset;
			break;
		case SeekOrigin.Current:
			Position += offset;
			break;
		case SeekOrigin.End:
			Position = Length - offset;
			break;
		}
		return Position;
	}

	/// <summary>
	/// Sets the length of the current stream.
	/// </summary>
	public override void SetLength(long value)
	{
		if (value < 0 || value > MaxLength)
		{
			throw new ArgumentOutOfRangeException("value");
		}
		SetByte(-1, (byte)(value & 0xFF));
		SetByte(-2, (byte)((value & 0xFF00) >> 8));
		SetByte(-3, (byte)((value & 0xFF0000) >> 16));
		SetByte(-4, (byte)((value & 0xFF000000u) >> 24));
	}

	/// <summary>
	/// Reads a sequence of bytes from the current stream and advances the position within the stream by the number of bytes read.
	/// </summary>
	/// <returns>
	/// The total number of bytes read into the buffer. This can be less than the number of bytes requested if that many bytes are not currently available, or zero (0) if the end of the stream has been reached.
	/// </returns>
	/// <param name="buffer">An array of bytes. When this method returns, the buffer contains the specified byte array with the values between <paramref name="offset" /> and (<paramref name="offset" /> + <paramref name="count" /> - 1) replaced by the bytes read from the current source.</param>
	/// <param name="offset">The zero-based byte offset in <paramref name="buffer" /> at which to begin storing the data read from the current stream.</param>
	/// <param name="count">The maximum number of bytes to be read from the current stream.</param>
	public override int Read(byte[] buffer, int offset, int count)
	{
		count = (int)Mathx.Min(count, Length - Position);
		for (int i = 0; i < count; i++)
		{
			buffer[i + offset] = (byte)ReadByte();
		}
		return count;
	}

	/// <summary>
	/// Reads a byte from the stream and advances the position within the stream by one byte, or returns -1 if at the end of the stream.
	/// </summary>
	/// <returns>
	/// The unsigned byte cast to an Int32, or -1 if at the end of the stream.
	/// </returns>
	public override int ReadByte()
	{
		int pos = (int)Position;
		if (pos == Length)
		{
			return -1;
		}
		Position = pos + 1;
		return GetByte(pos);
	}

	/// <summary>
	/// Writes a sequence of bytes to the current stream and advances the current position within this stream by the number of bytes written.
	/// </summary>
	/// <param name="buffer">An array of bytes. This method copies <paramref name="count" /> bytes from <paramref name="buffer" /> to the current stream.</param>
	/// <param name="offset">The zero-based byte offset in <paramref name="buffer" /> at which to begin copying bytes to the current stream.</param>
	/// <param name="count">The number of bytes to be written to the current stream.</param>
	public override void Write(byte[] buffer, int offset, int count)
	{
		for (int i = 0; i < count; i++)
		{
			WriteByte(buffer[i + offset]);
		}
	}

	/// <summary>
	/// Writes a byte to the current position in the stream and advances the position within the stream by one byte.
	/// </summary>
	/// <param name="value">The byte to write to the stream.</param>
	public override void WriteByte(byte value)
	{
		int pos = (int)Position;
		int length = (int)Length;
		if (pos == length)
		{
			if (length >= MaxLength)
			{
				throw new InvalidOperationException("Maximum stream length reached.");
			}
			SetLength(length + 1);
		}
		Position = pos + 1;
		SetByte(pos, value);
	}

	/// <summary>
	/// Returns the number of bytes that a TextureData object of the specified size can store assuming
	/// that the specified number of bits in each color channel is dedicated to storing data.
	/// </summary>
	public static long GetMaxLengthForPixelSize(int width, int height, int rBits = 2, int gBits = 2, int bBits = 2, int aBits = 0)
	{
		int totalBits = rBits + gBits + bBits + aBits;
		return width * height * totalBits / 8 - 4;
	}

	/// <summary>
	/// Returns the byte in the stream at the specified position.
	/// </summary>
	private byte GetByte(int pos)
	{
		pos += 4;
		if (pos < 0)
		{
			throw new ArgumentOutOfRangeException("pos");
		}
		if (pos >= MaxLength + 4)
		{
			throw new ArgumentOutOfRangeException("pos");
		}
		int bitPos = pos * 8;
		int pixelPos = bitPos / BitsPerPixel;
		int bitsIntoPixel = bitPos % BitsPerPixel;
		int rBits = RBits - Mathx.Min(RBits, bitsIntoPixel);
		bitsIntoPixel -= RBits - rBits;
		int gBits = GBits - Mathx.Min(GBits, bitsIntoPixel);
		bitsIntoPixel -= GBits - gBits;
		int bBits = BBits - Mathx.Min(BBits, bitsIntoPixel);
		bitsIntoPixel -= BBits - bBits;
		int aBits = ABits - Mathx.Min(ABits, bitsIntoPixel);
		int bitsLeft = 8;
		byte curByte = 0;
		while (bitsLeft > 0)
		{
			IntColor pixel = _data[pixelPos % _data.PixelSize.X, pixelPos / _data.PixelSize.X];
			int count = Mathx.Min(bitsLeft, rBits);
			curByte = CopyBitRange(pixel.R, RBits - rBits, curByte, 8 - bitsLeft, count);
			bitsLeft -= count;
			count = Mathx.Min(bitsLeft, gBits);
			curByte = CopyBitRange(pixel.G, GBits - gBits, curByte, 8 - bitsLeft, count);
			bitsLeft -= count;
			count = Mathx.Min(bitsLeft, bBits);
			curByte = CopyBitRange(pixel.B, BBits - bBits, curByte, 8 - bitsLeft, count);
			bitsLeft -= count;
			count = Mathx.Min(bitsLeft, aBits);
			curByte = CopyBitRange(pixel.A, ABits - aBits, curByte, 8 - bitsLeft, count);
			bitsLeft -= count;
			pixelPos++;
			rBits = RBits;
			gBits = GBits;
			bBits = BBits;
			aBits = ABits;
		}
		return curByte;
	}

	/// <summary>
	/// Sets the byte in the stream at the specified position.
	/// </summary>
	private void SetByte(int pos, byte val)
	{
		pos += 4;
		if (pos < 0)
		{
			throw new ArgumentOutOfRangeException("pos");
		}
		if (pos >= MaxLength + 4)
		{
			throw new ArgumentOutOfRangeException("pos");
		}
		int bitPos = pos * 8;
		int pixelPos = bitPos / BitsPerPixel;
		int bitsIntoPixel = bitPos % BitsPerPixel;
		int rBits = RBits - Mathx.Min(RBits, bitsIntoPixel);
		bitsIntoPixel -= RBits - rBits;
		int gBits = GBits - Mathx.Min(GBits, bitsIntoPixel);
		bitsIntoPixel -= GBits - gBits;
		int bBits = BBits - Mathx.Min(BBits, bitsIntoPixel);
		bitsIntoPixel -= BBits - bBits;
		int aBits = ABits - Mathx.Min(ABits, bitsIntoPixel);
		int bitsLeft = 8;
		while (bitsLeft > 0)
		{
			int x = pixelPos % _data.PixelSize.X;
			int y = pixelPos / _data.PixelSize.X;
			IntColor pixel = _data[x, y];
			byte r = pixel.R;
			byte g = pixel.G;
			byte b = pixel.B;
			byte a = pixel.A;
			int count = Mathx.Min(bitsLeft, rBits);
			r = CopyBitRange(val, 8 - bitsLeft, r, RBits - rBits, count);
			bitsLeft -= count;
			count = Mathx.Min(bitsLeft, gBits);
			g = CopyBitRange(val, 8 - bitsLeft, g, GBits - gBits, count);
			bitsLeft -= count;
			count = Mathx.Min(bitsLeft, bBits);
			b = CopyBitRange(val, 8 - bitsLeft, b, BBits - bBits, count);
			bitsLeft -= count;
			count = Mathx.Min(bitsLeft, ABits);
			a = CopyBitRange(val, 8 - bitsLeft, a, ABits - aBits, count);
			bitsLeft -= count;
			_data[x, y] = new IntColor(r, g, b, a);
			pixelPos++;
			rBits = RBits;
			gBits = GBits;
			bBits = BBits;
			aBits = ABits;
		}
	}

	/// <summary>
	/// Copies a range of bits from source to dest and returns the result.
	/// </summary>
	private static byte CopyBitRange(byte source, int sourceIndex, byte dest, int destIndex, int count)
	{
		int mask = (1 << destIndex + count) - 1 - ((1 << destIndex) - 1);
		source = ((sourceIndex <= destIndex) ? ((byte)(source << destIndex - sourceIndex)) : ((byte)(source >> sourceIndex - destIndex)));
		return (byte)((dest & ~mask) | (source & mask));
	}
}
