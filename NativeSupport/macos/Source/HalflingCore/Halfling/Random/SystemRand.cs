using System;

namespace Halfling.Random;

/// <summary>
/// Implements IRand by wrapping a System.Random object.
/// </summary>
public class SystemRand : Rand
{
	private readonly System.Random _random;

	/// <summary>
	/// Creates a new SystemRand that wraps the specified System.Random object.
	/// </summary>
	public SystemRand(System.Random random)
	{
		if (random == null)
		{
			throw new ArgumentNullException("random");
		}
		_random = random;
	}

	/// <summary>
	/// Returns a pseudorandom signed 8-bit integer.
	/// </summary>
	public override sbyte Int8()
	{
		return (sbyte)Int32();
	}

	/// <summary>
	/// Returns a pseudorandom unsigned 8-bit integer.
	/// </summary>
	public override byte UInt8()
	{
		return (byte)Int32();
	}

	/// <summary>
	/// Returns a pseudorandom signed 16-bit integer.
	/// </summary>
	public override short Int16()
	{
		return (short)Int32();
	}

	/// <summary>
	/// Returns a pseudorandom unsigned 16-bit integer.
	/// </summary>
	public override ushort UInt16()
	{
		return (ushort)Int32();
	}

	/// <summary>
	/// Returns a pseudorandom 32-bit integer.
	/// </summary>
	public override int Int32()
	{
		return _random.Next();
	}

	/// <summary>
	/// Returns a pseudorandom unsigned 32-bit integer.
	/// </summary>
	public override uint UInt32()
	{
		return (uint)Int32();
	}

	/// <summary>
	/// Returns a pseudorandom 64-bit integer.
	/// </summary>
	public override long Int64()
	{
		return (long)(((ulong)UInt32() << 32) | UInt32());
	}

	/// <summary>
	/// Returns a pseudorandom unsigned 64-bit integer.
	/// </summary>
	public override ulong UInt64()
	{
		return ((ulong)UInt32() << 32) | UInt32();
	}

	/// <summary>
	/// Returns a pseudorandom double-precision floating-point number between 0 and 1, inclusive.
	/// </summary>
	public override double Double()
	{
		return _random.NextDouble();
	}

	/// <summary>
	/// Returns a pseudorandom single-precision floating-point number between 0 and 1, inclusive.
	/// </summary>
	public override float Single()
	{
		return (float)_random.NextDouble();
	}

	/// <summary>
	/// Returns a pseudorandom boolean, either true of false.
	/// </summary>
	public override bool Boolean()
	{
		return Int32() < 0;
	}
}
