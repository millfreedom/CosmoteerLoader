using System;
using Cosmoteer.Data;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Halfling.Events;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Modes.Career.Missions.Objectives;

/// <summary>
/// Encapsulates and tracks a reference to a target doodad of a mission objective.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class ObjectiveTargetDoodad<TDoodad> where TDoodad : Doodad
{
	[Serialize(Optional = true, OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	private ID<DoodadRules>? _cachedTargetTypeID;

	/// <summary>
	/// Gets the game instance that owns this ObjectiveTargetDoodad.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the CareerGameModeManager for the game.
	/// </summary>
	public CareerGameModeManager GameMode => (CareerGameModeManager)Game.Mode;

	/// <summary>
	/// Gets the map node ID of the simulation containing the target doodad.
	/// </summary>
	[Serialize(Read = false)]
	public ObjectID MapNodeID { get; private set; }

	/// <summary>
	/// Gets the galaxy MapNode containing the target doodad.
	/// </summary>
	public MapNode MapNode => Game.Map.Nodes[MapNodeID] ?? throw new InvalidOperationException($"Map node ID {MapNodeID} does not exist.");

	/// <summary>
	/// Gets the ID of the target doodad within its simulation.
	/// </summary>
	[Serialize(Read = false)]
	public ObjectID DoodadID { get; private set; }

	/// <summary>
	/// Returns whether the target doodad is still considered "alive", which is only true if it exists either physically or in stasis.
	/// This will always return true if the target doodad is in a different sim than the current.
	/// </summary>
	public bool IsAlive
	{
		get
		{
			if (Game.Sim == null)
			{
				return false;
			}
			if (Game.Sim.MapNode?.UniqueID != MapNodeID)
			{
				return true;
			}
			if (TargetDoodad == null)
			{
				return Game.Sim.Stasis.IsObjectIDInStasis(DoodadID);
			}
			return true;
		}
	}

	/// <summary>
	/// Gets the doodad being targeted. This will be null if the target doodad is dead, in stasis, or in another simulation.
	/// </summary>
	public TDoodad? TargetDoodad { get; private set; }

	/// <summary>
	/// Invoked when the target ship has been added to the current game simulation (or the current simulation has switched to the target's).
	/// </summary>
	public event EventHandler<TDoodad>? Added;

	/// <summary>
	/// Invoked when the target ship has been removed from the current game simulation (or the current simulation has switched from the target's).
	/// </summary>
	public event EventHandler<TDoodad>? Removed;

	/// <summary>
	/// Creates a new ObjectiveTargetDoodad that references the specified target IDs.
	/// </summary>
	public ObjectiveTargetDoodad(GameRoot game, ObjectID mapNodeID, ObjectID doodadID)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
		MapNodeID = mapNodeID;
		DoodadID = doodadID;
		WeakEventHandler.Subscribe<GameRoot, EventArgs>(game, "SwitchedSimulation", OnSwitchedSimulation);
		WeakEventHandler.Subscribe<GameRoot, EventArgs>(game, "SwitchingSimulation", OnSwitchingSimulation);
		if (game.Sim != null)
		{
			OnSwitchedSimulation(null, null);
		}
	}

	/// <summary>
	/// Creates a new ObjectiveTargetDoodad that references the specified doodad.
	/// </summary>
	public ObjectiveTargetDoodad(GameRoot game, TDoodad doodad)
		: this(game, doodad.Sim.MapNode.UniqueID, doodad.UniqueID)
	{
	}

	/// <summary>
	/// Reads an ObjectiveTargetDoodad from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected ObjectiveTargetDoodad(GenericSerialReader reader)
		: this(SerialState.CurrentOperation.GetCustomObject<GameRoot>(), reader.ReadFromPath<ObjectID>("MapNodeID"), reader.ReadFromPath<ObjectID>("DoodadID"))
	{
		reader.ReflectiveRead(this);
	}

	/// <summary>
	/// Generates the integrity hash for this ObjectiveTargetDoodad.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		MapNodeID.GetIntegrityHash(iHash);
		DoodadID.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Gets the name of the target doodad.
	/// </summary>
	public string GetTargetName(SimRoot curSim, bool useUndiscoveredName = false)
	{
		if (curSim == null)
		{
			throw new ArgumentNullException("curSim");
		}
		if (TargetDoodad != null)
		{
			if (!useUndiscoveredName)
			{
				return TargetDoodad.Rules.DescriptionKey?.Text ?? Strings.GetText("Misc/Unknown");
			}
			return TargetDoodad.Rules.UndiscoveredDescriptionKey?.Text ?? TargetDoodad.Rules.DescriptionKey?.Text ?? Strings.GetText("Misc/Unknown");
		}
		if (MapNodeID == Game.CurrentMapNode.UniqueID)
		{
			string stasisName = curSim.Stasis[DoodadID]?.ObjectName;
			if (stasisName != null)
			{
				return stasisName;
			}
		}
		ID<DoodadRules>? cachedTargetTypeID = _cachedTargetTypeID;
		if (cachedTargetTypeID.HasValue)
		{
			ID<DoodadRules> id = cachedTargetTypeID.GetValueOrDefault();
			DoodadRules dr = GameApp.Rules.GetDoodadRules(id);
			if (!useUndiscoveredName)
			{
				return dr.DescriptionKey?.Text ?? Strings.GetText("Misc/Unknown");
			}
			return dr.UndiscoveredDescriptionKey?.Text ?? dr.DescriptionKey?.Text ?? Strings.GetText("Misc/Unknown");
		}
		return Strings.GetText("Misc/Unknown");
	}

	/// <summary>
	/// Returns whether the player can focus on the targeted doodad.
	/// </summary>
	public bool CanFocus()
	{
		if (Game.CurrentMapNode.UniqueID != MapNodeID)
		{
			return true;
		}
		return TargetDoodad != null;
	}

	/// <summary>
	/// Focuses the player's view on the targeted doodad.
	/// </summary>
	/// <returns>Whether the focus was successful.</returns>
	public bool OnFocused()
	{
		if (Game.CurrentMapNode.UniqueID != MapNodeID)
		{
			MapNode.FocusCamera();
			return true;
		}
		TDoodad doodad = TargetDoodad;
		if (doodad != null)
		{
			doodad.FocusCamera();
			return true;
		}
		return false;
	}

	/// <summary>
	/// Called when the current simulation has been changed.
	/// </summary>
	private void OnSwitchedSimulation(object? sender, EventArgs? e)
	{
		if (Game.Sim.MapNode.UniqueID == MapNodeID)
		{
			Game.Sim.Doodads.Added += OnAnyDoodadAdded;
			Game.Sim.Doodads.Removed += OnAnyDoodadRemoved;
			if (Game.Sim[DoodadID] is TDoodad doodad)
			{
				OnTargetDoodadAdded(doodad);
			}
		}
	}

	/// <summary>
	/// Called when the current simulation is about to be changed.
	/// </summary>
	private void OnSwitchingSimulation(object? sender, EventArgs e)
	{
		if (Game.Sim != null && Game.Sim.MapNode.UniqueID == MapNodeID)
		{
			if (TargetDoodad != null)
			{
				OnTargetDoodadRemoved();
			}
			Game.Sim.Doodads.Added -= OnAnyDoodadAdded;
			Game.Sim.Doodads.Removed -= OnAnyDoodadRemoved;
		}
	}

	/// <summary>
	/// Called when any doodad has been added to the current simulation.
	/// </summary>
	private void OnAnyDoodadAdded(Doodad doodad)
	{
		if (doodad.UniqueID == DoodadID && doodad is TDoodad td)
		{
			OnTargetDoodadAdded(td);
		}
	}

	/// <summary>
	/// Called when any doodad has been removed from the current simulation.
	/// </summary>
	private void OnAnyDoodadRemoved(Doodad doodad)
	{
		if (doodad == TargetDoodad)
		{
			OnTargetDoodadRemoved();
		}
	}

	/// <summary>
	/// Called when the target doodad has been added to the current sim.
	/// </summary>
	private void OnTargetDoodadAdded(TDoodad doodad)
	{
		TargetDoodad = doodad;
		_cachedTargetTypeID = doodad.Rules.ID;
		Added?.Invoke(this, doodad);
	}

	/// <summary>
	/// Called when the target doodad has been removed from the current sim.
	/// </summary>
	private void OnTargetDoodadRemoved()
	{
		Removed?.Invoke(this, TargetDoodad);
		_cachedTargetTypeID = TargetDoodad.Rules.ID;
		TargetDoodad = null;
	}
}
