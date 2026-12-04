using System;
using System.Numerics;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Resources;
using Halfling.Geometry;

namespace Cosmoteer.Crew;

/// <summary>
/// Stores a crew's destination.
/// </summary>
internal readonly struct Destination : IEquatable<Destination>
{
	/// <summary>
	/// The type of destination.
	/// </summary>
	public readonly DestinationType Type;

	/// <summary>
	/// The object to which the destination is anchored, if any.
	/// </summary>
	public readonly object? Object;

	/// <summary>
	/// The specific point location of the destination, possibly anchored to the object.
	/// </summary>
	public readonly Halfling.Geometry.Vector2? SpecificPoint;

	/// <summary>
	/// The specific rotation, possibly anchored to the object.
	/// (Currently only relevant for space destinations.)
	/// </summary>
	public readonly Direction? SpecificRot;

	/// <summary>
	/// The distance that the crew should be from the desired point.
	/// (Currently only relevant for space destinations.)
	/// </summary>
	public readonly float Distance;

	/// <summary>
	/// Gets whether this destination is set and currently exists.
	/// </summary>
	public bool HasDestination => Type switch
	{
		DestinationType.None => false, 
		DestinationType.Part => Ship?.Sim != null, 
		DestinationType.Nugget => Nugget?.Sim != null, 
		DestinationType.SpacePoint => true, 
		DestinationType.ShipRelativeSpacePoint => (Object as Ship)?.Sim != null, 
		_ => throw new ArgumentOutOfRangeException(), 
	};

	/// <summary>
	/// Gets the part to which the crew is traveling, or null if it is not traveling to a part.
	/// </summary>
	public Part? Part => Object as Part;

	/// <summary>
	/// Gets the ship on which the destination exists, or null if it is not on a ship.
	/// </summary>
	public Ship? Ship => Part?.Ship;

	/// <summary>
	/// Gets the resource nugget to which the crew is traveling, or null if it is not traveling to a nugget.
	/// </summary>
	public Nugget? Nugget => Object as Nugget;

	/// <summary>
	/// Gets the ship cell containing the final destination point, or null if there is no final destination point (or the destination is not on a ship).
	/// </summary>
	public IntVector2? ShipCell
	{
		get
		{
			if (Part != null)
			{
				Halfling.Geometry.Vector2? specificPoint = SpecificPoint;
				if (specificPoint.HasValue)
				{
					Halfling.Geometry.Vector2 p = specificPoint.GetValueOrDefault();
					return Cosmoteer.Ships.Ship.GetCellFromShipLoc(p);
				}
			}
			return null;
		}
	}

	/// <summary>
	/// Gets the point in space to which the crew is traveling (either a nugget or a fixed point).
	/// </summary>
	public Halfling.Geometry.Vector2? SpacePoint => Type switch
	{
		DestinationType.Nugget => Nugget.DetWorldLocation, 
		DestinationType.SpacePoint => SpecificPoint, 
		DestinationType.ShipRelativeSpacePoint => ((Ship)Object).DetTransformPointToWorld(SpecificPoint.Value), 
		_ => null, 
	};

	/// <summary>
	/// Gets the rotation in space in which the crew should be oriented.
	/// </summary>
	public Direction? SpaceRot
	{
		get
		{
			Direction? specificRot = SpecificRot;
			if (specificRot.HasValue)
			{
				Direction rot = specificRot.GetValueOrDefault();
				return Type switch
				{
					DestinationType.SpacePoint => (Direction?)rot, 
					DestinationType.ShipRelativeSpacePoint => ((Ship)Object).DetTransformRotationToWorld(rot), 
					_ => null, 
				};
			}
			return null;
		}
	}

	/// <summary>
	/// Gets the world-relative velocity of the SpacePoint.
	/// </summary>
	public Halfling.Geometry.Vector2? SpacePointVelocity => Type switch
	{
		DestinationType.Nugget => (Halfling.Geometry.Vector2?)Nugget.LinearVelocity, 
		DestinationType.SpacePoint => Halfling.Geometry.Vector2.Zero, 
		DestinationType.ShipRelativeSpacePoint => ((Ship)Object).Physics.Body?.GetLinearVelocityFromLocalPoint(SpecificPoint.Value) ?? ((System.Numerics.Vector2)Halfling.Geometry.Vector2.Zero), 
		_ => null, 
	};

	/// <summary>
	/// Returns the ship to which the space point destination is anchored, or null if it is not anchored or is not a space point destination.
	/// </summary>
	public Ship? SpacePointAnchorShip
	{
		get
		{
			DestinationType type = Type;
			if (type == DestinationType.ShipRelativeSpacePoint)
			{
				return (Ship)Object;
			}
			return null;
		}
	}

	/// <summary>
	/// Initializes a new Destination with the specified part and optional final point within it.
	/// </summary>
	public Destination(Part part, Halfling.Geometry.Vector2? shipPoint = null)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		Type = DestinationType.Part;
		Object = part;
		SpecificPoint = shipPoint;
		SpecificRot = null;
		Distance = 0f;
	}

	/// <summary>
	/// Initializes a new Destination with the specified resource nugget.
	/// </summary>
	public Destination(Nugget nugget)
	{
		if (nugget == null)
		{
			throw new ArgumentNullException("nugget");
		}
		Type = DestinationType.Nugget;
		Object = nugget;
		SpecificPoint = null;
		SpecificRot = null;
		Distance = 0f;
	}

	/// <summary>
	/// Initializes a new Destination with the specified world-relative point in space.
	/// </summary>
	public Destination(Halfling.Geometry.Vector2 worldSpacePoint, Direction? worldSpaceRot = null, float distance = 0f)
	{
		Type = DestinationType.SpacePoint;
		Object = null;
		SpecificPoint = worldSpacePoint;
		SpecificRot = worldSpaceRot;
		Distance = distance;
	}

	/// <summary>
	/// Initializes a new Destination with the specified space point relative to the specified ship.
	/// </summary>
	public Destination(Ship ship, Halfling.Geometry.Vector2 shipRelativeSpacePoint, Direction? shipRelativeSpaceRot = null, float distance = 0f)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		Type = DestinationType.ShipRelativeSpacePoint;
		Object = ship;
		SpecificPoint = shipRelativeSpacePoint;
		SpecificRot = shipRelativeSpaceRot;
		Distance = distance;
	}

	/// <summary>
	/// Generates the integrity hash for this Destination.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		Type.GetIntegrityHash(iHash);
		(SpecificPoint ?? new Halfling.Geometry.Vector2(float.NegativeInfinity)).GetIntegrityHash(iHash);
		(SpecificRot ?? Direction.Zero).GetIntegrityHash(iHash);
		Distance.GetIntegrityHash(iHash);
		switch (Type)
		{
		case DestinationType.Part:
			Part.Location.GetIntegrityHash(iHash);
			(Part.Ship?.UniqueID ?? default(ObjectID)).GetIntegrityHash(iHash);
			break;
		case DestinationType.Nugget:
			Nugget.UniqueID.GetIntegrityHash(iHash);
			break;
		case DestinationType.ShipRelativeSpacePoint:
			((Object as Ship)?.UniqueID ?? default(ObjectID)).GetIntegrityHash(iHash);
			break;
		default:
			throw new ArgumentOutOfRangeException();
		case DestinationType.None:
		case DestinationType.SpacePoint:
			break;
		}
	}

	/// <summary>
	/// Attempts to convert this Destination to a ship-external variant of the same location.
	/// </summary>
	public bool TryConvertToExternal(out Destination externalDest)
	{
		if (Type == DestinationType.ShipRelativeSpacePoint)
		{
			externalDest = this;
			return true;
		}
		if (Part?.Ship != null)
		{
			externalDest = new Destination(Part.Ship, SpecificPoint ?? Part.LocalPhysicalCenter);
			return true;
		}
		externalDest = default;
		return false;
	}

	/// <summary>
	/// Attempts to convert this Destination to a ship-external variant of the same location.
	/// </summary>
	public bool TryConvertToExternal(out Destination externalDest, IResourceSource source)
	{
		if (Type == DestinationType.ShipRelativeSpacePoint)
		{
			externalDest = this;
			return true;
		}
		if (Part?.Ship != null)
		{
			externalDest = new Destination(Part.Ship, source.OverrideExternalPickupLocation ?? SpecificPoint ?? Part.LocalPhysicalCenter);
			return true;
		}
		externalDest = default;
		return false;
	}

	/// <summary>
	/// Attempts to convert this Destination to a ship-external variant of the same location.
	/// </summary>
	public bool TryConvertToExternal(out Destination externalDest, IResourceSink sink)
	{
		if (Type == DestinationType.ShipRelativeSpacePoint)
		{
			externalDest = this;
			return true;
		}
		if (Part?.Ship != null)
		{
			externalDest = new Destination(Part.Ship, sink.OverrideExternalDeliveryLocation ?? SpecificPoint ?? Part.LocalPhysicalCenter);
			return true;
		}
		externalDest = default;
		return false;
	}

	/// <summary>
	/// Returns whether this Destination is equal to the specified other Destination.
	/// </summary>
	public bool Equals(Destination other)
	{
		if (Type == other.Type && Object == other.Object && Nullable.Equals(SpecificPoint, other.SpecificPoint) && Nullable.Equals(SpecificRot, other.SpecificRot))
		{
			return Distance.Equals(other.Distance);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Destination is equal to the specified other object.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj is Destination other)
		{
			return Equals(other);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this Destination.
	/// </summary>
	public override int GetHashCode()
	{
		return HashCode.Combine((int)Type, Object, SpecificPoint, SpecificRot, Distance);
	}

	/// <summary>
	/// Returns the string representation of this Destination.
	/// </summary>
	public override string ToString()
	{
		return $"{"Type"}: {Type}, {"Object"}: {Object}, {"SpecificPoint"}: {SpecificPoint}, {"SpecificRot"}: {SpecificRot}, {"Distance"}: {Distance}";
	}

	/// <summary>
	/// Returns whether the specified Destination objects are equal.
	/// </summary>
	public static bool operator ==(Destination left, Destination right)
	{
		return left.Equals(right);
	}

	/// <summary>
	/// Returns whether the specified Destination objects are not equal.
	/// </summary>
	public static bool operator !=(Destination left, Destination right)
	{
		return !left.Equals(right);
	}
}
