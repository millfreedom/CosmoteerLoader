using System;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Simulation.Stasis;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Special;

/// <summary>
/// Represents either an FtlGate or StasisFtlGate object.
/// </summary>
internal readonly record struct MetaFtlGate
{
	/// <summary>
	/// Gets the physical FtlGate object.
	/// </summary>
	public FtlGate? Gate { get; }

	/// <summary>
	/// Gets the stasis StasisFtlGate object.
	/// </summary>
	public StasisFtlGate? StasisGate { get; }

	/// <summary>
	/// Gets the physical Ship object to which the gate is attached, if any.
	/// </summary>
	public Ship? PhysicalShip => Gate?.Ship;

	/// <summary>
	/// Gets the StasisSpawner to which the gate is attached, if any.
	/// </summary>
	public StasisSpawner? Spawner => StasisGate?.StasisSpawner;

	/// <summary>
	/// Gets the MetaShip to which the physical or stasis gate is attached.
	/// </summary>
	public MetaShip MetaShip
	{
		get
		{
			if (Gate == null)
			{
				return new MetaShip(StasisGate.StasisSpawner);
			}
			return new MetaShip(Gate.Ship);
		}
	}

	/// <summary>
	/// Gets the unique ObjectID for the gate's ship.
	/// </summary>
	public ObjectID GateID => Gate?.Ship.UniqueID ?? StasisGate.StasisSpawner.ReservedObjectID;

	/// <summary>
	/// Gets the world-relative center of the FTL gate.
	/// </summary>
	public Vector2 DetWorldCenter => Gate?.Ship.DetWorldCenter ?? StasisGate.StasisSpawner.Location;

	/// <summary>
	/// Gets the ID of the destination map node.
	/// </summary>
	public ObjectID DestinationID => Gate?.DestinationID ?? StasisGate.DestinationID;

	/// <summary>
	/// Gets the destination map node, or null if it doesn't exist.
	/// </summary>
	public MapNode? DestinationNode => Gate?.DestinationNode ?? StasisGate.DestinationNode;

	/// <summary>
	/// Initializes a MetaFtlGate for the specified FtlGate.
	/// </summary>
	public MetaFtlGate(FtlGate gate)
	{
		if (gate == null)
		{
			throw new ArgumentNullException("gate");
		}
		Gate = gate;
		StasisGate = null;
	}

	/// <summary>
	/// Initializes a MetaFtlGate for the specified StasisFtlGate.
	/// </summary>
	public MetaFtlGate(StasisFtlGate stasisGate)
	{
		if (stasisGate == null)
		{
			throw new ArgumentNullException("stasisGate");
		}
		Gate = null;
		StasisGate = stasisGate;
	}

	/// <summary>
	/// Returns the MetaFtlGate attached to the specified ship, or null if there is none.
	/// </summary>
	public static MetaFtlGate? GetGate(MetaShip ship)
	{
		Ship physicalShip = ship.Ship;
		if (physicalShip != null)
		{
			FtlGate physicalGate = FtlGate.GetGate(physicalShip);
			if (physicalGate == null)
			{
				return null;
			}
			return new MetaFtlGate(physicalGate);
		}
		StasisFtlGate stasisGate = StasisFtlGate.GetGate(ship.Spawner);
		if (stasisGate == null)
		{
			return null;
		}
		return new MetaFtlGate(stasisGate);
	}

	public static implicit operator MetaFtlGate(FtlGate gate)
	{
		return new MetaFtlGate(gate);
	}

	public static implicit operator MetaFtlGate(StasisFtlGate stasisGate)
	{
		return new MetaFtlGate(stasisGate);
	}
}
