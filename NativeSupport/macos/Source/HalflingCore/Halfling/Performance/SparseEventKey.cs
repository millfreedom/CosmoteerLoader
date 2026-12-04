using System;
using System.Threading;

namespace Halfling.Performance;

/// <summary>
/// Instances of this type are used as keys to uniquely identified events for SparseEventManager.
/// </summary>
public readonly struct SparseEventKey : IEquatable<SparseEventKey>
{
	private static uint s_lastKey;

	private readonly uint _key = Interlocked.Increment(ref s_lastKey);

	/// <summary>
	/// Creates a new, unique SparseEventKey.
	/// </summary>
	public SparseEventKey()
	{
	}

	/// <summary>Indicates whether the current object is equal to another object of the same type.</summary>
	/// <param name="other">An object to compare with this object.</param>
	/// <returns>
	/// <see langword="true" /> if the current object is equal to the <paramref name="other" /> parameter; otherwise, <see langword="false" />.</returns>
	public bool Equals(SparseEventKey other)
	{
		return _key == other._key;
	}

	/// <summary>Indicates whether this instance and a specified object are equal.</summary>
	/// <param name="obj">The object to compare with the current instance.</param>
	/// <returns>
	/// <see langword="true" /> if <paramref name="obj" /> and this instance are the same type and represent the same value; otherwise, <see langword="false" />.</returns>
	public override bool Equals(object? obj)
	{
		if (obj is SparseEventKey other)
		{
			return Equals(other);
		}
		return false;
	}

	/// <summary>Returns the hash code for this instance.</summary>
	/// <returns>A 32-bit signed integer that is the hash code for this instance.</returns>
	public override int GetHashCode()
	{
		return (int)_key;
	}

	/// <summary>Returns a value that indicates whether the values of two <see cref="T:Halfling.Performance.SparseEventKey" /> objects are equal.</summary>
	/// <param name="left">The first value to compare.</param>
	/// <param name="right">The second value to compare.</param>
	/// <returns>true if the <paramref name="left" /> and <paramref name="right" /> parameters have the same value; otherwise, false.</returns>
	public static bool operator ==(SparseEventKey left, SparseEventKey right)
	{
		return left.Equals(right);
	}

	/// <summary>Returns a value that indicates whether two <see cref="T:Halfling.Performance.SparseEventKey" /> objects have different values.</summary>
	/// <param name="left">The first value to compare.</param>
	/// <param name="right">The second value to compare.</param>
	/// <returns>true if <paramref name="left" /> and <paramref name="right" /> are not equal; otherwise, false.</returns>
	public static bool operator !=(SparseEventKey left, SparseEventKey right)
	{
		return !left.Equals(right);
	}
}
