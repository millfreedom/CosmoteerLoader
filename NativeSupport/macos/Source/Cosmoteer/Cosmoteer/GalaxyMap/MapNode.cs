using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Career;
using Cosmoteer.Modes.Career.Missions;
using Cosmoteer.Simulation.Cameras;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Text;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Binary;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.GalaxyMap;

/// <summary>
/// Stores information about a node on the galaxy map that represents a point to which the player can travel.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[TrackMultipleReferences(ExcludeSerializers = new Type[] { typeof(BinarySerializer) })]
internal class MapNode : IFocusTarget, IGenericContentDeserializable, MapNodeManager.IMapNodeMembers, IComparable<MapNode>, IGameObjectToolTip
{
	[Serialize(Alias = "Connections", Read = false)]
	private readonly SortedSet<MapNode> _connections = new SortedSet<MapNode>();

	private readonly float _rotOffset = App.Rand.Direction();

	[Serialize(ReadContentOnly = true, Optional = true, Alias = "FactionStrengths")]
	private Dictionary<ID<FactionRules>, float> _factionStrengths = new Dictionary<ID<FactionRules>, float>();

	private readonly TextRenderer _tr;

	private float _mouseOverT;

	private RotRect _worldRect;

	private SimpleTextProvider? _tooltipTextProvider;

	/// <summary>
	/// Gets the GameRoot that contains this MapNode.
	/// </summary>
	public GameRoot Game { get; private set; }

	/// <summary>
	/// Gets the MapRoot that contains this MapNode.
	/// </summary>
	public MapRoot Map => Game.Map;

	/// <summary>
	/// Gets the map rules.
	/// </summary>
	public MapRules Rules => Map.Rules;

	/// <summary>
	/// Gets the location of this node on the galaxy map.
	/// </summary>
	[Serialize]
	public Vector2 Location
	{
		get;
		set
		{
			if (!value.Equals(in field))
			{
				field = value;
				Moved?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets the ID that uniquely identifies this map node.
	/// </summary>
	[Serialize]
	public ObjectID UniqueID { get; private set; }

	/// <summary>
	/// Gets or sets the unique ID of this node.
	/// </summary>
	ObjectID MapNodeManager.IMapNodeMembers.UniqueID
	{
		get
		{
			return UniqueID;
		}
		set
		{
			UniqueID = value;
		}
	}

	/// <summary>
	/// Gets or sets the location of this node.
	/// </summary>
	Vector2 MapNodeManager.IMapNodeMembers.Location
	{
		get
		{
			return Location;
		}
		set
		{
			Location = value;
		}
	}

	/// <summary>
	/// Gets the name of this node, or null if it doesn't have one.
	/// </summary>
	[Serialize(Optional = true)]
	public string Name { get; set; } = "";

	/// <summary>
	/// Gets a modifiable list of connections to adjacent traversable nodes.
	/// </summary>
	public IReadOnlyCollection<MapNode> Connections => _connections;

	/// <summary>
	/// Gets the seed used to initialize the simulation's random number generator.
	/// </summary>
	[Serialize]
	public ulong SimSeed { get; private set; }

	/// <summary>
	/// Gets the faction that is currently controlling this node, or null if none do.
	/// </summary>
	public ID<FactionRules>? ControllingFaction
	{
		get
		{
			float highestStrength = float.NegativeInfinity;
			FactionRules highestFaction = null;
			FactionRules[] factions = GameApp.Rules.Factions;
			foreach (FactionRules fr in factions)
			{
				if (_factionStrengths.TryGetValue(fr.ID, out var str) && str > highestStrength)
				{
					highestStrength = str;
					highestFaction = fr;
				}
			}
			return highestFaction?.ID;
		}
	}

	/// <summary>
	/// Gets a read-only collection that contains the strength/influence that each faction has on this node.
	/// </summary>
	public IReadOnlyDictionary<ID<FactionRules>, float> FactionStrengths => _factionStrengths;

	Vector2 IFocusTarget.WorldCenter => Location;

	Vector2 IFocusTarget.WorldVelocity => Vector2.Zero;

	bool IFocusTarget.IsSignificant => true;

	ITextProvider? IGameObjectToolTip.ToolTipText
	{
		get
		{
			string text = Game.Mode.GetMapNodeToolTip(this);
			if (text != null)
			{
				if (_tooltipTextProvider != null)
				{
					_tooltipTextProvider.Text = text;
				}
				else
				{
					_tooltipTextProvider = new SimpleTextProvider(text, this);
				}
				return _tooltipTextProvider;
			}
			return null;
		}
	}

	/// <summary>
	/// Gets the world-relative rectangle next to which the tool-tip should be displayed.
	/// </summary>
	RotRect IGameObjectToolTip.WorldRect => new RotRect(_worldRect.Corner2, in Vector2.Zero, Direction.Zero);

	/// <summary>
	/// Gets whether this game object should display a tool-tip.
	/// </summary>
	bool IGameObjectToolTip.IsValid => true;

	/// <summary>
	/// Invoked when this MapNode is moved to a new location.
	/// </summary>
	public event EventHandler<EventArgs>? Moved;

	/// <summary>
	/// Invoked when the faction that controls this MapNode have changed.
	/// </summary>
	public event EventHandler<EventArgs>? ControllingFactionChanged;

	/// <summary>
	/// Creates a new MapNode.
	/// </summary>
	public MapNode(GameRoot game, Vector2 loc, string? name, ulong simSeed)
		: this()
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
		Location = loc;
		Name = name ?? "";
		SimSeed = simSeed;
	}

	/// <summary>
	/// Needed for deserialization.
	/// </summary>
	protected MapNode()
	{
		_tr = new TextRenderer("", IntVector2.Zero, PerformanceMode.Dynamic);
		_tr.Font = WidgetRules.Instance.ShadowFont;
		_tr.Color = WidgetRules.Instance.Label.TextRenderer.Color;
		_tr.FontSize = GameApp.Rules.GalaxyMap.NodeNameFontSize;
		_tr.XmlFormatting = true;
		_tr.InternalLineAlignment = VAlignment.Center;
	}

	/// <summary>
	/// Need to deserialize using content deserialization to support reference tracking.
	/// </summary>
	void IGenericContentDeserializable.ReadContentFrom(GenericSerialReader reader, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Game = SerialState.CurrentOperation.GetCustomObject<GameRoot>();
		reader.ReflectiveRead(this);
		if (SerialState.CurrentOperation.TryGetCustomObject<Queue<Action>>(out var postReadActions))
		{
			postReadActions.Enqueue(_ReadConnections);
			return;
		}
		using (SerialState state = SerialState.BeginOperation())
		{
			postReadActions = new Queue<Action>();
			state.SetCustomObject(postReadActions);
			_ReadConnections();
			Action action;
			while (postReadActions.TryDequeue(out action))
			{
				action();
			}
		}
		void _ReadConnections()
		{
			reader.TryReadContentFromPath("Connections", _connections);
		}
	}

	/// <summary>
	/// Generates the integrity hash for this map node.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		UniqueID.GetIntegrityHash(iHash);
		Location.GetIntegrityHash(iHash);
		SimSeed.GetIntegrityHash(iHash);
		_connections.Count.GetIntegrityHash(iHash);
		foreach (MapNode node in _connections)
		{
			node.Location.GetIntegrityHash(iHash);
		}
	}

	/// <summary>
	/// Draws this node to the screen using the current transform.
	/// </summary>
	public void Draw(float scale, Direction rot, Time? ftlModeTime)
	{
		ISprite sprite = (Game.Mode.ShowNodeUnvisited(this) ? Rules.NodeUnvisitedSprite : Rules.NodeSprite);
		Vector2 size = sprite.Size * scale;
		Rect r = Rect.CenteredOn(Location, in size);
		_worldRect = r.RotateAroundCenter(rot);
		Direction dir = rot + _rotOffset + (float)App.Clock.Time * (float)Rules.NodeSpriteRotSpeed;
		App.Graphics.SetToMaterial(sprite);
		Quad quad = new Quad(r, dir, sprite);
		App.Graphics.Draw(in quad);
		if (ftlModeTime.HasValue)
		{
			Time ftlTime = ftlModeTime.GetValueOrDefault();
			if (Map.Nodes.CanJumpTo(this))
			{
				float t = Mathx.Wrap(ftlTime, 0f, Rules.NodeFtlPulseInterval);
				Color pulseColor = Rules.NodeFtlPulseSprite.VertexColor;
				pulseColor.A *= Mathx.Lerp(Rules.NodeFtlPulseAlphaRange, t);
				float pulseScale = Mathx.Lerp(Rules.NodeFtlPulseScaleRange, t) * scale;
				Rect r2 = Rect.CenteredOn(Location, Rules.NodeFtlPulseSprite.Size * pulseScale);
				App.Graphics.SetToMaterial(Rules.NodeFtlPulseSprite);
				App.Graphics.Draw<Quad>(new Quad(r2, pulseColor, Rules.NodeFtlPulseSprite.UVRect));
			}
		}
		MissionAssociation association = GetMissionAssociation(out Mission _);
		ISprite sprite2;
		switch (association)
		{
		default:
			sprite2 = GameApp.Rules.CareerMode.Gui.Missions.UntrackedMissionNodeIcon;
			break;
		case MissionAssociation.Tracked:
			sprite2 = GameApp.Rules.CareerMode.Gui.Missions.TrackedMissionNodeIcon;
			break;
		case MissionAssociation.None:
			return;
		}
		ISprite sprite3 = sprite2;
		Vector2 offset = ((association == MissionAssociation.Tracked) ? GameApp.Rules.CareerMode.Gui.Missions.TrackedMissionNodeIconOffset : GameApp.Rules.CareerMode.Gui.Missions.UntrackedMissionNodeIconOffset);
		App.Graphics.SetToMaterial(sprite3);
		Rect r3 = Rect.CenteredOn(Location + offset * scale, sprite3.Size * scale);
		App.Graphics.Draw<Quad>(new Quad(r3, sprite3));
	}

	/// <summary>
	/// Draws the name of this node to the screen.
	/// </summary>
	public void DrawName(float scale, Direction rot, bool isMousedOver, bool ftlMode)
	{
		if (isMousedOver)
		{
			_mouseOverT = Mathx.MoveToward(_mouseOverT, 1f, App.Clock.DeltaTime / Rules.NodeNameMouseOverLerpTime);
		}
		else
		{
			_mouseOverT = Mathx.MoveToward(_mouseOverT, 0f, App.Clock.DeltaTime / Rules.NodeNameMouseOverLerpTime);
		}
		float textScale = Mathx.Lerp(1f / Map.Camera.Node.WorldUniformScale * scale, 1f, _mouseOverT);
		float alpha = Mathx.Lerp(Mathx.InverseLerp(Rules.NodeNameFadeRange, Map.Camera.Node.WorldUniformScale), 1f, _mouseOverT);
		using TempStringBuilder tsb = TempStringBuilder.Alloc();
		Game.Mode.GetMapNodeText(this, tsb.StringBuilder);
		if (ftlMode && Map.Nodes.CanJumpTo(this))
		{
			int cost = Map.GetTotalFtlJumpFuelCost(Game.Sim.Ships.LocalPlayerSignificantShips, this, out var canAfford, out var _);
			tsb.StringBuilder.Append(Strings.FormatText("GalaxyMap/JumpFuelFmt", cost.ToXmlFuelCostString(canAfford)));
		}
		if (GameApp.IsDemo && Game.CurrentMapNode != this)
		{
			StringBuilder stringBuilder = tsb.StringBuilder;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(23, 1, stringBuilder);
			handler.AppendLiteral("\n<bad><s16>");
			handler.AppendFormatted(Strings.GetText("Wishlist/NotInDemo"));
			handler.AppendLiteral("</s16></bad>");
			stringBuilder.Append(ref handler);
		}
		Vector2 loc = Map.Viewport.TransformScreenPointFromWorld(Location + Rules.NodeNameWorldOffset.RotateAroundOrigin(rot) * scale) + Rules.NodeNamePixelOffset * GuiRoot.GlobalUIScale * textScale;
		using (App.Graphics.PushTransformMultiply(Matrix.Translation(in loc) * Matrix.Scaling(textScale, textScale)))
		{
			_tr.Text = tsb.ToString();
			_tr.FontScale = GuiRoot.GlobalUIScale;
			_tr.Draw(new Color(1f, 1f, 1f, alpha));
		}
	}

	/// <summary>
	/// Draws the connections from this node to the connected nodes.
	/// </summary>
	public void DrawConnections(float scale)
	{
		foreach (MapNode adj in Connections)
		{
			float oldLineUPerLength = Rules.ConnectionLine.LineUPerLength;
			Rules.ConnectionLine.LineUPerLength *= scale;
			Rules.ConnectionLine.Draw(Location, adj.Location, Color.White, scale, (float)App.Clock.Time * Rules.ConnectionLinePulseSpeed);
			Rules.ConnectionLine.LineUPerLength = oldLineUPerLength;
		}
	}

	/// <summary>
	/// Draws the selection icon around this node.
	/// </summary>
	public void DrawSelection(float scale, Direction rot)
	{
		float t = Mathx.Wave(App.Clock.Time, Rules.CurNodePulseInterval);
		float s = Mathx.Lerp(Rules.CurNodeBeginScale, Rules.CurNodeEndScale, t);
		Color c = Color.Lerp(in Rules.CurNodeBeginColor, in Rules.CurNodeEndColor, t);
		Vector2 size = Rules.UnscaledCurNodeWorldSize * scale * s;
		Rect r = Rect.CenteredOn(Location, in size);
		App.Graphics.SetToMaterial(Rules.CurNodeSprite);
		Quad quad = new Quad(r, rot, Rules.CurNodeSprite);
		quad.SetColor(c);
		App.Graphics.Draw(in quad);
	}

	/// <summary>
	/// Draws the destination icon around this node.
	/// </summary>
	public void DrawDestination(float scale, Direction rot, Color colorFactor)
	{
		float t = Mathx.Wave(App.Clock.Time, Rules.DestNodePulseInterval);
		float s = Mathx.Lerp(Rules.DestNodeBeginScale, Rules.DestNodeEndScale, t);
		Color c = Color.Lerp(in Rules.DestNodeBeginColor, in Rules.DestNodeEndColor, t) * colorFactor;
		Vector2 size = Rules.UnscaledDestNodeWorldSize * scale * s;
		Rect r = Rect.CenteredOn(Location, in size);
		App.Graphics.SetToMaterial(Rules.DestNodeSprite);
		Quad quad = new Quad(r, rot, Rules.DestNodeSprite);
		quad.SetColor(c);
		App.Graphics.Draw(in quad);
	}

	/// <summary>
	/// Compares this MapNode to the specified other MapNode.
	/// </summary>
	public int CompareTo(MapNode? other)
	{
		if (other == null)
		{
			return 1;
		}
		return UniqueID.CompareTo(other.UniqueID);
	}

	/// <summary>
	/// Returns whether this node is connected to the specified other node.
	/// </summary>
	public bool IsConnectedTo(MapNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		return _connections.Contains(node);
	}

	/// <summary>
	/// Adds a connection to another node.
	/// </summary>
	void MapNodeManager.IMapNodeMembers.AddConnection(MapNode other)
	{
		_connections.Add(other);
	}

	/// <summary>
	/// Removes a connection to another node.
	/// </summary>
	void MapNodeManager.IMapNodeMembers.RemoveConnection(MapNode other)
	{
		_connections.Remove(other);
	}

	/// <summary>
	/// Removes all connections from this node.
	/// </summary>
	void MapNodeManager.IMapNodeMembers.ClearConnections()
	{
		_connections.Clear();
	}

	/// <summary>
	/// Returns the amount of strength/influence the specified faction has on this node.
	/// </summary>
	public float GetFactionStrength(ID<FactionRules> faction)
	{
		_factionStrengths.TryGetValue(faction, out var ret);
		return ret;
	}

	/// <summary>
	/// Sets the strength/influence that the specified faction has on this node.
	/// </summary>
	/// <param name="clearOthers">If true, then the strengths of all other factions will be zeroed.</param>
	public void SetFactionStrength(ID<FactionRules> faction, float strength, bool clearOthers = false)
	{
		if (strength < 0f)
		{
			throw new ArgumentOutOfRangeException("strength", "Strength must be non-negative.");
		}
		ID<FactionRules>? oldControllingFaction = ControllingFaction;
		if (clearOthers)
		{
			_factionStrengths.Clear();
		}
		if (strength > 0f)
		{
			_factionStrengths[faction] = strength;
		}
		else
		{
			_factionStrengths.Remove(faction);
		}
		if (ControllingFaction != oldControllingFaction)
		{
			ControllingFactionChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Sets all faction strengths/influences on this node to zero.
	/// </summary>
	public void ClearAllFactionStrengths()
	{
		ID<FactionRules>? oldControllingFaction = ControllingFaction;
		_factionStrengths.Clear();
		if (ControllingFaction != oldControllingFaction)
		{
			ControllingFactionChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Focuses the player's camera on this MapNode.
	/// </summary>
	public async void FocusCamera(bool playSound = true)
	{
		if (!Game.ShowMap)
		{
			Game.ShowMap = true;
			while (Game.MapDisplayFactor < 1f)
			{
				await Game.UntilInput();
			}
		}
		Game.Map.ViewController.FocusOn(this, append: false, playSound, cancelOnArrival: false, setFrameOfReference: false, setFrameOfRotation: false, zeroFRRotation: false, clearFrameOfReference: true, clearFrameOfRotation: true);
	}

	/// <summary>
	/// Returns whether and how this MapNode is associated with any missions.
	/// </summary>
	public MissionAssociation GetMissionAssociation(out Mission? mission)
	{
		if (Game.Mode is CareerGameModeManager mode)
		{
			return mode.Missions.GetMissionAssociation(this, out mission);
		}
		mission = null;
		return MissionAssociation.None;
	}

	bool IFocusTarget.ExistsInScene(SceneRoot scene)
	{
		return Map == scene;
	}
}
