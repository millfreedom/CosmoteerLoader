using System.Collections.Generic;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Text;
using Halfling.Pooling;

namespace Cosmoteer.Modes.Creative.SelectionStates;

/// <summary>
/// The state active when the player is placing an FTL gate.
/// </summary>
internal class PlaceFtlGateState : PlaceSavedShipState
{
	private int _connectionIndex;

	/// <summary>
	/// Gets the FTL gate doodad rules.
	/// </summary>
	public FtlGateDoodadRules Rules { get; }

	/// <summary>
	/// Creates anew PlaceFtlGateState.
	/// </summary>
	public PlaceFtlGateState(FtlGateDoodadRules rules, GameRoot game, ShipFile shipFile, ITextProvider? shipName)
		: base(game, shipFile, shipName)
	{
		Rules = rules;
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		if (Inputs.CreativeMode.RotateFtlGate.WasPressed)
		{
			_connectionIndex++;
			_connectionIndex = GetConnectionIndex();
		}
		base.Input();
	}

	/// <summary>
	/// Draws the state immediately before the scene is drawn.
	/// </summary>
	public override void DrawUnderlay()
	{
		base.DrawUnderlay();
		if (ShipPrototype != null)
		{
			MapNode toNode = GetConnectionNode();
			if (toNode != null)
			{
				Direction dir = Game.CurrentMapNode.Location.DirectionTo(toNode.Location);
				Vector2 p1 = _potentialShipLoc;
				Vector2 p2 = p1 + Vector2.FromAngle(dir) * 100f * Sim.Camera.WorldUniformScale;
				App.Graphics.SetToMaterial(null);
				App.Graphics.Draw<Seg>(new Seg(p1, p2, Color.White));
			}
		}
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	public override void DrawOverlay()
	{
		base.DrawOverlay();
		if (ShipPrototype != null)
		{
			MapNode toNode = GetConnectionNode();
			if (toNode != null)
			{
				BaseSelectionState.DrawTextUnderCursor(Strings.FormatText("CreativeMode/FtlGateConnectionFmt", toNode.Name));
			}
		}
	}

	/// <summary>
	/// Returns the rotation for the ship. If not null, this will override whatever the player is choosing.
	/// </summary>
	protected override Direction? GetShipRotation()
	{
		if (ShipPrototype == null)
		{
			return null;
		}
		MapNode toNode = GetConnectionNode();
		if (toNode != null)
		{
			return Game.CurrentMapNode.Location.DirectionTo(toNode.Location) - (Angle)ShipPrototype.FlightDirection;
		}
		return null;
	}

	/// <summary>
	/// Returns the current star system connection index to use.
	/// </summary>
	private int GetConnectionIndex()
	{
		if (Game.CurrentMapNode.Connections.Count > 0)
		{
			return Mathx.Wrap(_connectionIndex, Game.CurrentMapNode.Connections.Count);
		}
		return -1;
	}

	/// <summary>
	/// Returns the node to which the FTL gate should connect.
	/// </summary>
	private MapNode? GetConnectionNode()
	{
		int i = GetConnectionIndex();
		if (i >= 0)
		{
			using (TempList<MapNode> connections = TempList<MapNode>.Alloc(Game.CurrentMapNode.Connections))
			{
				connections.Sort((MapNode n1, MapNode n2) => Game.CurrentMapNode.Location.DirectionTo(n1.Location).CompareTo(Game.CurrentMapNode.Location.DirectionTo(n2.Location)));
				return connections[i];
			}
		}
		return null;
	}

	/// <summary>
	/// Creates any special components that should be added to the ship and adds them to the specified list.
	/// </summary>
	protected override void CreateSpecialComponents(List<SpecialShipComponent> specialComponents)
	{
		MapNode node = GetConnectionNode();
		if (node != null)
		{
			specialComponents.Add(new FtlGate(node, Rules.JumpEffectsSource, Rules.ID));
		}
	}
}
