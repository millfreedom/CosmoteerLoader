using System;
using System.Security.Cryptography;
using Halfling.Pooling;

namespace Halfling.Random;

/// <summary>
/// A singleton instance containing methods that generate cryptographically-unpredictable random numbers.
/// </summary>
public class CryptoRand : Rand
{
	public static readonly CryptoRand Instance = new CryptoRand();

	/// <summary>
	/// Private constructor to enforce singleton pattern.
	/// </summary>
	private CryptoRand()
	{
	}

	/// <summary>
	/// Returns a pseudorandom signed 8-bit integer.
	/// </summary>
	public override sbyte Int8()
	{
		byte[] buf;
		using (TempArray<byte>.AllocExact(1, out buf))
		{
			FillBytes(buf);
			return (sbyte)buf[0];
		}
	}

	/// <summary>
	/// Returns a pseudorandom 8-bit integer.
	/// </summary>
	public override byte UInt8()
	{
		byte[] buf;
		using (TempArray<byte>.AllocExact(1, out buf))
		{
			FillBytes(buf);
			return buf[0];
		}
	}

	/// <summary>
	/// Returns a pseudorandom 16-bit integer.
	/// </summary>
	public override short Int16()
	{
		byte[] buf;
		using (TempArray<byte>.AllocExact(2, out buf))
		{
			FillBytes(buf);
			return BitConverter.ToInt16(buf, 0);
		}
	}

	/// <summary>
	/// Returns a pseudorandom unsigned 16-bit integer.
	/// </summary>
	public override ushort UInt16()
	{
		byte[] buf;
		using (TempArray<byte>.AllocExact(2, out buf))
		{
			FillBytes(buf);
			return BitConverter.ToUInt16(buf, 0);
		}
	}

	/// <summary>
	/// Returns a pseudorandom 32-bit integer.
	/// </summary>
	public override int Int32()
	{
		byte[] buf;
		using (TempArray<byte>.AllocExact(4, out buf))
		{
			FillBytes(buf);
			return BitConverter.ToInt32(buf, 0);
		}
	}

	/// <summary>
	/// Returns a pseudorandom unsigned 32-bit integer.
	/// </summary>
	public override uint UInt32()
	{
		byte[] buf;
		using (TempArray<byte>.AllocExact(4, out buf))
		{
			FillBytes(buf);
			return BitConverter.ToUInt32(buf, 0);
		}
	}

	/// <summary>
	/// Returns a pseudorandom 64-bit integer.
	/// </summary>
	public override long Int64()
	{
		byte[] buf;
		using (TempArray<byte>.AllocExact(8, out buf))
		{
			FillBytes(buf);
			return BitConverter.ToInt64(buf, 0);
		}
	}

	/// <summary>
	/// Returns a pseudorandom unsigned 64-bit integer.
	/// </summary>
	public override ulong UInt64()
	{
		byte[] buf;
		using (TempArray<byte>.AllocExact(8, out buf))
		{
			FillBytes(buf);
			return BitConverter.ToUInt64(buf, 0);
		}
	}

	/// <summary>
	/// Returns a pseudorandom boolean, either true of false.
	/// </summary>
	public override bool Boolean()
	{
		return UInt8() < 128;
	}

	/// <summary>
	/// Fills a byte array with pseudorandom bytes.
	/// </summary>
	/// <param name="buf">The array to which pseudorandom bytes are written.</param>
	/// <param name="count">The index in the array at which to start writing pseudorandom bytes.</param>
	/// <param name="index">The number of pseudorandom bytes to write.</param>
	public override void FillBytes(byte[] buf, int index, int count)
	{
		RandomNumberGenerator.Fill(new Span<byte>(buf, index, count));
	}
}
