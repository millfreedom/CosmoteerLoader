using System;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Doors;

/// <summary>
/// Stores information about a specific door to be added or removed.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal record struct DoorInfo : IComparable<DoorInfo>, IGenericSerializable, IGenericContentDeserializable
{
	[Serialize]
	public DoorRules Rules;

	[Serialize]
	public DoorLocation Location;

	public DoorInfo(DoorRules rules, DoorLocation loc)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
		Location = loc;
	}

	public DoorInfo(CommonBaseDoor door)
	{
		if (door == null)
		{
			throw new ArgumentNullException("door");
		}
		Rules = door.Rules;
		Location = door.Location;
	}

	public readonly int CompareTo(DoorInfo other)
	{
		return Location.CompareTo(other.Location);
	}

	/// <summary>
	/// Gets the door on the specified ship that matches this DoorInfo.
	/// </summary>
	public readonly Door? GetDoor(Ship ship)
	{
		return ship.Doors.GetExactDoor(Rules, Location);
	}

	/// <summary>
	/// Gets the door on the specified ship that matches this DoorInfo.
	/// </summary>
	public readonly TDoor? GetDoor<TDoor, TPart>(CommonBaseDoorsManager<TDoor, TPart> doors) where TDoor : CommonBaseDoor where TPart : CommonBasePart
	{
		return doors.GetExactDoor(Rules, Location);
	}

	/// <summary>
	/// Gets the blueprint door on the specified ship that matches this DoorInfo.
	/// </summary>
	public readonly BlueprintDoor? GetBlueprintDoor(Ship ship)
	{
		return ship.BlueprintDoors.GetExactDoor(Rules, Location);
	}

	/// <summary>
	/// Returns the result of mirroring this DoorInfo across the vertical centerline of the ship.
	/// </summary>
	/// <param name="shipBounds">The boundaries of the ship which will determine the vertical centerline.</param>
	public readonly DoorInfo MirrorX(Range<int> shipBounds)
	{
		DoorInfo ret = this;
		ret.Location = ret.Location.FlipX(shipBounds);
		return ret;
	}

	/// <summary>
	/// Returns the result of mirroring this DoorInfo across the horizontal centerline of the ship.
	/// </summary>
	/// <param name="shipBounds">The boundaries of the ship which will determine the horizontal centerline.</param>
	public readonly DoorInfo MirrorY(Range<int> shipBounds)
	{
		DoorInfo ret = this;
		ret.Location = ret.Location.FlipY(shipBounds);
		return ret;
	}

	/// <summary>
	/// Returns the result of mirroring this DoorInfo across the diagonal NE/SW centerline of the ship.
	/// </summary>
	/// <param name="shipBounds">The boundaries of the ship which will determine the diagonal NE/SW centerline.</param>
	public readonly DoorInfo MirrorNESW(Range<int> shipBounds)
	{
		DoorInfo ret = this;
		ret.Location = ret.Location.FlipNESW(shipBounds);
		return ret;
	}

	/// <summary>
	/// Returns the result of mirroring this DoorInfo across the diagonal NW/SE centerline of the ship.
	/// </summary>
	/// <param name="shipBounds">The boundaries of the ship which will determine the diagonal NW/SE centerline.</param>
	public readonly DoorInfo MirrorNWSE(Range<int> shipBounds)
	{
		DoorInfo ret = this;
		ret.Location = ret.Location.FlipNWSE(shipBounds);
		return ret;
	}

	readonly void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("ShipRulesID", Rules.ShipRules.ID);
		writer.WriteToPath("RulesID", Rules.ID);
		writer.WriteToPath("Location", Location);
	}

	void IGenericContentDeserializable.ReadContentFrom(GenericSerialReader reader, ProgressTracker? progressTracker, MemberInfo? member)
	{
		ShipRules shipRules = GameApp.Rules.GetShipRules(reader.ReadFromPath<ID<ShipRules>>("ShipRulesID"));
		Rules = shipRules.DoorsByID[reader.ReadFromPath<ID<DoorRules>>("RulesID")];
		Location = reader.ReadFromPath<DoorLocation>("Location");
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator DoorInfo(CommonBaseDoor door)
	{
		return new DoorInfo(door.Rules, door.Location);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	[return: NotNullIfNotNull("door")]
	public static implicit operator DoorInfo?(CommonBaseDoor? door)
	{
		if (door != null)
		{
			return new DoorInfo(door.Rules, door.Location);
		}
		return null;
	}
}
