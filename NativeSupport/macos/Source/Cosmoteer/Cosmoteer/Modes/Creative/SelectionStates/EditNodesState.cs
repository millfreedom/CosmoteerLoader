using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Dialogs;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative.SelectionStates;

/// <summary>
/// The state active when the player is editing the galaxy map nodes.
/// </summary>
internal class EditNodesState : BaseSelectionState
{
	/// <summary>
	/// Moves a map node to a new location.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "MoveMapNode")]
	public class MPMoveMapNodeInput : MPInput
	{
		/// <summary>
		/// Gets the node to move.
		/// </summary>
		[Serialize]
		public MapNode? Node { get; private set; }

		/// <summary>
		/// Gets the new location of the node.
		/// </summary>
		[Serialize]
		public Vector2 Location { get; private set; }

		/// <summary>
		/// Creates a new MPMoveMapNodeInput.
		/// </summary>
		public MPMoveMapNodeInput(MapNode node, Vector2 loc)
		{
			if (node == null)
			{
				throw new ArgumentNullException("node");
			}
			Node = node;
			Location = loc;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (Node != null)
			{
				game.Map.Nodes.MoveNode(Node, Location);
			}
		}
	}

	/// <summary>
	/// Creates a new MapNode.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "CreateMapNode")]
	public class MPCreateMapNodeInput : MPInput
	{
		/// <summary>
		/// Gets the location at which the new map node should be created.
		/// </summary>
		[Serialize]
		public Vector2 Location { get; private set; }

		/// <summary>
		/// Gets the faction that should control the new map node.
		/// </summary>
		[Serialize]
		public ID<FactionRules>? Faction { get; private set; }

		/// <summary>
		/// Gets the name of the new map node.
		/// </summary>
		[Serialize]
		public string Name { get; private set; }

		/// <summary>
		/// Gets the simulation seed used the generate the new node's simulation.
		/// </summary>
		[Serialize]
		public ulong SimSeed { get; private set; }

		/// <summary>
		/// Gets the other existing nodes to which the new node should be connected.
		/// </summary>
		[Serialize(ReadContentOnly = true)]
		public List<MapNode?> Connections { get; } = new List<MapNode>();

		/// <summary>
		/// Needed for deserialization.
		/// </summary>
		private MPCreateMapNodeInput()
		{
		}

		/// <summary>
		/// Creates a new MPCreateMapNodeInput.
		/// </summary>
		public MPCreateMapNodeInput(Vector2 loc, ID<FactionRules>? faction, string name, ulong simSeed)
		{
			if (name == null)
			{
				throw new ArgumentNullException("name");
			}
			Location = loc;
			Faction = faction;
			Name = name;
			SimSeed = simSeed;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			MapNode node = new MapNode(game, Location, Name, SimSeed);
			ID<FactionRules>? faction = Faction;
			if (faction.HasValue)
			{
				ID<FactionRules> faction2 = faction.GetValueOrDefault();
				node.SetFactionStrength(faction2, 1f, clearOthers: true);
			}
			game.Map.Nodes.AddNode(node);
			foreach (MapNode other in Connections)
			{
				if (other != null)
				{
					game.Map.Nodes.AddConnection(node, other);
				}
			}
		}
	}

	/// <summary>
	/// Renames a map node.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "RenameMapNode")]
	public class MPRenameMapNodeInput : MPInput
	{
		/// <summary>
		/// Gets the node being renamed.
		/// </summary>
		[Serialize]
		public MapNode? Node { get; private set; }

		/// <summary>
		/// Gets the new name of the node.
		/// </summary>
		[Serialize]
		public string Name { get; private set; }

		/// <summary>
		/// Creates a new MPRenameMapNodeInput.
		/// </summary>
		public MPRenameMapNodeInput(MapNode node, string name)
		{
			if (node == null)
			{
				throw new ArgumentNullException("node");
			}
			if (name == null)
			{
				throw new ArgumentNullException("name");
			}
			Node = node;
			Name = name;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (Node != null)
			{
				Node.Name = Name;
			}
		}
	}

	/// <summary>
	/// Sets the faction that control a map node.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetMapNodeFaction")]
	public class MPSetMapNodeFactionInput : MPInput
	{
		/// <summary>
		/// Gets the node being renamed.
		/// </summary>
		[Serialize]
		public MapNode? Node { get; private set; }

		/// <summary>
		/// Gets the new faction of the new.
		/// </summary>
		[Serialize]
		public ID<FactionRules>? Faction { get; private set; }

		/// <summary>
		/// Creates a new MPSetMapNodeFactionInput.
		/// </summary>
		public MPSetMapNodeFactionInput(MapNode node, ID<FactionRules>? faction)
		{
			if (node == null)
			{
				throw new ArgumentNullException("node");
			}
			Node = node;
			Faction = faction;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (Node != null)
			{
				ID<FactionRules>? faction = Faction;
				if (faction.HasValue)
				{
					ID<FactionRules> faction2 = faction.GetValueOrDefault();
					Node.SetFactionStrength(faction2, 1f, clearOthers: true);
				}
				else
				{
					Node.ClearAllFactionStrengths();
				}
			}
		}
	}

	/// <summary>
	/// Deletes a map node.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "DeleteMapNode")]
	public class MPDeleteMapNodeInput : MPInput
	{
		/// <summary>
		/// Gets the map node to delete.
		/// </summary>
		[Serialize]
		public MapNode? Node { get; private set; }

		/// <summary>
		/// Creates a new MPDeleteMapNodeInput.
		/// </summary>
		public MPDeleteMapNodeInput(MapNode node)
		{
			if (node == null)
			{
				throw new ArgumentNullException("node");
			}
			Node = node;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (Node != null && Node != game.CurrentMapNode)
			{
				game.Map.Nodes.RemoveNode(Node);
			}
		}
	}

	private bool _defaultConnections;

	private MapNode? _draggingNode;

	private Vector2 _draggingNodeOffset;

	/// <summary>
	/// Gets the map rules.
	/// </summary>
	public MapRules MapRules => Game.Map.Rules;

	/// <summary>
	/// Gets the creative mode gui rules.
	/// </summary>
	public CreativeModeGuiRules ModeGuiRules => GameApp.Rules.CreativeMode.Gui;

	/// <summary>
	/// Gets or sets the faction to use when creating nodes or changing the faction of existing nodes.
	/// </summary>
	public ID<FactionRules>? Faction { get; set; }

	/// <summary>
	/// Creates the EditNodesState.
	/// </summary>
	public EditNodesState(GameRoot game)
		: base(game)
	{
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public override void OnDeselected()
	{
		_draggingNode = null;
	}

	/// <summary>
	/// Draws the state immediately after the galaxy map is drawn.
	/// </summary>
	public override void DrawMapOverlay(float scale)
	{
		if (_draggingNode != null || Game.Gui.Reacted)
		{
			return;
		}
		MapNode node = Map.Nodes.GetNodeUnderCursor();
		if (node != null)
		{
			ID<FactionRules>? faction = Faction;
			string text;
			if (faction.HasValue)
			{
				ID<FactionRules> f = faction.GetValueOrDefault();
				text = GameApp.Rules.GetFactionRules(f).NameKey.ToString();
			}
			else
			{
				text = Strings.GetText("Factions/None");
			}
			string factionStr = text;
			BaseSelectionState.DrawTextUnderCursor(Strings.FormatText("CreativeMode/EditNodeHover", factionStr));
			return;
		}
		foreach (MapNode adj in GetDefaultConnections(Map.WorldMouseLoc))
		{
			App.Graphics.SetToMaterial(null);
			App.Graphics.Draw<Seg>(new Seg(Map.WorldMouseLoc, adj.Location, ModeGuiRules.DefaultNewNodeConnectionLineColor));
		}
		Vector2 size = MapRules.NodeSprite.Size * scale;
		Rect r = Rect.CenteredOn(Map.WorldMouseLoc, in size);
		App.Graphics.SetToMaterial(MapRules.NodeSprite);
		GraphicsManager graphics = App.Graphics;
		graphics.Color *= new Color(1f, 1f, 1f, 0.5f);
		Quad quad = new Quad(r, MapRules.NodeSprite);
		App.Graphics.Draw(in quad);
		BaseSelectionState.DrawTextUnderCursor(Strings.GetText("CreativeMode/EditNodeNew"));
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		_defaultConnections = !Inputs.CreativeMode.NoDefaultConnections;
		if (_draggingNode != null)
		{
			if ((bool)Inputs.Game.UseTool)
			{
				Game.NetManager.EnqueueInput(new MPMoveMapNodeInput(_draggingNode, Map.WorldMouseLoc - _draggingNodeOffset));
			}
			else
			{
				_draggingNode = null;
			}
			return;
		}
		MapNode node = Map.Nodes.GetNodeUnderCursor();
		if (node != null)
		{
			if (Inputs.CreativeMode.RenameNode.WasPressed)
			{
				RenameNode(node);
			}
			else if (Inputs.CreativeMode.SetNodeFaction.WasPressed)
			{
				if (node.ControllingFaction != Faction)
				{
					Game.NetManager.EnqueueInput(new MPSetMapNodeFactionInput(node, Faction));
				}
			}
			else if (Inputs.CreativeMode.DeleteNode.WasPressed)
			{
				DeleteNode(node);
			}
			else if (Inputs.Game.UseTool.WasPressed)
			{
				_draggingNode = node;
				_draggingNodeOffset = Map.WorldMouseLoc - node.Location;
			}
		}
		else if (Inputs.Game.UseTool.WasPressed)
		{
			CreateNewNode();
		}
	}

	/// <summary>
	/// Creates a new node at the location of the player's cursor.
	/// </summary>
	private async void CreateNewNode()
	{
		Vector2 loc = Map.WorldMouseLoc;
		List<MapNode> defaultConnections = new List<MapNode>(GetDefaultConnections(Map.WorldMouseLoc));
		string name = await TwoButtonTextEntryDialog.Show(Strings.GetText("CreativeMode/RenameNode"), ModeGuiRules.DefaultNewNodeNameGenerator.GenerateName(App.Rand, 30), null, null, (string s) => s.Length > 0);
		if (!string.IsNullOrEmpty(name))
		{
			MPCreateMapNodeInput mpInput = new MPCreateMapNodeInput(loc, Faction, name, App.Rand.UInt64());
			mpInput.Connections.AddRange(defaultConnections);
			Game.NetManager.EnqueueInput(mpInput);
		}
	}

	/// <summary>
	/// Allows the player to rename the specified map node.
	/// </summary>
	private async void RenameNode(MapNode node)
	{
		TwoButtonTextEntryDialog dialog = new TwoButtonTextEntryDialog(Strings.GetText("CreativeMode/RenameNode"), node.Name, null, null, (string s) => s.Length > 0);
		dialog.TextEditField.MaxTextLength = 30;
		await App.Director.PushState(dialog);
		if (dialog.Response == TwoButtonTextEntryDialog.DialogResponse.Option1 && !string.IsNullOrEmpty(dialog.Text))
		{
			Game.NetManager.EnqueueInput(new MPRenameMapNodeInput(node, dialog.Text));
		}
	}

	/// <summary>
	/// Allows the player to delete the specified map node.
	/// </summary>
	private async void DeleteNode(MapNode node)
	{
		if (node != Game.CurrentMapNode)
		{
			if (await TwoButtonDialog.Show(Strings.FormatText("CreativeMode/EditNodeDeleteConfirmFmt", node.Name)) == TwoButtonDialog.DialogResponse.Option1)
			{
				Game.NetManager.EnqueueInput(new MPDeleteMapNodeInput(node));
			}
		}
		else
		{
			OneButtonDialog.Show(Strings.GetText("CreativeMode/EditNodeDeleteCurNode"));
		}
	}

	/// <summary>
	/// Returns the default connections to make for a new node at the specified location.
	/// </summary>
	private IEnumerable<MapNode> GetDefaultConnections(Vector2 loc)
	{
		if (!_defaultConnections)
		{
			yield break;
		}
		Circle c = new Circle(in loc, ModeGuiRules.DefaultNewNodeConnectionDistance);
		foreach (MapNode adj in Map.Nodes.FindNodesWithin(c))
		{
			if (!Map.Nodes.HasIntersectingConnections(adj, loc))
			{
				yield return adj;
			}
		}
	}
}
