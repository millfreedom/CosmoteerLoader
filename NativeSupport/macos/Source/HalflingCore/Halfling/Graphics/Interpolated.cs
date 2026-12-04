using System;
using System.Collections.Generic;
using System.Numerics;

namespace Halfling.Graphics;

/// <summary>
/// Stores a current and previous value, allowing for interpolation between them.
/// </summary>
public struct Interpolated<T> : IEquatable<Interpolated<T>> where T : ISubtractionOperators<T, T, T>, IAdditionOperators<T, T, T>, IMultiplyOperators<T, float, T>
{
	/// <summary>
	/// Gets or sets the current value.
	/// </summary>
	public T Current { get; set; }

	/// <summary>
	/// Gets or sets the previous value.
	/// </summary>
	public T Previous { get; set; }

	/// <summary>
	/// Initializes an interpolated value with both current and previous values set to the specified value.
	/// </summary>
	public Interpolated(T value)
	{
		Current = value;
		Previous = value;
	}

	/// <summary>
	/// Initializes an interpolated value with the specified current and previous values.
	/// </summary>
	public Interpolated(T current, T previous)
	{
		Current = current;
		Previous = previous;
	}

	/// <summary>
	/// Updates the current value to the specified value and the previous value to the old current value.
	/// </summary>
	public void Update(T current)
	{
		Previous = Current;
		Current = current;
	}

	/// <summary>
	/// Sets both the current and previous values to the specified value.
	/// </summary>
	public void Set(T value)
	{
		Current = value;
		Previous = value;
	}

	/// <summary>
	/// Sets the current and previous values to the specified values.
	/// </summary>
	public void Set(T current, T previous)
	{
		Current = current;
		Previous = previous;
	}

	/// <summary>
	/// Interpolates between Previous and Current using the specified 't' value.
	/// </summary>
	public readonly T Lerp(float t)
	{
		t = Mathx.Min(Mathx.Max(t, 0f), 1f);
		return Previous + (Current - Previous) * t;
	}

	/// <summary>
	/// Returns the string representation of this interpolated value.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{Previous:{Previous}, Current:{Current}}}";
	}

	/// <summary>
	/// Returns whether this interpolated value's current and previous values are equal to the specified other interpolated value's current and previous values.
	/// </summary>
	public readonly bool Equals(Interpolated<T> other)
	{
		if (EqualityComparer<T>.Default.Equals(Current, other.Current))
		{
			return EqualityComparer<T>.Default.Equals(Previous, other.Previous);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this interpolated value's current and previous values are equal to the specified other object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj == null)
		{
			return false;
		}
		if (obj is Interpolated<T> other)
		{
			return Equals(other);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this interpolated value's current and previous values.
	/// </summary>
	public override readonly int GetHashCode()
	{
		return (EqualityComparer<T>.Default.GetHashCode(Current) * 397) ^ EqualityComparer<T>.Default.GetHashCode(Previous);
	}

	/// <summary>
	/// Implicitly converts the specified Interpolated struct to its current value.
	/// </summary>
	public static implicit operator T(Interpolated<T> interpolated)
	{
		return interpolated.Current;
	}

	/// <summary>
	/// Implicitly converts the specified value to an Interpolated struct with both current and previous values equal to that value.
	/// </summary>
	public static implicit operator Interpolated<T>(T value)
	{
		return new Interpolated<T>(value);
	}
}
