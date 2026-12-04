using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Stores two values of the same type, one that represents the value as displayed to the player,
/// the other that represents the value actually used by gameplay logic.
/// </summary>
[DisableNullSerialization]
internal struct MPValue<T> : IGenericSerializable, IEquatable<MPValue<T>>
{
	/// <summary>
	/// The value that should be displayed to the player.
	/// </summary>
	public T Displayed;

	/// <summary>
	/// The value that should be used for gameplay logic.
	/// </summary>
	public T Confirmed;

	/// <summary>
	/// Initializes both the Displayed and Confirmed values
	/// </summary>
	public MPValue(T value)
	{
		Displayed = value;
		Confirmed = value;
	}

	/// <summary>
	/// Initializes the Displayed and Confirmed values to the specified values.
	/// </summary>
	public MPValue(T displayed, T confirmed)
	{
		Displayed = displayed;
		Confirmed = confirmed;
	}

	/// <summary>
	/// Reads the Confirmed value from the specified GenericSerialReader and sets the Displayed value to match.
	/// </summary>
	[GenericConstructor]
	private MPValue(GenericSerialReader reader, MemberInfo member)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		Confirmed = reader.Read<T>();
		Displayed = Confirmed;
	}

	/// <summary>
	/// Deconstructs this MPValue into its separate Displayed and Confirmed values.
	/// </summary>
	public readonly void Deconstruct(out T displayed, out T confirmed)
	{
		displayed = Displayed;
		confirmed = Confirmed;
	}

	/// <summary>
	/// Returns the Confirmed or Displayed value as specified.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly T GetValue(MPValueType type)
	{
		return type switch
		{
			MPValueType.Displayed => Displayed, 
			MPValueType.Confirmed => Confirmed, 
			_ => throw new ArgumentOutOfRangeException("type", type, null), 
		};
	}

	/// <summary>
	/// Returns whether this MPValue is equal to the specified other MPValue.
	/// </summary>
	public bool Equals(MPValue<T> other)
	{
		if (EqualityComparer<T>.Default.Equals(Displayed, other.Displayed))
		{
			return EqualityComparer<T>.Default.Equals(Confirmed, other.Confirmed);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this MPValue is equal to the specified other object.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj is MPValue<T> other)
		{
			return Equals(other);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this MPValue.
	/// </summary>
	public override int GetHashCode()
	{
		return HashCode.Combine(Displayed, Confirmed);
	}

	/// <summary>
	/// Returns the string representation of this MPValue.
	/// </summary>
	public override string ToString()
	{
		return $"{"Displayed"}: {Displayed}, {"Confirmed"}: {Confirmed}";
	}

	/// <summary>
	/// Writes the Confirmed value to the specified GenericSerialReader.
	/// </summary>
	readonly void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.Write(Confirmed, typeof(T));
	}

	/// <summary>
	/// Returns whether the specified MPValue objects are equal.
	/// </summary>
	public static bool operator ==(MPValue<T> left, MPValue<T> right)
	{
		return left.Equals(right);
	}

	/// <summary>
	/// Returns whether the specified MPValue objects are not equal.
	/// </summary>
	public static bool operator !=(MPValue<T> left, MPValue<T> right)
	{
		return !left.Equals(right);
	}
}
