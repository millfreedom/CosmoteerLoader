using System;
using Cosmoteer.Game;
using Cosmoteer.Modes.Career.Missions;
using Cosmoteer.Ships.AI.StasisModules;
using Cosmoteer.Simulation.Stasis;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Special;

/// <summary>
/// Represents either a SpaceStation or a StasisSpaceStation object.
/// </summary>
internal readonly record struct MetaSpaceStation
{
	/// <summary>
	/// Gets the physical SpaceStation object.
	/// </summary>
	public SpaceStation? Station { get; }

	/// <summary>
	/// Gets the stasis StasisSpaceStation object.
	/// </summary>
	public StasisSpaceStation? StasisStation { get; }

	/// <summary>
	/// Gets the physical Ship object to which the station is attached, if any.
	/// </summary>
	public Ship? PhysicalShip => Station?.Ship;

	/// <summary>
	/// Gets the StasisSpawner to which the station is attached, if any.
	/// </summary>
	public StasisSpawner? Spawner => StasisStation?.StasisSpawner;

	/// <summary>
	/// Gets the MetaShip to which the physical or stasis station is attached.
	/// </summary>
	public MetaShip MetaShip
	{
		get
		{
			if (Station == null)
			{
				return new MetaShip(StasisStation.StasisSpawner);
			}
			return new MetaShip(Station.Ship);
		}
	}

	/// <summary>
	/// Gets the unique ObjectID for the station's ship.
	/// </summary>
	public ObjectID StationID => Station?.Ship.UniqueID ?? StasisStation.StasisSpawner.ReservedObjectID;

	/// <summary>
	/// Gets the world-relative center of the station.
	/// </summary>
	public Vector2 DetWorldCenter => Station?.Ship.DetWorldCenter ?? StasisStation.StasisSpawner.Location;

	/// <summary>
	/// Gets whether the station is currently operating and can perform station services.
	/// </summary>
	public bool IsOperating => Station?.IsOperating ?? StasisStation.IsOperating;

	/// <summary>
	/// Initializes a MetaSpaceStation for the specified SpaceStation.
	/// </summary>
	public MetaSpaceStation(SpaceStation station)
	{
		if (station == null)
		{
			throw new ArgumentNullException("station");
		}
		Station = station;
		StasisStation = null;
	}

	/// <summary>
	/// Initializes a new MetaSpaceStation for the specified StasisSpaceStation.
	/// </summary>
	public MetaSpaceStation(StasisSpaceStation stasisStation)
	{
		if (stasisStation == null)
		{
			throw new ArgumentNullException("stasisStation");
		}
		Station = null;
		StasisStation = stasisStation;
	}

	/// <summary>
	/// Returns the MissionList of missions provided by this station, if any.
	/// </summary>
	public MissionList? GetProvidedMissions()
	{
		if (Station == null)
		{
			return (StasisStation.StasisSpawner as StasisShipSpawner)?.GetStasisModule<AIStasisMissionProviderModule>()?.Missions;
		}
		return Station.Ship.AI?.GetProvidedMissions(null);
	}

	/// <summary>
	/// Returns the MetaSpaceStation attached to the specified ship, or null if there is none.
	/// </summary>
	public static MetaSpaceStation? GetStation(MetaShip ship, bool onlyOperating)
	{
		Ship physicalShip = ship.Ship;
		if (physicalShip != null)
		{
			SpaceStation physicalStation = SpaceStation.GetStation(physicalShip, onlyOperating);
			if (physicalStation == null)
			{
				return null;
			}
			return new MetaSpaceStation(physicalStation);
		}
		StasisSpaceStation stasisStation = StasisSpaceStation.GetStation(ship.Spawner, onlyOperating);
		if (stasisStation == null)
		{
			return null;
		}
		return new MetaSpaceStation(stasisStation);
	}

	public static implicit operator MetaSpaceStation(SpaceStation station)
	{
		return new MetaSpaceStation(station);
	}

	public static implicit operator MetaSpaceStation(StasisSpaceStation stasisStation)
	{
		return new MetaSpaceStation(stasisStation);
	}
}
