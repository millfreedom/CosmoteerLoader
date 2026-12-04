using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Cosmoteer.Simulation.Stasis;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Special;

/// <summary>
/// A special ship component that gets attached to ships that function as interactive space stations.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Station")]
internal class SpaceStation : Landmark, IAvoidableDoodad
{
	private static readonly ConditionalWeakTable<SimRoot, List<MetaSpaceStation>> s_simStations = new ConditionalWeakTable<SimRoot, List<MetaSpaceStation>>();

	/// <summary>
	/// Gets or sets whether this space station is currently operating and can perform station services.
	/// </summary>
	[Serialize(Optional = true)]
	public bool IsOperating
	{
		get;
		set
		{
			field = value;
			if (Ship != null)
			{
				Ship.Weapons.SuppressAllWeapons = !value;
			}
		}
	}

	/// <summary>
	/// Gets whether the ship "ghost" should be displayed instead of the dot, or null to use the default behavior.
	/// </summary>
	public override bool? ShowGhost
	{
		get
		{
			if (!IsDiscovered)
			{
				return null;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets the color to use for the indicator, or null to use the default color.
	/// </summary>
	public override Color? IndicatorColor
	{
		get
		{
			if (Ship.IsEnemiesWithLocalPlayer)
			{
				return null;
			}
			return GameApp.Rules.Game.GameGui.ObjectIndicators.SpaceStationColor;
		}
	}

	/// <summary>
	/// Gets the circular area that ships should avoid.
	/// </summary>
	Circle IAvoidableDoodad.WorldCircle => Ship.DetWorldBoundingCircle.Inflate(GameApp.Rules.CareerMode.AIStationAvoidanceDistance);

	/// <summary>
	/// Gets the mass of this doodad.
	/// </summary>
	float IAvoidableDoodad.Mass => float.PositiveInfinity;

	/// <summary>
	/// Gets the velocity at which this doodad is moving.
	/// </summary>
	Vector2 IAvoidableDoodad.LinearVelocity => Ship.Physics.Body.LinearVelocity;

	/// <summary>
	/// Creates a new SpaceStation.
	/// </summary>
	public SpaceStation()
		: base(default(ID<DoodadRules>))
	{
	}

	/// <summary>
	/// Reads a new SpaceStation from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	public SpaceStation(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Copies the state of this SpecialShipComponent to any matching stasis components in the specified collection.
	/// </summary>
	public override void CopyToStasisComponents(IEnumerable<SceneComponent> components)
	{
		base.CopyToStasisComponents(components);
		foreach (StasisSpaceStation sss in components.OfType<StasisSpaceStation>())
		{
			sss.IsOperating = IsOperating;
		}
	}

	/// <summary>
	/// Copies the state of this SpecialShipComponent from any matching stasis components in the specified collection.
	/// </summary>
	public override void CopyFromStasisComponents(IEnumerable<SceneComponent> components)
	{
		base.CopyFromStasisComponents(components);
		foreach (StasisSpaceStation sss in components.OfType<StasisSpaceStation>())
		{
			IsOperating = sss.IsOperating;
		}
	}

	/// <summary>
	/// Returns whether this doodad matches any of the specified tags.
	/// </summary>
	bool IAvoidableDoodad.MatchesTags(HashSet<ID<SimObjectSpawner>>? tags)
	{
		if (tags != null && Ship.Tags != null)
		{
			return tags.Overlaps(Ship.Tags);
		}
		return false;
	}

	/// <summary>
	/// Returns all of the SpaceStations in the specified simulation.
	/// </summary>
	public static IEnumerable<MetaSpaceStation> GetStations(SimRoot sim, bool onlyOperating)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		if (s_simStations.TryGetValue(sim, out List<MetaSpaceStation> list))
		{
			if (onlyOperating)
			{
				return list.Where((MetaSpaceStation ss) => ss.IsOperating);
			}
			return list;
		}
		return Enumerable.Empty<MetaSpaceStation>();
	}

	/// <summary>
	/// Returns the number of SpaceStations in the specified simulation.
	/// </summary>
	public static int GetStationCount(SimRoot sim, bool onlyOperating)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		if (s_simStations.TryGetValue(sim, out List<MetaSpaceStation> list))
		{
			if (onlyOperating)
			{
				return Enumerable.Count(list, (MetaSpaceStation ss) => ss.IsOperating);
			}
			return list.Count;
		}
		return 0;
	}

	/// <summary>
	/// Returns the SpaceStation component attached to the specified ship, or null if there is none.
	/// </summary>
	public static SpaceStation? GetStation(Ship ship, bool onlyOperating)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		SpaceStation ss = Landmark.GetLandmark(ship) as SpaceStation;
		if (onlyOperating && (ss == null || !ss.IsOperating))
		{
			return null;
		}
		return ss;
	}

	/// <summary>
	/// Registers the specified StasisSpaceStation so that it can be retrieved with the Get*() static methods.
	/// </summary>
	public static void RegisterStasisStation(SimRoot sim, StasisSpaceStation stasisStation)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		if (stasisStation == null)
		{
			throw new ArgumentNullException("stasisStation");
		}
		if (!s_simStations.TryGetValue(sim, out List<MetaSpaceStation> list))
		{
			s_simStations.Add(sim, list = new List<MetaSpaceStation>());
		}
		list.Add(stasisStation);
	}

	/// <summary>
	/// Unregisters the specified StasisSpaceStation so that it will no longer be retrievable with the Get*() static methods.
	/// </summary>
	public static void UnregisterStasisStation(SimRoot sim, StasisSpaceStation stasisStation)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		if (stasisStation == null)
		{
			throw new ArgumentNullException("stasisStation");
		}
		if (!s_simStations.TryGetValue(sim, out List<MetaSpaceStation> list) || !list.Remove(stasisStation))
		{
			throw new InvalidOperationException("StasisSpaceStation wasn't registered to a SimRoot.");
		}
	}

	/// <summary>
	/// Called when this ShipComponent is about to be attached to a ship.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnShipComponentAttaching(Ship ship)
	{
		ship.Weapons.SuppressAllWeapons = !IsOperating;
	}

	/// <summary>
	/// Called when this ShipComponent has been detached from a ship.
	/// This method will be called after events are fired.
	/// </summary>
	protected override void OnShipComponentDetached(Ship ship)
	{
		ship.Weapons.SuppressAllWeapons = false;
	}

	/// <summary>
	/// Called when this SceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnComponentActivated2()
	{
		if (!s_simStations.TryGetValue(Sim, out List<MetaSpaceStation> list))
		{
			s_simStations.Add(Sim, list = new List<MetaSpaceStation>());
		}
		list.Add(this);
		Sim.Doodads.AddAvoidableDoodad(this);
	}

	/// <summary>
	/// Called when this SceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnComponentDeactivated2()
	{
		if (!s_simStations.TryGetValue(Sim, out List<MetaSpaceStation> list))
		{
			throw new InvalidOperationException("SpaceStation wasn't registered to a SimRoot.");
		}
		if (!list.Remove(this))
		{
			throw new InvalidOperationException("SpaceStation wasn't registered to a SimRoot.");
		}
		Sim.Doodads.RemoveAvoidableDoodad(this);
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		base.FixedUpdate(fixedUpdater, root);
		if (!IsOperating)
		{
			Circle radarCircle = new Circle(Ship.DetWorldCenter, GameApp.Rules.CareerMode.StationOperationalEnemyCheckDistance);
			if (!Sim.Ships.DetHasIntersectingWith(radarCircle, approximate: true, false, (Ship s) => s.IsEnemiesWith(Ship)) && !Sim.Stasis.DetHasSpawnersWithin(radarCircle, (StasisSpawner ss) => ss is StasisShipSpawner stasisShipSpawner && Ship.IsEnemiesWith(stasisShipSpawner.ObjectAllegiance)))
			{
				IsOperating = true;
			}
		}
	}
}
