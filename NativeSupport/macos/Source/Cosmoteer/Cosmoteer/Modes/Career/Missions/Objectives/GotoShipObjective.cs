using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Geometry;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Modes.Career.Missions.Objectives;

/// <summary>
/// An objective to fly to a specific ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "GotoShip")]
internal class GotoShipObjective : Objective
{
	/// <summary>
	/// Spawns goto ship mission objectives.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "GotoShip")]
	[TrackMultipleReferences]
	[ReflectivePortableHashing(Explicit = true)]
	public class Spawner : ObjectiveSpawner
	{
		[Serialize]
		[PortableHash]
		public SpawnedObjectSearch DestinationShipTag;

		[Serialize(Optional = true)]
		[PortableHash]
		public SpawnedObjectSearch? DestinationShipAreaTag;

		[Serialize(Optional = true)]
		[PortableHash]
		public bool GetTierFromTierField;

		[Serialize(Optional = true)]
		[PortableHash]
		public bool InvertGoTo;

		[Serialize(Optional = true)]
		[PortableHash]
		public float? InvertGoToDistance;

		/// <summary>
		/// Reads a ParticleEffectRules from the specified node.
		/// </summary>
		[ObjectTextConstructor]
		public Spawner(ObjectTextSerializer s, IOTNode node)
		{
			s.ReflectiveRead(node, this);
			if (InvertGoTo && !InvertGoToDistance.HasValue)
			{
				throw new DeserializeException("Must have InvertGoToDistance if InvertGoTo is true");
			}
		}

		/// <summary>
		/// Creates and returns an objective defined by this spawner.
		/// </summary>
		protected override Objective? CreateObjectiveImpl(SimRoot sim, Mission mission, Rand rand, SpawnedObjectCollection objects, Vector2 loc, out bool invalid)
		{
			SimSpawner.SpawnedObject obj = objects.FindObject(DestinationShipTag, loc, rand);
			ObjectiveTargetShip ots = new ObjectiveTargetShip(sim.Game, sim.MapNode.UniqueID, obj.UniqueID.Value);
			GotoShipObjective ret = new GotoShipObjective(ots);
			if (DestinationShipAreaTag != null)
			{
				ret.POIDoodadID = objects.FindObject(DestinationShipAreaTag, loc, rand).UniqueID;
			}
			if (GetTierFromTierField && sim.Mode is CareerSimModeManager mode)
			{
				ret.Tier = mode.TierFields.GetTier(obj.Location.Center);
			}
			ret.InvertGoTo = InvertGoTo;
			ret.InvertGoToDistance = InvertGoToDistance;
			invalid = false;
			return ret;
		}
	}

	/// <summary>
	/// Gets the ship to which the player should fly.
	/// </summary>
	[Serialize]
	public ObjectiveTargetShip DestinationShip { get; private set; }

	/// <summary>
	/// Gets the ID of the point of interest doodad that indicates the approximate area of the target, or null if there is none.
	/// </summary>
	[Serialize(Optional = true)]
	public ObjectID? POIDoodadID { get; set; }

	/// <summary>
	/// Gets or sets the danger tier range for this objective.
	/// </summary>
	[Serialize(Optional = true)]
	public Range<int>? Tier { get; set; }

	/// <summary>
	/// Gets or sets if the go to objective is inverted
	/// </summary>
	[Serialize(Optional = true)]
	public bool InvertGoTo { get; set; }

	/// <summary>
	/// Gets or sets the distance to invert the go to objective
	/// </summary>
	[Serialize(Optional = true)]
	public float? InvertGoToDistance { get; set; }

	/// <summary>
	/// Gets the type name of this objective when used in scripts.
	/// </summary>
	public override string ScriptTypeName => "GotoShip";

	/// <summary>
	/// Creates a new objective that requires the player to fly to the specified ship.
	/// </summary>
	public GotoShipObjective(ObjectiveTargetShip destShip)
	{
		if (destShip == null)
		{
			throw new ArgumentNullException("destShip");
		}
		DestinationShip = destShip;
	}

	/// <summary>
	/// Generates the integrity hash for this objective.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		DestinationShip.GetIntegrityHash(iHash);
		POIDoodadID.GetValueOrDefault().GetIntegrityHash(iHash);
		(Tier?.Min ?? 0).GetIntegrityHash(iHash);
		(Tier?.Max ?? 0).GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Gets the level of danger expected for this objective, or null if it is unknown or not expected to be dangerous.
	/// </summary>
	public override Range<int>? GetTierRange(SimRoot curSim)
	{
		return Tier;
	}

	/// <summary>
	/// Returns whether the display line can be clicked by the player to focus on its location.
	/// </summary>
	public override bool CanFocusDisplayLine(GameRoot game)
	{
		if (!DestinationShip.CanFocus())
		{
			ObjectID? pOIDoodadID = POIDoodadID;
			if (pOIDoodadID.HasValue)
			{
				ObjectID id = pOIDoodadID.GetValueOrDefault();
				if (game.Sim.Doodads[id] is POIDoodad pOIDoodad)
				{
					return pOIDoodad.IsExplored;
				}
				return false;
			}
			return false;
		}
		return true;
	}

	/// <summary>
	/// Called when the player clicks on the display line to focus on its location.
	/// </summary>
	public override void OnDisplayLineFocused(GameRoot game)
	{
		if (DestinationShip.OnFocused())
		{
			return;
		}
		ObjectID? pOIDoodadID = POIDoodadID;
		if (pOIDoodadID.HasValue)
		{
			ObjectID id = pOIDoodadID.GetValueOrDefault();
			if (game.Sim.Doodads[id] is POIDoodad { IsExplored: not false } poi)
			{
				App.Audio.Play(GameApp.Rules.CareerMode.Gui.Missions.GoToMissionSound, AudioGroups.Interface);
				poi.FocusCamera(playSound: false);
			}
		}
	}

	/// <summary>
	/// Called while inactive to check to see if the objective and thus the mission has expired and should be removed from any list of available missions it is in.
	/// </summary>
	public override bool CheckExpired(GameRoot game)
	{
		if (Completion != CompletionState.Completed)
		{
			return !DestinationShip.IsAlive;
		}
		return false;
	}

	/// <summary>
	/// Returns the galaxy MapNode containing the location of this objective, or null if this objective doesn't have a location.
	/// </summary>
	public override MapNode GetFirstMapNode(GameRoot game)
	{
		return DestinationShip.MapNode;
	}

	/// <summary>
	/// Returns the circle approximately identifying the location of this objective within the current simulation, or null if
	/// either the objective doesn't have a location or its location is within a different simulation.
	/// </summary>
	public override Circle? GetAreaLocation(GameRoot game)
	{
		if (Completion != CompletionState.InProgress)
		{
			return null;
		}
		Ship ship = DestinationShip.TargetShip;
		if (ship != null && ship.IsWithinRadarOfLocalPlayer)
		{
			return ship.WorldBoundingCircle;
		}
		ObjectID? pOIDoodadID = POIDoodadID;
		if (pOIDoodadID.HasValue)
		{
			ObjectID id = pOIDoodadID.GetValueOrDefault();
			if (game.Sim.Doodads[id] is POIDoodad { IsExplored: not false, WorldLocation: var center } poi)
			{
				return new Circle(in center, poi.WorldUniformScale);
			}
		}
		return null;
	}

	/// <summary>
	/// Returns whether the specified ship is associated with this objective.
	/// </summary>
	public override bool IsShipAssociated(MetaShip ship)
	{
		if (Completion != CompletionState.InProgress)
		{
			return false;
		}
		return DestinationShip.TargetMetaShip == ship;
	}

	/// <summary>
	/// Returns whether the specified point of interest is associated with this objective.
	/// </summary>
	public override bool IsPOIAssociated(POIDoodad poi)
	{
		if (Completion == CompletionState.InProgress)
		{
			ObjectID uniqueID = poi.UniqueID;
			ObjectID? pOIDoodadID = POIDoodadID;
			if (!(uniqueID != pOIDoodadID))
			{
				Ship? targetShip = DestinationShip.TargetShip;
				if (targetShip != null && targetShip.IsWithinRadarOfLocalPlayer)
				{
					return false;
				}
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Puts any relevant named string arguments into the specified dictionary.
	/// </summary>
	public override void GetStringArgs(Dictionary<string, object?> args, GameRoot game)
	{
		base.GetStringArgs(args, game);
		args["dest_ship"] = DestinationShip.GetXmlTargetName(game.Sim);
	}

	/// <summary>
	/// Returns whether the mission should be acceptable by the player even if its prerequisites aren't satisfied.
	/// </summary>
	public override bool OverridePrereqs(GameRoot game)
	{
		if (base.OverridePrereqs(game))
		{
			return true;
		}
		Ship ship = DestinationShip.TargetShip;
		if (ship != null)
		{
			return IsWithinSightOfHumanPlayer(game, ship, deterministic: false);
		}
		return false;
	}

	/// <summary>
	/// Will be called when this objective should register any event handlers it needs with the specified game.
	/// </summary>
	protected override void RegisterEvents(GameRoot game, bool isLoading)
	{
		if (InvertGoTo)
		{
			Mission.Game.EventHub.Tick += OnSimTickInverted;
			game.SwitchedSimulation += OnSwitchedSimulation;
		}
		else
		{
			if (DestinationShip.TargetShip != null)
			{
				OnDestShipAdded(null, DestinationShip.TargetShip);
			}
			DestinationShip.ShipAdded += OnDestShipAdded;
			DestinationShip.ShipRemoved += OnDestShipRemoved;
		}
		DestinationShip.Killed += OnDestShipKilled;
		if (!isLoading && !DestinationShip.IsAlive)
		{
			OnDestShipKilled(null, null);
		}
	}

	/// <summary>
	/// Will be called when this objective should unregister any event handlers it has with the specified game.
	/// </summary>
	protected override void UnregisterEvents(GameRoot game)
	{
		DestinationShip.Killed -= OnDestShipKilled;
		if (InvertGoTo)
		{
			Mission.Game.EventHub.Tick -= OnSimTickInverted;
			game.SwitchedSimulation -= OnSwitchedSimulation;
			return;
		}
		DestinationShip.ShipAdded -= OnDestShipAdded;
		DestinationShip.ShipRemoved -= OnDestShipRemoved;
		if (DestinationShip.TargetShip != null)
		{
			OnDestShipRemoved(null, DestinationShip.TargetShip);
		}
	}

	/// <summary>
	/// Called when the destination ship has been added to the current simulation (or the current simulation has been switched to it).
	/// </summary>
	private void OnDestShipAdded(object? sender, Ship e)
	{
		if (Completion == CompletionState.InProgress)
		{
			Mission.Game.EventHub.Tick += OnSimTick;
		}
	}

	/// <summary>
	/// Called when the destination ship has been removed from the current simulation (or the current simulation has been switched from it).
	/// </summary>
	private void OnDestShipRemoved(object? sender, Ship e)
	{
		if (Completion == CompletionState.InProgress)
		{
			Mission.Game.EventHub.Tick -= OnSimTick;
		}
	}

	/// <summary>
	/// Called every simulation tick while the destination ship exists.
	/// </summary>
	private void OnSimTick(object? sender, SimRoot e)
	{
		if (IsWithinSightOfHumanPlayer(Mission.Game, DestinationShip.TargetShip, deterministic: true))
		{
			Mission.Game.EventHub.Tick -= OnSimTick;
			Complete();
		}
	}

	/// <summary>
	/// Called every simulation tick, for when the go to is inverted
	/// </summary>
	private void OnSimTickInverted(object? sender, SimRoot e)
	{
		if (!DestinationShip.IsAliveInCurrentNode)
		{
			Complete();
			return;
		}
		bool hasShipNear = false;
		foreach (Ship ship in Mission.Game.Sim.Ships.HumanPlayerSignificantShips)
		{
			_ = InvertGoToDistance.HasValue;
			if (DestinationShip.Location.Value.DistanceSquaredTo(ship.Location) < InvertGoToDistance.Value.Squared())
			{
				hasShipNear = true;
				break;
			}
		}
		if (!hasShipNear && Mission.Game.Sim.Ships.HumanPlayerSignificantShips.Any())
		{
			Complete();
		}
	}

	/// <summary>
	/// Returns whether the specified ship is within sight of a human player.
	/// </summary>
	private static bool IsWithinSightOfHumanPlayer(GameRoot game, Ship ship, bool deterministic)
	{
		foreach (int playerIndex in game.HumanPlayersIndexes)
		{
			int team = game.GetPlayerState(playerIndex, deterministic).Team;
			if (ship.IsWithinSightOfTeam(team))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Called when the destination ship has been killed.
	/// </summary>
	private void OnDestShipKilled(object? sender, EventArgs? e)
	{
		if (InvertGoTo)
		{
			Complete();
			return;
		}
		Mission.Game.EventHub.Tick -= OnSimTick;
		Fail();
	}

	/// <summary>
	/// Called when the game has been switched to a new star system.
	/// </summary>
	private void OnSwitchedSimulation(object? sender, EventArgs e)
	{
		if (Mission.Game.CurrentMapNode.UniqueID != DestinationShip.MapNodeID)
		{
			Complete();
		}
	}

	/// <summary>
	/// Fills the specified list with all of the completion lines that should be displayed.
	/// </summary>
	protected override void GetDisplayLinesImpl(List<DisplayLine> lines, GameRoot game, CompletionState parentState)
	{
		DisplayLine line = default;
		if (!InvertGoTo)
		{
			line.Text = Strings.KeyStringFmt("Objectives/GotoShipFmt", DestinationShip.GetXmlTargetName(game.Sim));
		}
		else
		{
			line.Text = Strings.KeyStringFmt("Objectives/GotoShipInvertedFmt", DestinationShip.GetXmlTargetName(game.Sim));
		}
		line.State = Completion;
		line.CanFocus = CanFocusDisplayLine;
		line.OnFocused = OnDisplayLineFocused;
		lines.Add(line);
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this objective.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 23875235;
	}
}
