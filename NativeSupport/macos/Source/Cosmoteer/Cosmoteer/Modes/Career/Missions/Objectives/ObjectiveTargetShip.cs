using System;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Stasis;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Modes.Career.Missions.Objectives;

/// <summary>
/// Encapsulates and tracks a reference to a target ship of a mission objective.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class ObjectiveTargetShip
{
	[Serialize(Optional = true, OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	private string? _cachedTargetName;

	[Serialize(Optional = true, OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	private int? _cachedTargetTier;

	[Serialize(Optional = true, OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	private int? _cachedTargetAllegiance;

	[Serialize(Optional = true, OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	private ID<FactionRules>? _cachedTargetOriginalFaction;

	[Serialize(Optional = true, OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	private int? _cachedTargetFame;

	[Serialize(Optional = true, OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	private int? _cachedTargetMaxFame;

	/// <summary>
	/// Gets the game instance that owns this ObjectiveTargetShip.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the CareerGameModeManager for the game.
	/// </summary>
	public CareerGameModeManager GameMode => (CareerGameModeManager)Game.Mode;

	/// <summary>
	/// Gets the map node ID of the simulation containing the target ship.
	/// </summary>
	[Serialize(Read = false)]
	public ObjectID MapNodeID { get; private set; }

	/// <summary>
	/// Gets the galaxy MapNode containing the target ship.
	/// </summary>
	public MapNode MapNode => Game.Map.Nodes[MapNodeID] ?? throw new InvalidOperationException($"Map node ID {MapNodeID} does not exist.");

	/// <summary>
	/// Gets the ID of the target ship within its simulation.
	/// </summary>
	[Serialize(Read = false)]
	public ObjectID ShipID { get; private set; }

	/// <summary>
	/// Returns whether the target ship is still considered "alive", which is only true if it exists (either physically or in stasis) AND it is significant.
	/// This will always return true if the target ship is in a different sim than the current.
	/// </summary>
	public bool IsAlive
	{
		get
		{
			if (Game.Sim == null)
			{
				return true;
			}
			if (ShipID != default(ObjectID) && Game.Sim.MapNode?.UniqueID != MapNodeID)
			{
				return true;
			}
			if (TargetShip == null)
			{
				return TargetSpawner != null;
			}
			return true;
		}
	}

	/// <summary>
	/// Returns if the target ship is dead or has surrendered, used for objectives that allow surrendering.
	/// </summary>
	[Serialize(Optional = true)]
	public bool HasSurrendered { get; private set; }

	/// <summary>
	/// Returns if the target ship is dead or has surrendered, used for objectives that allow surrendering.
	/// </summary>
	[Serialize(Optional = true)]
	public bool HasAcceptedPlayerSurrender { get; private set; }

	/// <summary>
	/// Returns whether the target ship is still considered "alive", which is only true if it exists (either physically or in stasis) AND it is significant.
	/// This will always return false if the target ship is in a different sim than the current.
	/// </summary>
	[MemberNotNullWhen(true, "Location")]
	public bool IsAliveInCurrentNode
	{
		[MemberNotNullWhen(true, "Location")]
		get
		{
			if (TargetShip == null)
			{
				return TargetSpawner != null;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets the ship being targeted. This will be null if the target ship is dead, in stasis, or in another simulation.
	/// </summary>
	public Ship? TargetShip { get; private set; }

	/// <summary>
	/// Gets or sets the StasisSpawner that will spawn the targeted ship. This will be null if the target is dead, spawned, or in another simulation.
	/// </summary>
	public StasisSpawner? TargetSpawner { get; private set; }

	/// <summary>
	/// Gets or sets the StasisSpawner that will spawn the targeted ship. This will be null if the target is dead, spawned, or in another simulation.
	/// </summary>
	public Vector2? Location
	{
		get
		{
			if (TargetShip != null)
			{
				return TargetShip.Location;
			}
			if (TargetSpawner != null)
			{
				return TargetSpawner.Location;
			}
			return null;
		}
	}

	/// <summary>
	/// Gets the MetaShip being targeted. This will be null if the target ship is dead or in another simulation.
	/// </summary>
	public MetaShip? TargetMetaShip
	{
		get
		{
			if (TargetShip != null)
			{
				return new MetaShip(TargetShip);
			}
			if (TargetSpawner != null)
			{
				return new MetaShip(TargetSpawner);
			}
			return null;
		}
	}

	/// <summary>
	/// Gets whether the target ship was killed by a human player.
	/// </summary>
	[Serialize(Optional = true, DefaultValue = true)]
	public bool KilledByHumanPlayer { get; private set; }

	/// <summary>
	/// Invoked when the target ship has been added to the current game simulation (or the current simulation has switched to the target's).
	/// </summary>
	public event EventHandler<Ship>? ShipAdded;

	/// <summary>
	/// Invoked when the target ship has been removed from the current game simulation (or the current simulation has switched from the target's).
	/// </summary>
	public event EventHandler<Ship>? ShipRemoved;

	/// <summary>
	/// Invoked when the target StasisSpawner has been added to the current game simulation (or the current simulation has switched to the target's).
	/// </summary>
	public event EventHandler<StasisSpawner>? SpawnerAdded;

	/// <summary>
	/// Invoked when the target StasisSpawner has been removed from the current game simulation (or the current simulation has switched from the target's).
	/// </summary>
	public event EventHandler<StasisSpawner>? SpawnerRemoved;

	/// <summary>
	/// Invoked when the target ship has been killed.
	/// </summary>
	public event EventHandler<EventArgs>? Killed;

	/// <summary>
	/// Invoked when when the index has been changed, and the ship has surrendered.
	/// </summary>
	public event EventHandler<EventArgs>? Surrendered;

	/// <summary>
	/// Invoked when when the index has been changed, and they have been surrendered to by the player.
	/// </summary>
	public event EventHandler<EventArgs>? SurrenderedTo;

	/// <summary>
	/// Creates a new ObjectiveTargetShip that references the specified target IDs.
	/// </summary>
	public ObjectiveTargetShip(GameRoot game, ObjectID mapNodeID, ObjectID shipID)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
		MapNodeID = mapNodeID;
		ShipID = shipID;
		WeakEventHandler.Subscribe<GameRoot, EventArgs>(game, "SwitchedSimulation", OnSwitchedSimulation);
		WeakEventHandler.Subscribe<GameRoot, EventArgs>(game, "SwitchingSimulation", OnSwitchingSimulation);
		if (game.Sim != null)
		{
			OnSwitchedSimulation(null, null);
		}
	}

	/// <summary>
	/// Creates a new ObjectiveTargetShip that references the specified ship.
	/// </summary>
	public ObjectiveTargetShip(GameRoot game, Ship ship)
		: this(game, ship.Sim.MapNode.UniqueID, ship.UniqueID)
	{
	}

	/// <summary>
	/// Creates a new ObjectiveTargetShip that references the specified ship.
	/// </summary>
	public ObjectiveTargetShip(SimRoot sim, MetaShip ship)
		: this(sim.Game, sim.MapNode.UniqueID, ship.UniqueID)
	{
	}

	/// <summary>
	/// Reads an ObjectiveTargetShip from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected ObjectiveTargetShip(GenericSerialReader reader)
		: this(SerialState.CurrentOperation.GetCustomObject<GameRoot>(), reader.ReadFromPath<ObjectID>("MapNodeID"), reader.ReadFromPath<ObjectID>("ShipID"))
	{
		reader.ReflectiveRead(this);
	}

	/// <summary>
	/// Generates the integrity hash for this ObjectiveTargetShip.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		MapNodeID.GetIntegrityHash(iHash);
		ShipID.GetIntegrityHash(iHash);
		KilledByHumanPlayer.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Gets the name of the target ship as a plain (non-XML) string.
	/// </summary>
	public string GetPlainTargetName(SimRoot curSim)
	{
		if (curSim == null)
		{
			throw new ArgumentNullException("curSim");
		}
		if (TargetShip != null)
		{
			return TargetShip.Metadata.PlainShipName;
		}
		if (MapNodeID == curSim.MapNode.UniqueID)
		{
			string stasisName = curSim.Stasis[ShipID]?.ObjectName;
			if (stasisName != null)
			{
				return stasisName;
			}
		}
		return _cachedTargetName ?? Strings.GetText("Misc/Unknown");
	}

	/// <summary>
	/// Gets the name of the target ship as an XML-safe string.
	/// </summary>
	public string GetXmlTargetName(SimRoot curSim)
	{
		return StringTools.EscapeForXml(GetPlainTargetName(curSim));
	}

	/// <summary>
	/// Gets the danger tier of the target ship, or null if it is unknown or it doesn't have one.
	/// </summary>
	public int? GetTargetTier(SimRoot curSim)
	{
		if (curSim == null)
		{
			throw new ArgumentNullException("curSim");
		}
		if (TargetShip != null)
		{
			return GetShipTier(TargetShip);
		}
		if (MapNodeID == curSim.MapNode.UniqueID)
		{
			int? num = curSim.Stasis[ShipID]?.ObjectTier;
			if (num.HasValue)
			{
				return num.GetValueOrDefault();
			}
		}
		return _cachedTargetTier;
	}

	/// <summary>
	/// Gets the allegiance of the target ship, or null if it is unknown or it doesn't have one.
	/// </summary>
	public int? GetTargetAllegiance(SimRoot curSim)
	{
		if (curSim == null)
		{
			throw new ArgumentNullException("curSim");
		}
		if (TargetShip != null)
		{
			return TargetShip.Metadata.PlayerIndex;
		}
		if (MapNodeID == curSim.MapNode.UniqueID)
		{
			int? num = curSim.Stasis[ShipID]?.ObjectAllegiance;
			if (num.HasValue)
			{
				return num.GetValueOrDefault();
			}
		}
		return _cachedTargetAllegiance;
	}

	/// <summary>
	/// Gets the original faction of the target ship, or null if it is unknown or it doesn't have one.
	/// </summary>
	public ID<FactionRules>? GetTargetOriginalFaction(SimRoot curSim)
	{
		if (curSim == null)
		{
			throw new ArgumentNullException("curSim");
		}
		return _cachedTargetOriginalFaction;
	}

	/// <summary>
	/// Outputs the target's fame reward information.
	/// </summary>
	public void GetTargetFameInfo(SimRoot curSim, out int fame, out int maxFame, bool applyDifficultyScaling)
	{
		if (curSim == null)
		{
			throw new ArgumentNullException("curSim");
		}
		if (!IsAlive)
		{
			fame = 0;
			maxFame = 0;
			return;
		}
		if (TargetShip != null)
		{
			if (curSim.Mode is CareerSimModeManager mode)
			{
				mode.GetShipFameInfo(TargetShip, out fame, out maxFame, applyDifficultyScaling);
				return;
			}
			fame = 0;
			maxFame = 0;
			return;
		}
		StasisSpawner ss = null;
		if (MapNodeID == curSim.MapNode.UniqueID)
		{
			ss = curSim.Stasis[ShipID];
		}
		fame = ss?.ObjectFame ?? _cachedTargetFame.GetValueOrDefault();
		if (applyDifficultyScaling && curSim.Mode is CareerSimModeManager mode2)
		{
			fame = (int)((float)fame * mode2.EconDifficulty.FameRewardFactor);
		}
		maxFame = ss?.ObjectMaxFame ?? _cachedTargetMaxFame.GetValueOrDefault();
	}

	/// <summary>
	/// Returns whether the player can focus on the targeted ship.
	/// </summary>
	public bool CanFocus()
	{
		if (Game.CurrentMapNode.UniqueID != MapNodeID)
		{
			return true;
		}
		Ship targetShip = TargetShip;
		if (targetShip != null && targetShip.IsWithinRadarOfLocalPlayer)
		{
			return true;
		}
		if (TargetSpawner != null)
		{
			StasisLandmark? landmark = StasisLandmark.GetLandmark(TargetSpawner);
			if (landmark != null && landmark.IsDiscovered)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Focuses the player's view on the targeted ship.
	/// </summary>
	/// <returns>Whether the focus was successful.</returns>
	public bool OnFocused()
	{
		if (Game.CurrentMapNode.UniqueID != MapNodeID)
		{
			MapNode.FocusCamera();
			return true;
		}
		Ship ship = TargetShip;
		if (ship != null && ship.IsWithinRadarOfLocalPlayer)
		{
			ship.FocusCamera();
			return true;
		}
		if (TargetSpawner != null)
		{
			StasisLandmark landmark = StasisLandmark.GetLandmark(TargetSpawner);
			if (landmark != null && landmark.IsDiscovered)
			{
				landmark.OnFocusClicked();
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Called when the current simulation has been changed.
	/// </summary>
	private void OnSwitchedSimulation(object? sender, EventArgs? e)
	{
		if (!(Game.Sim.MapNode.UniqueID == MapNodeID))
		{
			return;
		}
		WeakEventHandler.Subscribe<SimShipsManager, Ship>(Game.Sim.Ships, "Added", OnAnyShipAdded);
		WeakEventHandler.Subscribe<SimShipsManager, Ship>(Game.Sim.Ships, "Removed", OnAnyShipRemoved);
		Game.Sim.Stasis.RegisterSpawnerID(ShipID);
		WeakEventHandler.Subscribe<SimStasisManager, StasisSpawner>(Game.Sim.Stasis, "RegisteredSpawnerAdded", OnRegisteredSpawnerAdded);
		WeakEventHandler.Subscribe<SimStasisManager, StasisSpawner>(Game.Sim.Stasis, "RegisteredSpawnerRemoved", OnRegisteredAnySpawnerRemoved);
		if (Game.Sim[ShipID] is Ship ship && IsShipAlive(ship))
		{
			OnTargetShipAdded(ship);
		}
		StasisSpawner spawner = Game.Sim.Stasis[ShipID];
		if (spawner != null)
		{
			OnTargetSpawnerAdded(spawner);
		}
		if (TargetShip == null && TargetSpawner == null && SerialState.CurrentOperation == null)
		{
			Game.Sim.EnqueueDeterministic(default, () =>
			{
				Killed?.Invoke(this, EventArgs.Empty);
			});
		}
	}

	/// <summary>
	/// Called when the current simulation is about to be changed.
	/// </summary>
	private void OnSwitchingSimulation(object? sender, EventArgs e)
	{
		if (Game.Sim != null && Game.Sim.MapNode.UniqueID == MapNodeID)
		{
			if (TargetShip != null)
			{
				OnTargetShipRemoved();
			}
			if (TargetSpawner != null)
			{
				OnTargetSpawnerRemoved();
			}
			WeakEventHandler.Unsubscribe<SimShipsManager, Ship>(Game.Sim.Ships, "Added", OnAnyShipAdded);
			WeakEventHandler.Unsubscribe<SimShipsManager, Ship>(Game.Sim.Ships, "Removed", OnAnyShipRemoved);
			WeakEventHandler.Unsubscribe<SimStasisManager, StasisSpawner>(Game.Sim.Stasis, "RegisteredSpawnerAdded", OnRegisteredSpawnerAdded);
			WeakEventHandler.Unsubscribe<SimStasisManager, StasisSpawner>(Game.Sim.Stasis, "RegisteredSpawnerRemoved", OnRegisteredAnySpawnerRemoved);
			Game.Sim.Stasis.UnregisterSpawnerID(ShipID);
		}
	}

	/// <summary>
	/// Called when any ship has been added to the current simulation.
	/// </summary>
	private void OnAnyShipAdded(object? sender, Ship ship)
	{
		if (ship.UniqueID == ShipID && IsShipAlive(ship))
		{
			OnTargetShipAdded(ship);
		}
	}

	/// <summary>
	/// Called when any ship has been removed from the current simulation.
	/// </summary>
	private void OnAnyShipRemoved(object? sender, Ship ship)
	{
		if (ship != TargetShip)
		{
			return;
		}
		OnTargetShipRemoved();
		ActionSourcePlayer sourcePlayer = Game.Sim.CurrentActionSourcePlayer;
		bool humanPlayer = sourcePlayer != null && GameMode.IsHumanPlayerIndex(sourcePlayer.PlayerId);
		Game.Sim.EnqueueDeterministic(default, () =>
		{
			if (!IsAlive)
			{
				KilledByHumanPlayer = humanPlayer;
				Killed?.Invoke(this, EventArgs.Empty);
			}
		});
	}

	/// <summary>
	/// Called when any registered StasisSpawner has been added to the current simulation.
	/// </summary>
	private void OnRegisteredSpawnerAdded(object? sender, StasisSpawner spawner)
	{
		if (spawner.ReservedObjectID == ShipID)
		{
			OnTargetSpawnerAdded(spawner);
		}
	}

	/// <summary>
	/// Called when any registered StasisSpawner has been removed from the current simulation.
	/// </summary>
	private void OnRegisteredAnySpawnerRemoved(object? sender, StasisSpawner spawner)
	{
		if (spawner != TargetSpawner)
		{
			return;
		}
		OnTargetSpawnerRemoved();
		ActionSourcePlayer sourcePlayer = Game.Sim.CurrentActionSourcePlayer;
		bool humanPlayer = sourcePlayer != null && GameMode.IsHumanPlayerIndex(sourcePlayer.PlayerId);
		Game.Sim.EnqueueDeterministic(default, () =>
		{
			if (!IsAlive)
			{
				KilledByHumanPlayer = humanPlayer;
				Killed?.Invoke(this, EventArgs.Empty);
			}
		});
	}

	/// <summary>
	/// Called when the target ship has been added to the current sim.
	/// </summary>
	private void OnTargetShipAdded(Ship ship)
	{
		TargetShip = ship;
		_cachedTargetName = ship.Metadata.PlainShipName;
		_cachedTargetTier = GetShipTier(ship);
		_cachedTargetAllegiance = ship.Metadata.PlayerIndex;
		ID<FactionRules>? cachedTargetOriginalFaction = _cachedTargetOriginalFaction;
		if (!cachedTargetOriginalFaction.HasValue)
		{
			_cachedTargetOriginalFaction = FactionRules.GetShipFaction(ship)?.ID;
		}
		if (GameMode.SimMode.SurrenderedAIs.Contains(ShipID))
		{
			HasSurrendered = true;
		}
		if (GameMode.SimMode.SurrenderedToAIs.Contains(ShipID))
		{
			HasAcceptedPlayerSurrender = true;
		}
		if (Game.Sim.Mode is CareerSimModeManager mode)
		{
			mode.GetShipFameInfo(ship, out var fame, out var maxFame, applyDifficultyScaling: false);
			_cachedTargetFame = fame;
			_cachedTargetMaxFame = maxFame;
		}
		WeakEventHandler.Subscribe<PartsManager, EventArgs>(ship.Parts, "PartsChanged", OnTargetShipChanged);
		WeakEventHandler.Subscribe<ShipMetadata, ValueChangedEventArgs<int>>(ship.Metadata, "PlayerIndexChanged", OnTargetShipChanged);
		ShipAdded?.Invoke(this, ship);
	}

	/// <summary>
	/// Called when the target ship has been removed from the current sim.
	/// </summary>
	private void OnTargetShipRemoved()
	{
		ShipRemoved?.Invoke(this, TargetShip);
		WeakEventHandler.Unsubscribe<PartsManager, EventArgs>(TargetShip.Parts, "PartsChanged", OnTargetShipChanged);
		WeakEventHandler.Unsubscribe<ShipMetadata, ValueChangedEventArgs<int>>(TargetShip.Metadata, "PlayerIndexChanged", OnTargetShipChanged);
		_cachedTargetName = TargetShip.Metadata.PlainShipName;
		int? cachedTargetTier = _cachedTargetTier;
		if (!cachedTargetTier.HasValue)
		{
			_cachedTargetTier = GetShipTier(TargetShip);
		}
		_cachedTargetAllegiance = TargetShip.Metadata.PlayerIndex;
		ID<FactionRules>? cachedTargetOriginalFaction = _cachedTargetOriginalFaction;
		if (!cachedTargetOriginalFaction.HasValue)
		{
			_cachedTargetOriginalFaction = FactionRules.GetShipFaction(TargetShip)?.ID;
		}
		if (Game.Sim.Mode is CareerSimModeManager mode)
		{
			mode.GetShipFameInfo(TargetShip, out var fame, out var maxFame, applyDifficultyScaling: false);
			_cachedTargetFame = fame;
			_cachedTargetMaxFame = maxFame;
		}
		TargetShip = null;
	}

	/// <summary>
	/// Called when the target StasisSpawner has been added to the current sim.
	/// </summary>
	private void OnTargetSpawnerAdded(StasisSpawner spawner)
	{
		TargetSpawner = spawner;
		_cachedTargetName = spawner.ObjectName;
		_cachedTargetTier = spawner.ObjectTier;
		_cachedTargetAllegiance = spawner.ObjectAllegiance;
		ID<FactionRules>? cachedTargetOriginalFaction = _cachedTargetOriginalFaction;
		if (!cachedTargetOriginalFaction.HasValue)
		{
			_cachedTargetOriginalFaction = FactionRules.GetFaction(spawner.ObjectAllegiance)?.ID;
		}
		_cachedTargetFame = spawner.ObjectFame;
		_cachedTargetMaxFame = spawner.ObjectMaxFame;
		SpawnerAdded?.Invoke(this, spawner);
	}

	/// <summary>
	/// Called when the target spawner has been removed from the current sim.
	/// </summary>
	private void OnTargetSpawnerRemoved()
	{
		SpawnerRemoved?.Invoke(this, TargetSpawner);
		_cachedTargetName = TargetSpawner.ObjectName;
		_cachedTargetTier = TargetSpawner.ObjectTier;
		_cachedTargetAllegiance = TargetSpawner.ObjectAllegiance;
		ID<FactionRules>? cachedTargetOriginalFaction = _cachedTargetOriginalFaction;
		if (!cachedTargetOriginalFaction.HasValue)
		{
			_cachedTargetOriginalFaction = FactionRules.GetFaction(TargetSpawner.ObjectAllegiance)?.ID;
		}
		_cachedTargetFame = TargetSpawner.ObjectFame;
		_cachedTargetMaxFame = TargetSpawner.ObjectMaxFame;
		TargetSpawner = null;
	}

	/// <summary>
	/// Called when the target ship's parts or allegiance has changed.
	/// </summary>
	private void OnTargetShipChanged(object? sender, EventArgs e)
	{
		if (!IsShipAlive(TargetShip))
		{
			OnTargetShipRemoved();
			ActionSourcePlayer sourcePlayer = Game.Sim.CurrentActionSourcePlayer;
			KilledByHumanPlayer = sourcePlayer != null && GameMode.IsHumanPlayerIndex(sourcePlayer.PlayerId);
			Killed?.Invoke(this, EventArgs.Empty);
			ShipID = default;
		}
		if (!HasSurrendered && GameMode.SimMode.SurrenderedAIs.Contains(ShipID))
		{
			HasSurrendered = true;
			Surrendered?.Invoke(this, EventArgs.Empty);
		}
		if (!HasAcceptedPlayerSurrender && GameMode.SimMode.SurrenderedToAIs.Contains(ShipID))
		{
			HasAcceptedPlayerSurrender = true;
			SurrenderedTo?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Returns whether the specified ship should be considered to be "alive".
	/// </summary>
	private static bool IsShipAlive(Ship ship)
	{
		if (ship.IsSignificant)
		{
			return !ship.IsJunk;
		}
		return false;
	}

	/// <summary>
	/// Returns the challenge tier for the specified ship.
	/// </summary>
	private int? GetShipTier(Ship ship)
	{
		if (ship.SpecialStasisHandler is StasisShipSpawner.StasisHandler handler)
		{
			ID<BuiltinShipRules> id = handler.OriginalSpawner.ShipID;
			return GameApp.Rules.BuiltinShips[id].Tier;
		}
		return GameMode.GetEstimatedTier(ship.DifficultyValue);
	}
}
