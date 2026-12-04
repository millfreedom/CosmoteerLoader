using System;
using System.Collections.Generic;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Missions.Objectives;

/// <summary>
/// An objective to travel to a specific map node.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "GotoNode")]
internal class GotoNodeObjective : Objective
{
	/// <summary>
	/// Gets the ID of the map node to which the player must travel.
	/// </summary>
	[Serialize]
	public ObjectID MapNodeID { get; private set; }

	/// <summary>
	/// Gets the type name of this objective when used in scripts.
	/// </summary>
	public override string ScriptTypeName => "GotoNode";

	/// <summary>
	/// Creates a new objective that requires the player to travel to the specified map node.
	/// </summary>
	public GotoNodeObjective(MapNode mapNode)
	{
		if (mapNode == null)
		{
			throw new ArgumentNullException("mapNode");
		}
		MapNodeID = mapNode.UniqueID;
	}

	/// <summary>
	/// Generates the integrity hash for this objective.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		MapNodeID.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Gets the level of danger expected for this objective, or null if it is unknown or not expected to be dangerous.
	/// </summary>
	public override Range<int>? GetTierRange(SimRoot curSim)
	{
		MapNode node = curSim.Game.Map.Nodes[MapNodeID];
		return ((CareerGameModeManager)curSim.Game.Mode).GetMapNodeData(node).TierRange;
	}

	/// <summary>
	/// Returns whether the display line can be clicked by the player to focus on its location.
	/// </summary>
	public override bool CanFocusDisplayLine(GameRoot game)
	{
		return true;
	}

	/// <summary>
	/// Called when the player clicks on the display line to focus on its location.
	/// </summary>
	public override void OnDisplayLineFocused(GameRoot game)
	{
		game.Map.Nodes[MapNodeID].FocusCamera();
	}

	/// <summary>
	/// Returns the galaxy MapNode containing the location of this objective, or null if this objective doesn't have a location.
	/// </summary>
	public override MapNode? GetFirstMapNode(GameRoot game)
	{
		return game.Map.Nodes[MapNodeID];
	}

	/// <summary>
	/// Returns whether the specified ship is associated with this objective.
	/// </summary>
	public override bool IsShipAssociated(MetaShip ship)
	{
		return MetaFtlGate.GetGate(ship)?.DestinationNode?.UniqueID == MapNodeID;
	}

	/// <summary>
	/// Puts any relevant named string arguments into the specified dictionary.
	/// </summary>
	public override void GetStringArgs(Dictionary<string, object?> args, GameRoot game)
	{
		base.GetStringArgs(args, game);
		args["dest_node"] = game.Map.Nodes[MapNodeID].Name;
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
		return game.CurrentMapNode.UniqueID == MapNodeID;
	}

	/// <summary>
	/// Will be called when this objective should register any event handlers it needs with the specified game.
	/// </summary>
	protected override void RegisterEvents(GameRoot game, bool isLoading)
	{
		game.SwitchedSimulation += OnSwitchedSimulation;
	}

	/// <summary>
	/// Will be called when this objective should unregister any event handlers it has with the specified game.
	/// </summary>
	protected override void UnregisterEvents(GameRoot game)
	{
		game.SwitchedSimulation -= OnSwitchedSimulation;
	}

	/// <summary>
	/// Called when the game has been switched to a new star system.
	/// </summary>
	private void OnSwitchedSimulation(object? sender, EventArgs e)
	{
		if (Mission.Game.CurrentMapNode.UniqueID == MapNodeID)
		{
			Complete();
		}
	}

	/// <summary>
	/// Fills the specified list with all of the completion lines that should be displayed.
	/// </summary>
	protected override void GetDisplayLinesImpl(List<DisplayLine> lines, GameRoot game, CompletionState parentState)
	{
		MapNode node = game.Map.Nodes[MapNodeID];
		DisplayLine line = default;
		line.Text = Strings.KeyStringFmt("Objectives/GotoNodeFmt", node.Name);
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
		return 43275023;
	}
}
