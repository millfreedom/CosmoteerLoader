using System;
using System.Collections.Generic;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Halfling;

/// <summary>
/// Pairs an object with another object that determines the order of the two.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
public struct Ordered<TValue, TOrder> : IEquatable<Ordered<TValue, TOrder>>, IComparable<Ordered<TValue, TOrder>> where TValue : notnull where TOrder : notnull
{
	/// <summary>
	/// Gets or sets the value being ordered.
	/// </summary>
	[Serialize(InheritMember = true)]
	[PortableHash]
	public TValue Value { get; set; }

	/// <summary>
	/// Gets or sets the object that determines the order.
	/// </summary>
	[Serialize(InheritMember = true)]
	[PortableHash]
	public TOrder Order { get; set; }

	/// <summary>
	/// Creates a new Ordered object.
	/// </summary>
	/// <param name="value">The value being ordered</param>
	/// <param name="order">The object that determines the order</param>
	public Ordered(TValue value, TOrder order)
	{
		Value = value;
		Order = order;
	}

	/// <summary>
	/// Deconstructs this Ordered into its constituent Value and Order fields.
	/// </summary>
	public readonly void Deconstruct(out TValue value, out TOrder order)
	{
		value = Value;
		order = Order;
	}

	/// <summary>
	/// Returns whether this Ordered object is equal to the specified other Ordered object.
	/// </summary>
	public readonly bool Equals(Ordered<TValue, TOrder> other)
	{
		if (EqualityComparer<TValue>.Default.Equals(Value, other.Value))
		{
			return EqualityComparer<TOrder>.Default.Equals(Order, other.Order);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Ordered object is equal to the specified other object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is Ordered<TValue, TOrder> o)
		{
			return Equals(o);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this Ordered object.
	/// </summary>
	public override readonly int GetHashCode()
	{
		return (EqualityComparer<TValue>.Default.GetHashCode(Value) * 397) ^ EqualityComparer<TOrder>.Default.GetHashCode(Order);
	}

	/// <summary>
	/// Compares this Ordered object with another Ordered object.
	/// </summary>
	public readonly int CompareTo(Ordered<TValue, TOrder> other)
	{
		return Comparer<TOrder>.Default.Compare(Order, other.Order);
	}

	/// <summary>
	/// Returns the string representation of this Ordered object.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{"Value"}: {Value}, {"Order"}: {Order}";
	}
}
