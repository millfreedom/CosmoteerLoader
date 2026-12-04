using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Localization;
using Cosmoteer.Simulation.Stasis;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.Doodads;

/// <summary>
/// The base class for different types of doodads.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, ValueFieldName = "")]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class DoodadRules
{
	[Serialize]
	[PortableHash]
	public ID<DoodadRules> ID;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<DoodadRules>[]? OtherIDs;

	[Serialize(Optional = true)]
	public ISprite? Icon;

	[Serialize(Optional = true)]
	public KeyString? DescriptionKey;

	[Serialize(Optional = true)]
	public KeyString? UndiscoveredDescriptionKey;

	[Serialize]
	public KeyString CategoryKey;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool HideInCreativeMode;

	[Serialize(Optional = true)]
	[PortableHash]
	public float SpawnRadius;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<SimObjectSpawner>>? Tags;

	/// <summary>
	/// Gets whether this doodad type supports asynchronous spawning.
	/// </summary>
	public virtual bool SupportsAsyncSpawning => false;

	/// <summary>
	/// Reads a DoodadRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected DoodadRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		int dotIndex = ID.ToString().IndexOf('.');
		if (dotIndex < 1 || dotIndex >= ID.ToString().Length - 1)
		{
			throw new Exception($"Doodad ID '{ID}' must be in the form of 'author_name.doodad_name'.");
		}
		Dictionary<ID<DoodadRules>, DoodadRules> rulesById = SerialState.CurrentOperation.GetCustomObject<Dictionary<ID<DoodadRules>, DoodadRules>>();
		lock (rulesById)
		{
			rulesById.Add(ID, this);
			if (OtherIDs != null)
			{
				ID<DoodadRules>[] otherIDs = OtherIDs;
				foreach (ID<DoodadRules> id in otherIDs)
				{
					rulesById.Add(id, this);
				}
			}
		}
	}

	/// <summary>
	/// Reads a parameters object from the specified reader.
	/// </summary>
	public virtual DoodadParameters? ReadParameters(GenericSerialReader reader)
	{
		return null;
	}

	/// <summary>
	/// Returns whether a doodad of this type can be spawned directly into stasis using a stasis spawner.
	/// </summary>
	public abstract bool CanSpawnIntoStasis(DoodadParameters? parameters);

	/// <summary>
	/// Creates and returns any special components that should be added to the StasisSpawner's SceneNode.
	/// </summary>
	public virtual IEnumerable<SceneComponent> CreateStasisSpawnerComponents(SimRoot sim, StasisDoodadSpawner spawner, DoodadParameters? parameters)
	{
		return Enumerable.Empty<SceneComponent>();
	}

	/// <summary>
	/// Spawns a doodad of this type into the specified simulation at the specified location.
	/// </summary>
	public abstract SimObject? SpawnAt(SimRoot sim, Vector2 loc, Direction rot, Rand rand, DoodadParameters? parameters, SpawnedObjectCollection? spawnedObjects, byte[]? savedData, bool loadInstantly, ObjectID id = default(ObjectID), float scaleFactor = 1f, HashSet<ID<SimObjectSpawner>>? tags = null);

	/// <summary>
	/// Starts an asynchronous spawn, returning the object that should be passed to FinishAsyncSpawn().
	/// </summary>
	public virtual object StartAsyncSpawn(SimRoot sim, Vector2 loc, Direction rot, Rand rand, DoodadParameters? parameters, byte[]? savedData, bool loadInstantly, ObjectID id = default(ObjectID), float scaleFactor = 1f)
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Needs to be called to finish an asynchronous spawn operation.
	/// </summary>
	/// <param name="asyncSpawnObj">The object returned from StartAsyncSpawn().</param>
	public virtual SimObject? FinishAsyncSpawn(object asyncSpawnObj, SimRoot sim, Vector2 loc, Direction rot, Rand rand, DoodadParameters? parameters, bool loadInstantly, float scaleFactor = 1f, HashSet<ID<SimObjectSpawner>>? tags = null)
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Creates a selection state that can be used to spawn doodads of this type.
	/// </summary>
	public abstract ISelectionState CreateSpawnerSelectionState(GameRoot game);

	/// <summary>
	/// Configures any alt-click behavior for this doodad's button.
	/// </summary>
	public virtual void ConfigureAltClick(GameRoot game, SelectableButton btn)
	{
	}

	public HashSet<ID<SimObjectSpawner>>? MergeExtraSpawnTags(HashSet<ID<SimObjectSpawner>>? spawnTags)
	{
		if (spawnTags == null && Tags == null)
		{
			return null;
		}
		if (Tags == null)
		{
			return spawnTags;
		}
		if (spawnTags == null)
		{
			return Tags;
		}
		HashSet<ID<SimObjectSpawner>> combinedSpawnTags = new HashSet<ID<SimObjectSpawner>>(spawnTags);
		combinedSpawnTags.UnionWith(Tags);
		return combinedSpawnTags;
	}
}
