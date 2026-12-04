using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Modes.Career.Missions.Objectives;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.Doodads;

/// <summary>
/// Stores rules for a point of interest doodad.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "POI")]
[ReflectivePortableHashing(Explicit = true)]
internal class POIDoodadRules : DoodadRules
{
	/// <summary>
	/// Contains dynamic parameters for POI doodads.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	[SerialDerivedType(TypeName = "POI")]
	public class Parameters : DoodadParameters
	{
		/// <summary>
		/// Gets or sets whether the POI doodad will be automatically removed when it is seen by the player.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public bool AutoRemoveWhenDiscovered { get; set; }

		/// <summary>
		/// Gets or sets the object that, when discovered, will trigger automatic removal of the point of interest.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public SpawnedObjectSearch? AutoRemoveWhenTagDiscovered { get; set; }

		/// <summary>
		/// Gets or sets the object that, when destroyed, will trigger automatic removal of the point of interest.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public SpawnedObjectSearch? AutoRemoveWhenTagDestroyed { get; set; }

		/// <summary>
		/// Gets or sets the objects that, when destroyed, will trigger automatic removal of the point of interest.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public MultiSpawnedObjectSearch? AutoRemoveWhenTagsDestroyed { get; set; }

		/// <summary>
		/// Gets or sets whether the ring should only be rendered in the fog of war.
		/// </summary>
		[Serialize(Optional = true)]
		public bool ShowOnlyInFog
		{
			get;
			set
			{
				if (value != field)
				{
					field = value;
					ShowOnlyInFogChanged?.Invoke(this, EventArgs.Empty);
				}
			}
		}

		/// <summary>
		/// Gets or sets whether the point of interest has not yet been discovered,
		/// which will show a different icon.
		/// </summary>
		[Serialize(Optional = true)]
		public bool? Undiscovered { get; set; }

		/// <summary>
		/// Gets or sets whether the point of interest will be hidden if its sector is unexplored.
		/// </summary>
		[Serialize(Optional = true)]
		public bool HideIfUnexplored { get; set; }

		/// <summary>
		/// Invoked when the ShowOnlyInFog parameter is changed.
		/// </summary>
		public event EventHandler<EventArgs>? ShowOnlyInFogChanged;
	}

	[Serialize(Optional = true)]
	public ISprite? HudIcon;

	[Serialize(Optional = true)]
	public ISprite? UndiscoveredHudIcon;

	[Serialize(Optional = true)]
	public Color? OverrideHudIconColor;

	[Serialize(Optional = true)]
	public bool DefaultToUndiscovered;

	[Serialize(Optional = true)]
	public int IndicatorSort;

	/// <summary>
	/// Reads a POIDoodadRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	public POIDoodadRules(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
	}

	/// <summary>
	/// Returns whether a doodad of this type can be spawned directly into stasis using a stasis spawner.
	/// </summary>
	public override bool CanSpawnIntoStasis(DoodadParameters? parameters)
	{
		return false;
	}

	/// <summary>
	/// Reads a parameters object from the specified reader.
	/// </summary>
	public override Parameters ReadParameters(GenericSerialReader reader)
	{
		return reader.Read<Parameters>();
	}

	/// <summary>
	/// Spawns a doodad of this type into the specified simulation at the specified location.
	/// </summary>
	public override SimObject SpawnAt(SimRoot sim, Vector2 loc, Direction rot, Rand rand, DoodadParameters? parameters, SpawnedObjectCollection? spawnedObjects, byte[]? savedData, bool loadInstantly, ObjectID id = default(ObjectID), float scaleFactor = 1f, HashSet<ID<SimObjectSpawner>>? spawnTags = null)
	{
		Parameters p = (Parameters)parameters;
		POIDoodad doodad = CreateDoodad(loc, scaleFactor, (Parameters)parameters, id, _GetAutoRemoveWhenLandmarkDiscovered(), _GetAutoRemoveWhenShipsDestroyed(), spawnTags);
		sim.Doodads.Add(doodad);
		return doodad;
		ObjectID? _GetAutoRemoveWhenLandmarkDiscovered()
		{
			SpawnedObjectSearch search = p?.AutoRemoveWhenTagDiscovered;
			if (search != null)
			{
				return spawnedObjects.FindObject(search, loc, rand).UniqueID;
			}
			return null;
		}
		List<ObjectiveTargetShip>? _GetAutoRemoveWhenShipsDestroyed()
		{
			List<ObjectiveTargetShip> ret = null;
			SpawnedObjectSearch search = p?.AutoRemoveWhenTagDestroyed;
			if (search != null)
			{
				if (ret == null)
				{
					ret = new List<ObjectiveTargetShip>();
				}
				ret.Add(new ObjectiveTargetShip(sim.Game, sim.MapNode.UniqueID, spawnedObjects.FindObject(search, loc, rand).UniqueID.Value));
			}
			MultiSpawnedObjectSearch msearch = p?.AutoRemoveWhenTagsDestroyed;
			if (msearch != null)
			{
				if (ret == null)
				{
					ret = new List<ObjectiveTargetShip>();
				}
				foreach (SimSpawner.SpawnedObject so in spawnedObjects.FindObjects(msearch, loc, rand))
				{
					ret.Add(new ObjectiveTargetShip(sim.Game, sim.MapNode.UniqueID, so.UniqueID.Value));
				}
			}
			return ret;
		}
	}

	/// <summary>
	/// Creates a selection state that can be used to spawn doodads of this type.
	/// </summary>
	public override ISelectionState CreateSpawnerSelectionState(GameRoot game)
	{
		return new PlacePOIDoodadState(game, this);
	}

	/// <summary>
	/// Creates the actual POIDoodad instance.
	/// May be overridden to create subtype instances.
	/// </summary>
	protected virtual POIDoodad CreateDoodad(Vector2 loc, float scale, Parameters? parameters, ObjectID id, ObjectID? autoRemoveWhenLandmarkDiscovered, List<ObjectiveTargetShip>? autoRemoveWhenShipsDestroyed, HashSet<ID<SimObjectSpawner>>? spawnTags = null)
	{
		return new POIDoodad(this, loc, parameters, id, autoRemoveWhenLandmarkDiscovered, autoRemoveWhenShipsDestroyed, spawnTags);
	}
}
