using System;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Graphics;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative.SelectionStates;

/// <summary>
/// The state active when the player is editing connections between galaxy map nodes.
/// </summary>
internal class EditConnectionsState : BaseSelectionState
{
	/// <summary>
	/// Creates an FTL connection between two map nodes.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "CreateMapNodeConnection")]
	public class MPCreateMapNodeConnectionInput : MPInput
	{
		/// <summary>
		/// Gets one of the nodes between which an FTL connection will be created.
		/// </summary>
		[Serialize]
		public MapNode? Node1 { get; private set; }

		/// <summary>
		/// Gets the other node between which an FTL connection will be created.
		/// </summary>
		[Serialize]
		public MapNode? Node2 { get; private set; }

		/// <summary>
		/// Creates a new MPCreateMapNodeConnectionInput.
		/// </summary>
		public MPCreateMapNodeConnectionInput(MapNode node1, MapNode node2)
		{
			if (node1 == null)
			{
				throw new ArgumentNullException("node1");
			}
			if (node2 == null)
			{
				throw new ArgumentNullException("node2");
			}
			Node1 = node1;
			Node2 = node2;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (Node1 != null && Node2 != null)
			{
				game.Map.Nodes.AddConnection(Node1, Node2);
			}
		}
	}

	/// <summary>
	/// Deletes an FTL connection between two map nodes.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "DeleteMapNodeConnection")]
	public class MPDeleteMapNodeConnectionInput : MPInput
	{
		/// <summary>
		/// Gets one of the map nodes on the end of the connection to delete.
		/// </summary>
		[Serialize]
		public MapNode? Node1 { get; private set; }

		/// <summary>
		/// Gets the other map node on the end of the connection to delete.
		/// </summary>
		[Serialize]
		public MapNode? Node2 { get; private set; }

		/// <summary>
		/// Creates a new MPDeleteMapNodeConnection input.
		/// </summary>
		public MPDeleteMapNodeConnectionInput(MapNode node1, MapNode node2)
		{
			if (node1 == null)
			{
				throw new ArgumentNullException("node1");
			}
			if (node2 == null)
			{
				throw new ArgumentNullException("node2");
			}
			Node1 = node1;
			Node2 = node2;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (Node1 != null && Node2 != null)
			{
				game.Map.Nodes.RemoveConnection(Node1, Node2);
			}
		}
	}

	private MapNode? _draggingFromNode;

	/// <summary>
	/// Gets the map rules.
	/// </summary>
	public MapRules MapRules => Game.Map.Rules;

	/// <summary>
	/// Gets the creative mode gui rules.
	/// </summary>
	public CreativeModeGuiRules ModeGuiRules => GameApp.Rules.CreativeMode.Gui;

	/// <summary>
	/// Creates the EditConnectionsState.
	/// </summary>
	public EditConnectionsState(GameRoot game)
		: base(game)
	{
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public override void OnDeselected()
	{
		_draggingFromNode = null;
	}

	/// <summary>
	/// Draws the state immediately before the galaxy map is drawn (but on top of node connections).
	/// </summary>
	public override void DrawMapUnderlay(float scale)
	{
		if (Game.Gui.Reacted)
		{
			return;
		}
		MapNode node = GetNodeUnderCursor();
		if (node != null)
		{
			if (_draggingFromNode != null)
			{
				App.Graphics.SetToMaterial(null);
				App.Graphics.Draw<Seg>(new Seg(_draggingFromNode.Location, node.Location, ModeGuiRules.DefaultNewNodeConnectionLineColor));
				BaseSelectionState.DrawTextUnderCursor(Strings.GetText("CreativeMode/ReleaseConnectionHover"));
			}
			else
			{
				BaseSelectionState.DrawTextUnderCursor(Strings.GetText("CreativeMode/AddConnectionHover"));
			}
			return;
		}
		if (_draggingFromNode != null)
		{
			App.Graphics.SetToMaterial(null);
			App.Graphics.Draw<Seg>(new Seg(_draggingFromNode.Location, Map.WorldMouseLoc, ModeGuiRules.DefaultNewNodeConnectionLineColor));
			return;
		}
		(MapNode, MapNode)? connection = Map.Nodes.GetConnectionUnderCursor();
		if (!connection.HasValue)
		{
			return;
		}
		(MapNode, MapNode) valueOrDefault = connection.GetValueOrDefault();
		var (Node1, _) = valueOrDefault;
		if (Node1 != null)
		{
			MapNode Node2 = valueOrDefault.Item2;
			if (Node2 != null)
			{
				ModeGuiRules.DeleteConnectionLine.Draw(Node1.Location, Node2.Location, Color.White, Map.Camera.Node.WorldUniformScale);
				BaseSelectionState.DrawTextUnderCursor(Strings.GetText("CreativeMode/DeleteConnectionHover"));
			}
		}
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		MapNode node = GetNodeUnderCursor();
		if (node != null)
		{
			if (Inputs.Game.UseTool.WasPressed)
			{
				_draggingFromNode = node;
			}
			else if (Inputs.Game.UseTool.WasReleased && _draggingFromNode != null)
			{
				Game.NetManager.EnqueueInput(new MPCreateMapNodeConnectionInput(_draggingFromNode, node));
			}
		}
		else if (Inputs.Game.UseTool.WasPressed)
		{
			(MapNode, MapNode)? connection = Map.Nodes.GetConnectionUnderCursor();
			if (connection.HasValue)
			{
				(MapNode, MapNode) valueOrDefault = connection.GetValueOrDefault();
				var (node2, _) = valueOrDefault;
				if (node2 != null)
				{
					MapNode node3 = valueOrDefault.Item2;
					if (node3 != null)
					{
						Game.NetManager.EnqueueInput(new MPDeleteMapNodeConnectionInput(node2, node3));
					}
				}
			}
			_draggingFromNode = null;
		}
		if (!Inputs.Game.UseTool)
		{
			_draggingFromNode = null;
		}
	}

	/// <summary>
	/// Returns the map node underneath the mouse cursor, taking into account the node that we're dragging from (if any) and any of its connections.
	/// </summary>
	private MapNode? GetNodeUnderCursor()
	{
		return Map.Nodes.GetNodeUnderCursor((MapNode n) => n != _draggingFromNode && (_draggingFromNode == null || !n.IsConnectedTo(_draggingFromNode)));
	}
}
