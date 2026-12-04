using System;
using Halfling.Serialization;

namespace Halfling.Random;

/// <summary>
/// Implements Rand to generate pseudorandom numbers and values based on a fast and low-memory algorithm whose state is serializable.
/// This is not thread-safe. Use ThreadSafeFastRand if thread-safety is desired.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class FastRand : Rand, ICloneable<FastRand>, ICloneable
{
	[Serialize(Alias = "A")]
	private ulong _a;

	[Serialize(Alias = "B")]
	private ulong _b;

	/// <summary>
	/// Creates a new pseudorandom number generator seeded based on the current time and other unpredictable factors.
	/// </summary>
	public FastRand()
	{
		Reseed();
	}

	/// <summary>
	/// Creates a new pseudorandom number generator seeded to the specified value.
	/// </summary>
	public FastRand(ulong seed)
	{
		Reseed(seed);
	}

	/// <summary>
	/// Creates a new pseudorandom number generator seeded to the specified internal state values.
	/// </summary>
	public FastRand(ulong a, ulong b)
	{
		_a = a;
		_b = b;
	}

	/// <summary>
	/// Sets the specified out parameters with the current internal state of this pseudorandom number generator.
	/// </summary>
	public virtual void GetState(out ulong a, out ulong b)
	{
		a = _a;
		b = _b;
	}

	/// <summary>
	/// Sets the internal state of this pseudorandom number generate to the specified values.
	/// </summary>
	public virtual void SetState(ulong a, ulong b)
	{
		_a = a;
		_b = b;
	}

	/// <summary>
	/// Returns a new pseudorandom number generator initialized to this generator's current state.
	/// </summary>
	object ICloneable.Clone()
	{
		return Clone();
	}

	/// <summary>
	/// Returns a new pseudorandom number generator initialized to this generator's current state.
	/// </summary>
	public FastRand Clone()
	{
		GetState(out var a, out var b);
		return new FastRand(a, b);
	}

	/// <summary>
	/// Reseeds this pseudorandom number generator to the specified seed value.
	/// </summary>
	public virtual void Reseed(ulong seed)
	{
		_b = 1uL;
		_a = 0x38ECAC5FB3251641L ^ seed;
		_a ^= _a >> 17;
		_b = 4294957665u * (_b & 0xFFFFFFFFu) + (_b >> 32);
		_a ^= _a << 31;
		_a ^= _a >> 8;
		_b = _a ^ _b;
		_a ^= _a >> 17;
		_b = 4294957665u * (_b & 0xFFFFFFFFu) + (_b >> 32);
		_a ^= _a << 31;
		_a ^= _a >> 8;
		_a ^= _b;
	}

	/// <summary>
	/// Reseeds this pseudorandom number generator based on the current time and other unpredictable factors.
	/// </summary>
	public void Reseed()
	{
		Reseed(CryptoRand.Instance.UInt64());
	}

	/// <summary>
	/// Returns a pseudorandom unsigned 64-bit integer.
	/// </summary>
	public override ulong UInt64()
	{
		_a ^= _a >> 17;
		_b = 4294957665u * (_b & 0xFFFFFFFFu) + (_b >> 32);
		_a ^= _a << 31;
		_a ^= _a >> 8;
		return _a ^ _b;
	}
}
