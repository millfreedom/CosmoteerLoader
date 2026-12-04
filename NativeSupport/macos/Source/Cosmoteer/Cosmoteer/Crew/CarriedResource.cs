using System;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Halfling.Serialization;

namespace Cosmoteer.Crew;

/// <summary>
/// Stores the quantity and type of resources carried by a crew.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal struct CarriedResource : IEquatable<CarriedResource>
{
	public static readonly CarriedResource None;

	/// <summary>
	/// The amount of resources being carried.
	/// </summary>
	[Serialize]
	public int Quantity;

	/// <summary>
	/// The type of resources being carried.
	/// </summary>
	[Serialize]
	public ID<ResourceRules> Type;

	/// <summary>
	/// Gets the rules for the type of resource being carried, or null if none are carried.
	/// </summary>
	public ResourceRules? TypeRules
	{
		get
		{
			if (Quantity <= 0)
			{
				return null;
			}
			return Type.GetResourceRules();
		}
	}

	/// <summary>
	/// Initializes a new CarriedResource object.
	/// </summary>
	public CarriedResource(int quantity, ID<ResourceRules> type)
	{
		Quantity = quantity;
		Type = type;
	}

	/// <summary>
	/// Returns whether this CarriedResource is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is CarriedResource ca)
		{
			return Equals(ca);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this CarriedResource is equal to the specified CarriedResource.
	/// </summary>
	public readonly bool Equals(CarriedResource other)
	{
		if (Quantity == other.Quantity)
		{
			return Type == other.Type;
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this CarriedResource.
	/// </summary>
	public override readonly int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + Quantity.GetHashCode();
		return hash * 23 + Type.GetHashCode();
	}

	/// <summary>
	/// Returns the string representation of this CarriedResource.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{Quantity: {Quantity}, Type: {Type}}}";
	}

	/// <summary>
	/// If this type of carried resource is the same as the specified type of carried resource, returns a new carried
	/// resource whose quantity is the sum of each. If the types differ, simply return the specified carried resource.
	/// </summary>
	public readonly CarriedResource AddOrReplace(CarriedResource more)
	{
		if (more.Quantity < 0)
		{
			throw new ArgumentOutOfRangeException("more", "Quantity must not be negative.");
		}
		if (Type == more.Type)
		{
			return new CarriedResource(Quantity + more.Quantity, Type);
		}
		return more;
	}

	/// <summary>
	/// If this type of carried resource is the same as the specified type of carried resource, returns a new carried
	/// resource whose quantity is the sum of each. If the types differ, simply return the specified carried resource.
	/// </summary>
	public readonly CarriedResource AddOrReplace(int quantity, ID<ResourceRules> type)
	{
		return AddOrReplace(new CarriedResource(quantity, type));
	}

	/// <summary>
	/// Returns the result of subtracting the specified quantity of resource from this CarriedResource.
	/// </summary>
	public readonly CarriedResource SubtractQuantity(int quantity)
	{
		if (quantity < 0 || quantity > Quantity)
		{
			throw new ArgumentOutOfRangeException("quantity");
		}
		int newQuantity = Quantity - quantity;
		if (newQuantity > 0)
		{
			return new CarriedResource(newQuantity, Type);
		}
		return None;
	}

	/// <summary>
	/// Returns the result of updating this CarriedResource with the specified quantity and of the same type.
	/// </summary>
	public readonly CarriedResource UpdateQuantity(int quantity)
	{
		if (quantity < 0)
		{
			throw new ArgumentOutOfRangeException("quantity");
		}
		if (quantity > 0)
		{
			return new CarriedResource(quantity, Type);
		}
		return None;
	}

	/// <summary>
	/// If this carried resource matches the specified type, returns the quantity. Otherwise returns 0.
	/// </summary>
	public readonly int QuantityOfType(ID<ResourceRules> type)
	{
		if (type == Type)
		{
			return Quantity;
		}
		return 0;
	}

	/// <summary>
	/// Returns whether the specified carried resources are equal.
	/// </summary>
	public static bool operator ==(CarriedResource left, CarriedResource right)
	{
		return left.Equals(right);
	}

	/// <summary>
	/// Returns whether the specified carried resources are not equal.
	/// </summary>
	public static bool operator !=(CarriedResource left, CarriedResource right)
	{
		return !left.Equals(right);
	}
}
