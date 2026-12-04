using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.AI;
using Cosmoteer.Ships.AI.CommsModules;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Cosmoteer.Simulation.Stasis;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Missions.Objectives;

/// <summary>
/// An objective that requires the player to contact a ship/station to receive the mission rewards.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ReceiveRewards")]
internal class ReceiveRewardsObjective : Objective
{
	/// <summary>
	/// Spawns receive rewards mission objectives.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "ReceiveRewards")]
	[TrackMultipleReferences]
	[ReflectivePortableHashing(Explicit = true)]
	public class Spawner : ObjectiveSpawner
	{
		[Serialize(Optional = true)]
		[PortableHash]
		public SpawnedObjectSearch? ContactShipTag;

		[Serialize(Optional = true)]
		[PortableHash]
		public SpawnedObjectSearch? ContactShipAreaTag;

		/// <summary>
		/// Creates and returns an objective defined by this spawner.
		/// </summary>
		protected override Objective? CreateObjectiveImpl(SimRoot sim, Mission mission, Rand rand, SpawnedObjectCollection objects, Vector2 loc, out bool invalid)
		{
			ReceiveRewardsObjective ret;
			if (ContactShipTag != null)
			{
				SimSpawner.SpawnedObject obj = objects.FindObject(ContactShipTag, loc, rand);
				ObjectiveTargetShip ots = new ObjectiveTargetShip(sim.Game, sim.MapNode.UniqueID, obj.UniqueID.Value);
				ret = new ReceiveRewardsObjective(ots);
			}
			else
			{
				ret = new ReceiveRewardsObjective(sim.MapNode.UniqueID);
			}
			if (ContactShipAreaTag != null)
			{
				ret.POIDoodadID = objects.FindObject(ContactShipAreaTag, loc, rand).UniqueID;
			}
			invalid = false;
			return ret;
		}
	}

	private static readonly ConditionalWeakTable<Mission, List<ReceiveRewardsObjective>> s_objectivesByMission = new ConditionalWeakTable<Mission, List<ReceiveRewardsObjective>>();

	/// <summary>
	/// Gets the ships that the player may contact to receive the rewards.
	/// </summary>
	[Serialize(Optional = true)]
	public ObjectiveTargetShip? ContactShip { get; private set; }

	/// <summary>
	/// Gets the ID of the map node in which the player may receive rewards from any station, or null if they can receive rewards from any station in the whole galaxy.
	/// </summary>
	[Serialize(Optional = true)]
	public ObjectID? ContactNodeID { get; private set; }

	/// <summary>
	/// Gets the ID of the point of interest doodad that indicates the approximate area of the target, or null if there is none.
	/// </summary>
	[Serialize(Optional = true)]
	public ObjectID? POIDoodadID { get; set; }

	/// <summary>
	/// Gets the type name of this objective when used in scripts.
	/// </summary>
	public override string ScriptTypeName => "ReceiveRewards";

	/// <summary>
	/// Creates a new objective that requires the player to contact the specified ship to receive the mission rewards.
	/// </summary>
	public ReceiveRewardsObjective(ObjectiveTargetShip contactShip)
	{
		if (contactShip == null)
		{
			throw new ArgumentNullException("contactShip");
		}
		ContactShip = contactShip;
	}

	/// <summary>
	/// Creates a new objective that requires the player to contact any station in the specified system to receive the mission rewards.
	/// </summary>
	public ReceiveRewardsObjective(ObjectID contactNodeID)
	{
		ContactNodeID = contactNodeID;
	}

	/// <summary>
	/// Generates the integrity hash for this objective.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		if (ContactShip != null)
		{
			ContactShip.GetIntegrityHash(iHash);
		}
		else
		{
			0.GetIntegrityHash(iHash);
		}
		ContactNodeID.GetValueOrDefault().GetIntegrityHash(iHash);
		POIDoodadID.GetValueOrDefault().GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Gets the level of danger expected for this objective, or null if it is unknown or not expected to be dangerous.
	/// </summary>
	public override Range<int>? GetTierRange(SimRoot curSim)
	{
		return null;
	}

	/// <summary>
	/// Called while inactive to check to see if the objective and thus the mission has expired and should be removed from any list of available missions it is in.
	/// </summary>
	public override bool CheckExpired(GameRoot game)
	{
		if (Completion != CompletionState.Completed)
		{
			ObjectiveTargetShip contactShip = ContactShip;
			if (contactShip != null)
			{
				return !contactShip.IsAlive;
			}
			return false;
		}
		return false;
	}

	/// <summary>
	/// Returns the galaxy MapNode containing the location of this objective, or null if this objective doesn't have a location.
	/// </summary>
	public override MapNode? GetFirstMapNode(GameRoot game)
	{
		if (ContactShip != null)
		{
			return ContactShip.MapNode;
		}
		ObjectID? contactNodeID = ContactNodeID;
		if (contactNodeID.HasValue)
		{
			ObjectID nodeID = contactNodeID.GetValueOrDefault();
			return game.Map.Nodes[nodeID];
		}
		return null;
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
		Ship ship = ContactShip?.TargetShip;
		if (ship != null && ship.IsWithinRadarOfLocalPlayer)
		{
			return ship.WorldBoundingCircle;
		}
		StasisSpawner ss = ContactShip?.TargetSpawner;
		if (ss != null && StasisLandmark.GetLandmark(ss) != null)
		{
			return new Circle(ss.Location, 0f);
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
	/// Returns whether missions with this objective should be prioritized on the HUD.
	/// </summary>
	public override bool PrioritizeOnHud(GameRoot game)
	{
		return true;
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
		if (ContactShip != null)
		{
			return ContactShip.TargetMetaShip == ship;
		}
		ObjectID? contactNodeID = ContactNodeID;
		if (contactNodeID.HasValue)
		{
			ObjectID nodeID = contactNodeID.GetValueOrDefault();
			MetaFtlGate? gate = MetaFtlGate.GetGate(ship);
			if (gate.HasValue && gate.GetValueOrDefault().DestinationNode?.UniqueID == nodeID)
			{
				return true;
			}
			ObjectID value = nodeID;
			ObjectID? objectID = Mission?.Game.CurrentMapNode.UniqueID;
			if (value == objectID)
			{
				MetaSpaceStation? station = MetaSpaceStation.GetStation(ship, onlyOperating: true);
				if (station.HasValue)
				{
					MetaSpaceStation station2 = station.GetValueOrDefault();
					Ship? physicalShip = station2.PhysicalShip;
					if (physicalShip != null && physicalShip.AI?.CommsModules.Exists((AICommsModule m) => m is AIMissionProviderModule) == true)
					{
						return true;
					}
					if (station2.Spawner is StasisShipSpawner spawner)
					{
						ID<ShipAIRules>? aI = spawner.AI;
						if (aI.HasValue)
						{
							ID<ShipAIRules> aiID = aI.GetValueOrDefault();
							if (GameApp.Rules.ShipAIs[aiID].CommsModules.Exists((AICommsModuleRules m) => m is AIMissionProviderModuleRules))
							{
								return true;
							}
						}
					}
				}
			}
		}
		return false;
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
				ObjectiveTargetShip? contactShip = ContactShip;
				if (contactShip != null && contactShip.TargetShip?.IsWithinRadarOfLocalPlayer == true)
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
		if (ContactShip != null)
		{
			args["contact_ship"] = ContactShip.GetXmlTargetName(game.Sim);
		}
		ObjectID? contactNodeID = ContactNodeID;
		if (contactNodeID.HasValue)
		{
			ObjectID nodeID = contactNodeID.GetValueOrDefault();
			args["contact_node"] = game.Map.Nodes[nodeID].Name;
		}
	}

	/// <summary>
	/// Returns whether the mission should be acceptable by the player even if its prerequisites aren't satisfied.
	/// </summary>
	public override bool OverridePrereqs(GameRoot game)
	{
		return true;
	}

	/// <summary>
	/// Marks all ReceiveRewardsObjectives for the specified mission as completed.
	/// </summary>
	public static void MarkObjectivesCompleted(Mission m)
	{
		if (m == null)
		{
			throw new ArgumentNullException("m");
		}
		if (s_objectivesByMission.TryGetValue(m, out List<ReceiveRewardsObjective> list))
		{
			for (int i = 0; i < list.Count; i++)
			{
				list[i].Complete();
			}
		}
	}

	/// <summary>
	/// Returns whether the display line can be clicked by the player to focus on its location.
	/// </summary>
	public override bool CanFocusDisplayLine(GameRoot game)
	{
		if (ContactShip == null || !ContactShip.CanFocus())
		{
			ObjectID? pOIDoodadID = POIDoodadID;
			if (pOIDoodadID.HasValue)
			{
				ObjectID id = pOIDoodadID.GetValueOrDefault();
				if (game.Sim.Doodads[id] is POIDoodad { IsExplored: not false })
				{
					goto IL_005e;
				}
			}
			return ContactNodeID.HasValue;
		}
		goto IL_005e;
		IL_005e:
		return true;
	}

	/// <summary>
	/// Called when the player clicks on the display line to focus on its location.
	/// </summary>
	public override void OnDisplayLineFocused(GameRoot game)
	{
		if (ContactShip != null)
		{
			if (ContactShip.OnFocused())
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
		else
		{
			ObjectID? pOIDoodadID = ContactNodeID;
			if (pOIDoodadID.HasValue)
			{
				ObjectID nodeID = pOIDoodadID.GetValueOrDefault();
				App.Audio.Play(GameApp.Rules.CareerMode.Gui.Missions.GoToMissionSound, AudioGroups.Interface);
				game.Map.Nodes[nodeID].FocusCamera(playSound: false);
			}
		}
	}

	/// <summary>
	/// Will be called when this objective should register any event handlers it needs with the specified game.
	/// </summary>
	protected override void RegisterEvents(GameRoot game, bool isLoading)
	{
		List<ReceiveRewardsObjective> list = s_objectivesByMission.GetValue(Mission, (Mission _) => new List<ReceiveRewardsObjective>());
		list.Add(this);
		if (ContactShip == null)
		{
			(ObjectID, ObjectID)? spawnedAt = Mission.SpawnedAt;
			if (spawnedAt.HasValue)
			{
				(ObjectID, ObjectID) spawnedAt2 = spawnedAt.GetValueOrDefault();
				ContactShip = new ObjectiveTargetShip(game, spawnedAt2.Item1, spawnedAt2.Item2);
			}
		}
		if (ContactShip != null)
		{
			ContactShip.ShipAdded += OnContactShipAdded;
			ContactShip.ShipRemoved += OnContactShipRemoved;
			if (ContactShip.TargetShip != null)
			{
				OnContactShipAdded(null, ContactShip.TargetShip);
			}
			ContactShip.Killed += OnContactShipKilled;
			if (!isLoading && !ContactShip.IsAlive)
			{
				OnContactShipKilled(null, null);
			}
		}
		else if (ContactNodeID.HasValue)
		{
			game.SwitchingSimulation += OnSwitchingSimulation;
			game.SwitchedSimulation += OnSwitchedSimulation;
			OnSwitchedSimulation(null, EventArgs.Empty);
		}
		else
		{
			((CareerGameModeManager)game.Mode).GameGlobalPendingRewards.AddMission(Mission);
		}
	}

	/// <summary>
	/// Will be called when this objective should unregister any event handlers it has with the specified game.
	/// </summary>
	protected override void UnregisterEvents(GameRoot game)
	{
		if (ContactShip != null)
		{
			ContactShip.Killed -= OnContactShipKilled;
			ContactShip.ShipAdded -= OnContactShipAdded;
			ContactShip.ShipRemoved -= OnContactShipRemoved;
			if (ContactShip.TargetShip != null)
			{
				OnContactShipRemoved(null, ContactShip.TargetShip);
			}
		}
		else if (ContactNodeID.HasValue)
		{
			OnSwitchingSimulation(null, EventArgs.Empty);
			game.SwitchingSimulation -= OnSwitchingSimulation;
			game.SwitchedSimulation -= OnSwitchedSimulation;
		}
		else
		{
			((CareerGameModeManager)game.Mode).GameGlobalPendingRewards.RemoveMission(Mission);
		}
		if (!s_objectivesByMission.TryGetValue(Mission, out List<ReceiveRewardsObjective> list) || !list.Remove(this))
		{
			throw new Exception("Internal error: Was not associated with a mission.");
		}
	}

	/// <summary>
	/// Called when the contact ship has been added to the current simulation (or the current simulation has been switched to it).
	/// </summary>
	private void OnContactShipAdded(object? sender, Ship ship)
	{
		MissionList pendingRewards = ship.AI?.GetPendingMissionRewards(null);
		if (pendingRewards != null)
		{
			ObjectID oldID = Mission.MissionID;
			pendingRewards.AddMission(Mission);
		}
	}

	/// <summary>
	/// Called when the contact ship has been removed from the current simulation (or the current simulation has been switched from it).
	/// </summary>
	private void OnContactShipRemoved(object? sender, Ship ship)
	{
		(ship.AI?.GetPendingMissionRewards(null))?.RemoveMission(Mission);
	}

	/// <summary>
	/// Called when the contact ship has been killed.
	/// </summary>
	private void OnContactShipKilled(object? sender, EventArgs? e)
	{
		Fail();
	}

	/// <summary>
	/// Called when the game is about to switch to a new star system.
	/// </summary>
	private void OnSwitchingSimulation(object? sender, EventArgs e)
	{
		if (Mission.Game.CurrentMapNode != null && Mission.Game.Sim != null)
		{
			ObjectID uniqueID = Mission.Game.CurrentMapNode.UniqueID;
			ObjectID? contactNodeID = ContactNodeID;
			if (uniqueID == contactNodeID)
			{
				((CareerSimModeManager)Mission.Game.Sim.Mode)?.SimGlobalPendingRewards.RemoveMission(Mission);
			}
		}
	}

	/// <summary>
	/// Called when the game has been switched to a new star system.
	/// </summary>
	private void OnSwitchedSimulation(object? sender, EventArgs e)
	{
		if (Mission.Game.CurrentMapNode != null && Mission.Game.Sim != null)
		{
			ObjectID uniqueID = Mission.Game.CurrentMapNode.UniqueID;
			ObjectID? contactNodeID = ContactNodeID;
			if (uniqueID == contactNodeID)
			{
				((CareerSimModeManager)Mission.Game.Sim.Mode)?.SimGlobalPendingRewards.AddMission(Mission);
			}
		}
	}

	/// <summary>
	/// Fills the specified list with all of the completion lines that should be displayed.
	/// </summary>
	protected override void GetDisplayLinesImpl(List<DisplayLine> lines, GameRoot game, CompletionState parentState)
	{
		DisplayLine line = default;
		if (ContactShip != null)
		{
			line.Text = Strings.KeyStringFmt("Objectives/ReceiveRewardsFromShipFmt", ContactShip.GetXmlTargetName(game.Sim));
		}
		else
		{
			ObjectID? contactNodeID = ContactNodeID;
			if (contactNodeID.HasValue)
			{
				ObjectID nodeID = contactNodeID.GetValueOrDefault();
				line.Text = Strings.KeyStringFmt("Objectives/ReceiveRewardsInSystemFmt", game.Map.Nodes[nodeID].Name);
			}
			else
			{
				line.Text = Strings.KeyString("Objectives/ReceiveRewardsAnywhere");
			}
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
		return 568716;
	}
}
