using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Cosmoteer.Backgrounds;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Creative.Gui;
using Cosmoteer.Modes.Creative.MPInputs;
using Cosmoteer.Modes.Creative.SelectionStates;
using Cosmoteer.Modes.Creative.SelectionStates.SelectObjects;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Dialogs;
using Halfling.Logging;
using Halfling.Network;
using Halfling.Network.Rpc;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;
using Halfling.Windows;

namespace Cosmoteer.Modes.Creative;

/// <summary>
/// Implements creative-mode-specific functionality on top of the base game.
/// </summary>
[SerialDerivedType(TypeName = "CreativeMode")]
internal class CreativeGameModeManager : GameModeManager
{
	/// <summary>
	/// Contains creative-mode specific data tied to map nodes.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	public class MapNodeData
	{
		[Serialize(Optional = true)]
		public int NumShips;
	}

	/// <summary>
	/// Stores the current and target cursor location.
	/// </summary>
	public class CursorLoc(Vector2 loc, bool isMap)
	{
		public Vector2 Current = loc;

		public Vector2 Target = loc;

		public bool IsMap = isMap;
	}

	[Serialize(Alias = "NodeData", ReadContentOnly = true)]
	private readonly Dictionary<MapNode, MapNodeData> _nodeData = new Dictionary<MapNode, MapNodeData>();

	private ListItem _loadStateItem;

	private readonly List<IDisposable> _toDispose = new List<IDisposable>();

	/// <summary>
	/// Sets the world-relative location of the calling player's mouse cursor.
	/// </summary>
	[RpcInvoker("SetMouseLocRpc")]
	private RpcActionInvoker<Vector2, bool>? _setMouseLocRpc;

	/// <summary>
	/// Gets the CreativeModeRules object.
	/// </summary>
	public CreativeModeRules Rules => GameApp.Rules.CreativeMode;

	/// <summary>
	/// Gets the CreativeSimModeManager for the current simulation.
	/// </summary>
	public CreativeSimModeManager SimMode => (CreativeSimModeManager)Sim.Mode;

	/// <summary>
	/// Gets or sets whether the fog of war exists.
	/// </summary>
	[Serialize(Optional = true)]
	public bool FogOfWar { get; set; }

	/// <summary>
	/// Gets or sets whether ships can accidentally damage themselves and other allied ships.
	/// </summary>
	[Serialize(Optional = true)]
	public bool FriendlyFire { get; set; }

	/// <summary>
	/// Gets or sets the construction mode to use when building ships.
	/// </summary>
	[Serialize(Optional = true)]
	public ConstructionMode ConstructionMode { get; set; } = ConstructionMode.InstantCredits;

	/// <summary>
	/// Gets or sets whether destruction of ship parts will drop resource nuggets.
	/// </summary>
	[Serialize(Optional = true)]
	public bool DestructionDropsResources { get; set; }

	/// <summary>
	/// Gets the flags that control how game simulations are generated.
	/// </summary>
	[Serialize(Optional = true)]
	public SimGenerationFlags SimGenerationFlags { get; private set; }

	/// <summary>
	/// Gets the world-relative mouse locations of the other player's mouse cursors.
	/// </summary>
	public Dictionary<MessengerID, CursorLoc> OtherPlayerWorldMouseLocs { get; } = new Dictionary<MessengerID, CursorLoc>();

	/// <summary>
	/// Gets the SelectObjectsState used to select objects in the game simulation.
	/// </summary>
	public SelectObjectsState SelectObjectsState { get; private set; }

	/// <summary>
	/// Returns if ships can be teleported using the teleport hotkey to their current destinations in this game mode
	/// </summary>
	protected override bool CanTeleportShipsToDest => true;

	/// <summary>
	/// Returns if ships can be deleted in this game mode
	/// </summary>
	protected override bool CanDeleteSelectedShips => true;

	/// <summary>
	/// Creates a new CreativeGameModeManager for the specified GameRoot.
	/// </summary>
	public CreativeGameModeManager(GameRoot game, CreativeInit init)
		: base(game, init)
	{
		SimGenerationFlags = init.SimGenFlags;
	}

	/// <summary>
	/// Creates a new CreativeGameModeManager from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected CreativeGameModeManager(GenericSerialReader reader)
		: base(reader)
	{
		if (ConstructionMode == ConstructionMode.InstantFree)
		{
			ConstructionMode = ConstructionMode.InstantCredits;
		}
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by this game mode.
	/// </summary>
	public override void Dispose()
	{
		base.Dispose();
		foreach (IDisposable d in _toDispose)
		{
			d.Dispose();
		}
		_toDispose.Clear();
	}

	/// <summary>
	/// Returns the integrity hash for this game mode.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		FogOfWar.GetIntegrityHash(iHash);
		FriendlyFire.GetIntegrityHash(iHash);
		ConstructionMode.GetIntegrityHash(iHash);
		DestructionDropsResources.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Creates and initializes the galaxy map.
	/// </summary>
	public override MapRoot InitGalaxyMap(out MapNode initNode)
	{
		MapRoot map = new MapRoot(Game, null);
		ulong seed = Init.RandSeed;
		if (GameApp.IsDeveloperMode)
		{
			Logger.Log($"Galaxy seed: {seed}");
		}
		FastRand rand = new FastRand(seed);
		Rules.MapSizes[((CreativeInit)Init).MapSizeIndex].MapGenerator.Generate(map, rand);
		initNode = map.Nodes.GetNodeClosestTo(Vector2.Zero);
		return map;
	}

	/// <summary>
	/// Creates a SimModeManager for the simulation that will also be created for the specified MapNode.
	/// </summary>
	public override SimModeManager CreateSimMode(SimRoot sim, MapNode mapNode)
	{
		return new CreativeSimModeManager(sim);
	}

	/// <summary>
	/// Called after a new game has started and has been initialized, or after a game has been loaded.
	/// </summary>
	/// <param name="loaded">True if the game was loaded from an existing saved game, otherwise false.</param>
	public override void OnGameStarting(bool loaded)
	{
		base.OnGameStarting(loaded);
		Game.GetPlayerState(-4, deterministic: true);
		for (int i = 0; i < 8; i++)
		{
			Game.GetPlayerState(i, deterministic: true);
		}
	}

	/// <summary>
	/// Called by the GameRoot once per network input tick. Can be used to handle deterministic logic that needs to run in real-world time.
	/// </summary>
	public override void OnInputTick(Time dt)
	{
		base.OnInputTick(dt);
		Game.GetPlayerState(-4, deterministic: true).Money = Rules.StartingMoney;
		for (int i = 0; i < 8; i++)
		{
			Game.GetPlayerState(i, deterministic: true).Money = Rules.StartingMoney;
		}
		if (Game.ShowMap)
		{
			_setMouseLocRpc?.Invoke(Map.WorldMouseLoc, arg2: true, RpcReceivers.Others);
		}
		else
		{
			_setMouseLocRpc?.Invoke(Sim.WorldMouseLoc, arg2: false, RpcReceivers.Others);
		}
	}

	/// <summary>
	/// Called immediately before the current simulation is switched to a new simulation.
	/// </summary>
	public override void OnSwitchingSimulation(SimRoot oldSim)
	{
		MapNodeData nodeData = GetMapNodeData(Game.CurrentMapNode);
		nodeData.NumShips = Sim.Ships.SignificantShips.Count();
	}

	/// <summary>
	/// Returns the MapNodeData object for the specified node.
	/// </summary>
	public MapNodeData GetMapNodeData(MapNode node)
	{
		if (!_nodeData.TryGetValue(node, out MapNodeData data))
		{
			_nodeData.Add(node, data = new MapNodeData());
		}
		return data;
	}

	/// <summary>
	/// Called by the MapRoot to handle any mode-specific user input after the map handles user input.
	/// </summary>
	public override void InputMap()
	{
		if (!Game.Gui.Reacted && Game.Gui.GetSelectionState() == null && !Game.IsDoingNodeJump && !GameApp.IsDemo && Inputs.General.UIClick.WasPressed)
		{
			MapNode node = Map.Nodes.GetNodeUnderCursor();
			if (node != null && node != Game.CurrentMapNode)
			{
				Game.NetManager.EnqueueInput(new MPJumpToNodeInput(node));
			}
		}
	}

	/// <summary>
	/// Called by the MapRoot to handle any mode-specific galaxy map rendering after the map itself renders.
	/// </summary>
	public override void DrawMap()
	{
		using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(App.Graphics)))
		{
			App.Graphics.SetToMaterial(Rules.Gui.OtherPlayerCursorSprite);
			foreach (var (playerID, cl) in OtherPlayerWorldMouseLocs)
			{
				if (cl.IsMap)
				{
					cl.Current = Vector2.Lerp(in cl.Current, in cl.Target, App.Clock.DeltaTime / Game.NetManager.InputTickInterval);
					Color color = GetPlayerColor(playerID);
					Rect r = new Rect(Map.Viewport.TransformScreenPointFromWorld(cl.Current) + Rules.Gui.OtherPlayerCursorOffset * GuiRoot.GlobalUIScale, Rules.Gui.OtherPlayerCursorSprite.Size * GuiRoot.GlobalUIScale);
					App.Graphics.Draw<Quad>(new Quad(r, color));
				}
			}
		}
		if (!GameApp.IsDemo && Game.Gui.GetSelectionState() == null && !Game.IsDoingNodeJump)
		{
			MapNode node = Map.Nodes.GetNodeUnderCursor();
			if (node != null && node != Game.CurrentMapNode)
			{
				BaseSelectionState.DrawTextUnderCursor(Strings.GetText("CreativeMode/GotoNode"));
			}
		}
	}

	/// <summary>
	/// Called for each map node to draw any extra graphics.
	/// </summary>
	public override void DrawMapNodeExtras(MapNode node, float scale, Direction rot)
	{
		MapNodeData mnd = GetMapNodeData(node);
		if (mnd.NumShips > 0 && node != Game.CurrentMapNode)
		{
			Rect r = Rect.CenteredOn(node.Location + Rules.Gui.ShipsPresentSpriteOffset.RotateAroundOrigin(rot) * scale, Rules.Gui.ShipsPresentSprite.Size * scale);
			App.Graphics.SetToMaterial(Rules.Gui.ShipsPresentSprite);
			App.Graphics.Draw<Quad>(new Quad(r, rot, Rules.Gui.ShipsPresentSprite));
		}
	}

	/// <summary>
	/// Called deterministically when the specified player has left the game.
	/// </summary>
	public override void OnPlayerLeft(int playerIndex, MessengerID playerID)
	{
		base.OnPlayerLeft(playerIndex, playerID);
		OtherPlayerWorldMouseLocs.Remove(playerID);
	}

	/// <summary>
	/// Returns whether the specified MPInput should be allowed.
	/// </summary>
	public override bool AllowMPInput(MPInput mpInput, int sourcePlayerIndex, MessengerID sourcePlayerID)
	{
		if (mpInput == null)
		{
			throw new ArgumentNullException("mpInput");
		}
		if (base.AllowMPInput(mpInput, sourcePlayerIndex, sourcePlayerID))
		{
			return true;
		}
		if (!(mpInput is MPSelfDestructPartsInput) && !(mpInput is PlaceShipState.MPPlaceShipInput) && !(mpInput is PlacePlanetDoodadState.MPPlacePlanetDoodadInput) && !(mpInput is SetNebulaTypeState.MPSetNebulaTypeInput) && !(mpInput is PlaceCrewDoodadState.MPPlaceCrewDoodadInput) && !(mpInput is PlaceResourceDoodadState.MPPlaceResourceNuggetInput) && !(mpInput is PlaceResourceDoodadState.MPAddResourcesToSinkInput) && !(mpInput is PlaceResourceDoodadState.MPAddToNuggetInput) && !(mpInput is PlacePOIDoodadState.MPPlacePOIDoodadInput) && !(mpInput is PlaceRingedPOIDoodadState.MPPlaceRingedPOIDoodadInput) && !(mpInput is MPNewShipInput) && !(mpInput is PlayAsMenu.MPSetPlayerIndexInput) && !(mpInput is SetBackgroundMenu.MPSetBackgroundInput) && !(mpInput is MPUpdateShipInput) && !(mpInput is MPUpdatePaintInput) && !(mpInput is MPClearObjectsInput) && !(mpInput is MPSetFogOfWarInput) && !(mpInput is MPSetFriendlyFireInput))
		{
			if (mpInput is MPSetConstructionModeInput { ConstructionMode: var constructionMode })
			{
				if (constructionMode == ConstructionMode.InstantCredits || constructionMode == ConstructionMode.CrewResources)
				{
					goto IL_01e1;
				}
			}
			else
			{
				if (mpInput is MPSetDestructionDropsResourcesInput || mpInput is MPDeleteObjectsInput || mpInput is MPSetInvulnerableInput || mpInput is MPResetCrewInput || mpInput is MPJumpToNodeInput || mpInput is ShipAllegianceMenu.MPSetAllegianceInput || mpInput is ShipAiMenu.MPSetAIInput || mpInput is PlanetDoodadConfigWindow.MPSetPlanetDoodadStyleInput || mpInput is PlanetDoodadConfigWindow.MPSetPlanetDoodadSeedInput || mpInput is PlanetDoodadConfigWindow.MPSetPlanetDoodadDistanceInput || mpInput is POIDoodadConfigWindow.MPSetPOICustomNameInput || mpInput is POIDoodadConfigWindow.MPSetPOIShowOnlyInFogInput || mpInput is POIDoodadConfigWindow.MPSetPOIUndiscoveredInput || mpInput is EditNodesState.MPMoveMapNodeInput || mpInput is EditNodesState.MPCreateMapNodeInput || mpInput is EditNodesState.MPRenameMapNodeInput || mpInput is EditNodesState.MPSetMapNodeFactionInput || mpInput is EditNodesState.MPDeleteMapNodeInput || mpInput is EditConnectionsState.MPCreateMapNodeConnectionInput || mpInput is EditConnectionsState.MPDeleteMapNodeConnectionInput)
				{
					goto IL_01e1;
				}
				if (!(mpInput is MPSetDestinationMapNodeInput))
				{
					if (mpInput is MPReadyFtlJumpInput && !GameApp.IsDemo)
					{
						goto IL_01e1;
					}
				}
				else if (!GameApp.IsDemo)
				{
					goto IL_01e1;
				}
			}
			return false;
		}
		goto IL_01e1;
		IL_01e1:
		return true;
	}

	/// <summary>
	/// Returns the MetadataPlayerKey for the specified player.
	/// </summary>
	public override MetadataPlayerKey GetMetadataPlayerKey(MessengerID player)
	{
		if (Init.MPPlayers != null)
		{
			int subIndex = 0;
			for (int i = 0; i < Init.MPPlayers.Count; i++)
			{
				MPPlayerInit p = Init.MPPlayers[i];
				if (p.PlayerID == player)
				{
					return new MetadataPlayerKey(0, subIndex);
				}
				subIndex++;
			}
		}
		return new MetadataPlayerKey(0, 0);
	}

	/// <summary>
	/// Returns the initial player index to use for the specified player.
	/// </summary>
	protected override int GetInitHumanPlayerIndex(MPPlayerInit? playerInit, int rawIndex)
	{
		return -4;
	}

	/// <summary>
	/// Returns the initial player index to use for the specified observer.
	/// </summary>
	protected override int GetInitObserverPlayerIndex(MPPlayerInit? playerInit, int rawIndex)
	{
		return -4;
	}

	/// <summary>
	/// Creates any mode-specific GUI widgets for this mode.
	/// </summary>
	protected override void CreateModeSpecificGui()
	{
		base.CreateModeSpecificGui();
		Game.Gui.PlayerResourcesDisplay.Y = 10f;
		AddShipMenuItems(Game.Gui.ShipGui.ShipsCard.Menu);
		AddPartMenuItems(Game.Gui.ShipGui.PartsCard.Menu);
		CreateNewShipButton(GameApp.Rules.Ships);
		ShipsToolbox shipsToolbox = new ShipsToolbox(Game);
		shipsToolbox.SelfActive = false;
		shipsToolbox.Rect = new Rect(10f, 70f, 274f, 500f);
		shipsToolbox.ResizeController.MinSize = new Vector2(274f, 274f);
		Game.Gui.FloatingWindows.AddChild(shipsToolbox);
		_toDispose.Add(shipsToolbox);
		ImageButton shipsBtn = new ImageButton(Rules.Gui.ShipLibraryIcon);
		shipsBtn.CopySettingsFrom(WidgetRules.Instance.FlatButton);
		shipsBtn.Size = new Vector2(40f, 40f);
		shipsBtn.ToolTips.TextProvider = Strings.KeyString("CreativeMode/ShipLibraryTip");
		shipsBtn.Components.Add(WidgetFader.ShowWhenMapHidden(Game, controlActiveState: true, controlOpacity: true, new Vector2(0f, -50f)));
		shipsBtn.Clicked += delegate
		{
			shipsToolbox.SelfActive = true;
			Game.Gui.FloatingWindows.Children.RaiseToFront(shipsToolbox);
		};
		Game.Gui.MenuBar.AddChild(shipsBtn);
		DoodadsToolbox doodadsToolbox = new DoodadsToolbox(Game);
		doodadsToolbox.SelfActive = false;
		doodadsToolbox.Rect = new Rect(10f, 70f, 274f, 500f);
		doodadsToolbox.ResizeController.MinSize = new Vector2(274f, 274f);
		Game.Gui.FloatingWindows.AddChild(doodadsToolbox);
		ImageButton doodadsBtn = new ImageButton(Rules.Gui.DoodadsIcon);
		doodadsBtn.CopySettingsFrom(WidgetRules.Instance.FlatButton);
		doodadsBtn.Size = new Vector2(40f, 40f);
		doodadsBtn.ToolTips.TextProvider = Strings.KeyString("CreativeMode/DoodadsTip");
		doodadsBtn.Components.Add(WidgetFader.ShowWhenMapHidden(Game, controlActiveState: true, controlOpacity: true, new Vector2(0f, -50f)));
		doodadsBtn.Clicked += delegate
		{
			doodadsToolbox.SelfActive = true;
			Game.Gui.FloatingWindows.Children.RaiseToFront(doodadsToolbox);
		};
		Game.Gui.MenuBar.AddChild(doodadsBtn);
		ImageListItem selectBtn = new ImageListItem(Rules.Gui.SelectObjectsIcon, WidgetRules.Instance.ToolButton);
		selectBtn.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
		selectBtn.Size = new Vector2(40f, 40f);
		selectBtn.ToolTips.TextProvider = Strings.KeyString("CreativeMode/SelectObjectsTip");
		selectBtn.Hotkey = Inputs.CreativeMode.SelectTool;
		selectBtn.SelectionController.SelectionManager = Game.Gui.StateSelectionManager;
		selectBtn.SelectionController.DeselectWhenDeactivated = true;
		selectBtn.SelectionController.EnableDeselect = true;
		selectBtn.Components.Add(WidgetFader.ShowWhenMapHidden(Game, controlActiveState: true, controlOpacity: true, new Vector2(0f, -50f)));
		Game.Gui.MenuBar.AddChild(selectBtn);
		SelectObjectsState = new SelectObjectsState(Game);
		Game.Gui.SelectionStates.Add(selectBtn, SelectObjectsState);
		Game.Gui.ShipGui.ToolboxOpened += delegate
		{
			selectBtn.SelfInputActive = false;
			selectBtn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
		};
		Game.Gui.ShipGui.ToolboxClosed += delegate
		{
			selectBtn.SelfInputActive = true;
			selectBtn.ImageSprite.Shader = Rules.Gui.SelectObjectsIcon.Shader;
		};
		ImageListItem editNodesBtn = new ImageListItem(Rules.Gui.EditNodesIcon, WidgetRules.Instance.ToolButton);
		editNodesBtn.Size = new Vector2(50f, 50f);
		editNodesBtn.ToolTips.TextProvider = Strings.KeyString("CreativeMode/EditNodesTip");
		editNodesBtn.Hotkey = Inputs.CreativeMode.EditNodesTool;
		editNodesBtn.SelectionController.SelectionManager = Game.Gui.StateSelectionManager;
		editNodesBtn.SelectionController.DeselectWhenDeactivated = true;
		editNodesBtn.SelectionController.EnableDeselect = true;
		Game.Gui.MapGui.AddChild(editNodesBtn);
		EditNodesState editNodesState = new EditNodesState(Game);
		Game.Gui.SelectionStates.Add(editNodesBtn, editNodesState);
		editNodesBtn.ConfigureAltClick(Inputs.General.UIAltClick, delegate
		{
			ContextMenu contextMenu = new ContextMenu();
			contextMenu.AddToggleItem(ToggleButton.Style.Radio, Strings.KeyString("Factions/None"), !editNodesState.Faction.HasValue, null, delegate
			{
				editNodesState.Faction = null;
			});
			FactionRules[] factions = GameApp.Rules.Factions;
			foreach (FactionRules fr in factions)
			{
				MenuToggleItem menuToggleItem = contextMenu.AddToggleItem(ToggleButton.Style.Radio, fr.TextIconXml + fr.NameKey, editNodesState.Faction == fr.ID, null, delegate
				{
					editNodesState.Faction = fr.ID;
				});
				menuToggleItem.StateNormalTextRenderer.XmlFormatting = true;
				menuToggleItem.StateHighlightedTextRenderer.XmlFormatting = true;
				menuToggleItem.StatePressedTextRenderer.XmlFormatting = true;
				menuToggleItem.StateDisabledTextRenderer.XmlFormatting = true;
			}
			contextMenu.ShowNear(editNodesBtn.Root, editNodesBtn.ScreenRect);
		}, WidgetRules.Instance.RightClickCursor);
		ImageListItem editConnectionsBtn = new ImageListItem(Rules.Gui.EditConnectionsIcon, WidgetRules.Instance.ToolButton);
		editConnectionsBtn.Size = new Vector2(50f, 50f);
		editConnectionsBtn.ToolTips.TextProvider = Strings.KeyString("CreativeMode/EditConnectionsTip");
		editConnectionsBtn.Hotkey = Inputs.CreativeMode.EditConnectionsTool;
		editConnectionsBtn.SelectionController.SelectionManager = Game.Gui.StateSelectionManager;
		editConnectionsBtn.SelectionController.DeselectWhenDeactivated = true;
		editConnectionsBtn.SelectionController.EnableDeselect = true;
		Game.Gui.MapGui.AddChild(editConnectionsBtn);
		Game.Gui.SelectionStates.Add(editConnectionsBtn, new EditConnectionsState(Game));
		MenuCategory extrasCategory = new MenuCategory(WidgetRules.Instance.HamburgerButtonDown);
		extrasCategory.CopySettingsFrom(WidgetRules.Instance.FlatButton);
		extrasCategory.Size = new Vector2(40f, 40f);
		extrasCategory.IconSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
		extrasCategory.IconRectController.InnerRectMode = InnerRectMode.Fill;
		extrasCategory.Components.Add(WidgetFader.ShowWhenMapHidden(Game, controlActiveState: true, controlOpacity: true, new Vector2(0f, -50f)));
		Game.Gui.MenuBar.AddChild(extrasCategory);
		extrasCategory.MenuBox.AddChild(new PlayAsMenu(Game));
		extrasCategory.MenuBox.AddChild(new SetBackgroundMenu(Game));
		extrasCategory.AddSeparator();
		MenuToggleItem freeBuild = extrasCategory.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("CreativeMode/FreeBuild"));
		freeBuild.SelectionController.EnableSelect = false;
		freeBuild.SelectionController.EnableDeselect = false;
		freeBuild.CloseWhenClicked = false;
		freeBuild.Clicked += delegate
		{
			ConstructionMode constructionMode = ((!freeBuild.IsSelected) ? ConstructionMode.InstantCredits : ConstructionMode.CrewResources);
			Game.NetManager.EnqueueInput(new MPSetConstructionModeInput(constructionMode));
		};
		MenuToggleItem fogOfWar = extrasCategory.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("CreativeMode/FogOfWar"));
		fogOfWar.SelectionController.EnableSelect = false;
		fogOfWar.SelectionController.EnableDeselect = false;
		fogOfWar.CloseWhenClicked = false;
		fogOfWar.Clicked += delegate
		{
			Game.NetManager.EnqueueInput(new MPSetFogOfWarInput(!fogOfWar.IsSelected));
		};
		MenuToggleItem friendlyFire = extrasCategory.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("CreativeMode/FriendlyFire"));
		friendlyFire.SelectionController.EnableSelect = false;
		friendlyFire.SelectionController.EnableDeselect = false;
		friendlyFire.CloseWhenClicked = false;
		friendlyFire.Clicked += delegate
		{
			Game.NetManager.EnqueueInput(new MPSetFriendlyFireInput(!friendlyFire.IsSelected));
		};
		MenuToggleItem destructionDropsResources = extrasCategory.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("CreativeMode/DestructionDropsResources"));
		destructionDropsResources.SelectionController.EnableSelect = false;
		destructionDropsResources.SelectionController.EnableDeselect = false;
		destructionDropsResources.CloseWhenClicked = false;
		destructionDropsResources.Clicked += delegate
		{
			Game.NetManager.EnqueueInput(new MPSetDestructionDropsResourcesInput(!destructionDropsResources.IsSelected));
		};
		extrasCategory.AddSeparator();
		extrasCategory.AddItem(Strings.KeyString("CreativeMode/ClearObjects"), null, delegate
		{
			if ((bool)Inputs.General.SuppressConfirmation)
			{
				Game.NetManager.EnqueueInput(new MPClearObjectsInput(MPClearObjectsInput.ObjectTypes.All));
			}
			else
			{
				App.Director.PushState(new ClearObjectsDialog(Game));
			}
		});
		extrasCategory.AddSeparator();
		if (!Game.NetManager.RequiresNetworkedInputs)
		{
			BattleHelper battleHelper = new BattleHelper(Game);
			battleHelper.SelfActive = false;
			battleHelper.Rect = new Rect(10f, 70f, 400f, 600f);
			Game.Gui.FloatingWindows.AddChild(battleHelper);
			MenuItem battleHelperBtn = extrasCategory.AddItem(Strings.KeyString("CreativeMode/BattleHelper/Title"));
			battleHelperBtn.Clicked += delegate
			{
				battleHelper.SelfActive = !battleHelper.SelfActive;
				Game.Gui.FloatingWindows.Children.RaiseToFront(battleHelper);
			};
		}
		if (GameApp.IsDeveloperMode && !Game.NetManager.RequiresNetworkedInputs)
		{
			AutoBuilder autoBuilder = new AutoBuilder(Game);
			autoBuilder.SelfActive = false;
			autoBuilder.Rect = new Rect(10f, 70f, 450f, 600f);
			Game.Gui.FloatingWindows.AddChild(autoBuilder);
			MenuItem autoBuilderBtn = extrasCategory.AddItem(Strings.KeyString("CreativeMode/AutoBuilder/Title"));
			autoBuilderBtn.Clicked += delegate
			{
				autoBuilder.SelfActive = !autoBuilder.SelfActive;
				Game.Gui.FloatingWindows.Children.RaiseToFront(autoBuilder);
			};
		}
		_loadStateItem = new ListItem();
		_loadStateItem.SelectionController.SelectionManager = Game.Gui.StateSelectionManager;
		Game.Gui.SelectionStates[_loadStateItem] = new PlaceShipState(Game, null);
		Game.Gui.PlayerMoneyLabel.Unparent();
		Game.Gui.DragEnter += OnDragEnter;
		Game.Gui.BeforeFrameInput += delegate
		{
			MenuToggleItem menuToggleItem = freeBuild;
			ConstructionMode constructionMode = ConstructionMode;
			bool isSelected = (uint)constructionMode <= 1u;
			menuToggleItem.IsSelected = isSelected;
			fogOfWar.IsSelected = FogOfWar;
			friendlyFire.IsSelected = FriendlyFire;
			destructionDropsResources.IsSelected = DestructionDropsResources;
		};
	}

	/// <summary>
	/// Adds creative-mode-specific items to the ship dropdown menu.
	/// </summary>
	private void AddShipMenuItems(MenuCategory shipMenu)
	{
		ShipAiMenu aiMenu = new ShipAiMenu(Game);
		shipMenu.MenuBox.AddChild(aiMenu);
		ShipAllegianceMenu allegianceMenu = new ShipAllegianceMenu(Game);
		shipMenu.MenuBox.AddChild(allegianceMenu);
		MenuToggleItem invulnerableBtn = shipMenu.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("CreativeMode/Invulnerable"));
		shipMenu.MenuBox.Children.MoveChild(invulnerableBtn, shipMenu.MenuBox.Children.IndexOf(Game.Gui.ShipGui.ShipsCard.DestructButton) + 1);
		invulnerableBtn.ToolTips.TextProvider = Strings.KeyString("CreativeMode/InvulnerableTip");
		invulnerableBtn.SelectionController.EnableSelect = false;
		invulnerableBtn.SelectionController.EnableDeselect = false;
		invulnerableBtn.Clicked += OnInvulnerableToggled;
		MenuItem resetCrewBtn = shipMenu.AddItem(Strings.KeyString("CreativeMode/ResetCrew"));
		shipMenu.MenuBox.Children.MoveChild(resetCrewBtn, shipMenu.MenuBox.Children.IndexOf(Game.Gui.ShipGui.ShipsCard.TransferCrewOrResourcesButton) + 2);
		resetCrewBtn.ToolTips.TextProvider = Strings.KeyString("CreativeMode/ResetCrewTip");
		resetCrewBtn.Clicked += OnResetCrewClicked;
		MenuItem removeBtn = shipMenu.AddItem(Strings.KeyString("CreativeMode/RemoveShip"));
		shipMenu.MenuBox.Children.MoveChild(removeBtn, shipMenu.MenuBox.Children.IndexOf(Game.Gui.ShipGui.ShipsCard.AbandonButton));
		removeBtn.ToolTips.TextProvider = Strings.KeyString("CreativeMode/RemoveShipTip");
		removeBtn.Clicked += delegate
		{
			DeleteSelectedShips();
		};
		Game.Gui.ShipGui.ShipsCard.BeforeInputWhileActive(delegate
		{
			int count = Sim.PlayerInput.SelectedShips.Count;
			allegianceMenu.SelfActive = count > 0;
			aiMenu.SelfActive = count > 0;
			invulnerableBtn.SelfActive = count > 0;
			invulnerableBtn.IsSelected = Sim.PlayerInput.SelectedShips.Any((Ship s) => s.SelfInvulnerable);
			removeBtn.SelfActive = count > 0;
		});
	}

	/// <summary>
	/// Called when the player clicks to toggle the selected ships' invulnerability.
	/// </summary>
	private void OnInvulnerableToggled(object? sender, EventArgs e)
	{
		bool on = !Sim.PlayerInput.SelectedShips.Any((Ship s) => s.SelfInvulnerable);
		Game.NetManager.EnqueueInput(new MPSetInvulnerableInput(Sim.PlayerInput.SelectedShips, on));
	}

	/// <summary>
	/// Called when the player clicks to reset the crew of the selected ships.
	/// </summary>
	private void OnResetCrewClicked(object? sender, EventArgs e)
	{
		ResetCrew();
	}

	/// <summary>
	/// Adds creative-mode-specific items to the part dropdown menu.
	/// </summary>
	private void AddPartMenuItems(MenuCategory partMenu)
	{
		MenuItem destructBtn = partMenu.AddItem(Strings.KeyString("CreativeMode/PartDestruct"), null, OnPartDestructClicked);
		destructBtn.ToolTips.TextProvider = Strings.KeyString("CreativeMode/PartDestructTip");
	}

	/// <summary>
	/// Called when the player clicks to self-destruct a part.
	/// </summary>
	private async void OnPartDestructClicked(object? sender, EventArgs e)
	{
		bool flag = Inputs.General.SuppressConfirmation;
		bool flag2 = flag;
		if (!flag2)
		{
			flag2 = await TwoButtonDialog.Show(Strings.GetText("CreativeMode/ConfirmPartDestruct"), Strings.GetText("CreativeMode/PartDestructOkay")) == TwoButtonDialog.DialogResponse.Option1;
		}
		if (flag2)
		{
			MPSelfDestructPartsInput mpInput = new MPSelfDestructPartsInput(Sim.PlayerInput.SelectedParts);
			Game.NetManager.EnqueueInput(mpInput);
		}
	}

	/// <summary>
	/// Called when the user has dragged something into the window.
	/// </summary>
	private async void OnDragEnter(object? sender, DragEventArgs e)
	{
		if (e.Text == null || Game.Gui.ShipGui.BuildToolbox.SelfActive || e.Text.EndsWith(".savedgame", StringComparison.InvariantCultureIgnoreCase))
		{
			return;
		}
		_loadStateItem.IsSelected = true;
		PlaceShipState state = (PlaceShipState)Game.Gui.SelectionStates[_loadStateItem];
		state.SetShipPrototype(null, disposeOld: true);
		e.Accept = true;
		try
		{
			Ship ship = await Task.Run(async () =>
			{
				Ship result;
				await using (MemoryStream ms = new MemoryStream())
				{
					await Util.DownloadFileAsync(Ship.FixShipDownloadURL(e.Text), ms);
					ms.Position = 0L;
					using TextureData data = TextureData.LoadFrom(ms);
					string shipName = Ship.GetNameFromFilename(e.Text);
					result = Ship.Load(data, shipName, Game.LocalPlayerIndex, blueprintsOnly: true);
				}
				return result;
			});
			if (!Game.Gui.ShipGui.BuildToolbox.SelfActive)
			{
				state.SetShipPrototype(ship, disposeOld: true);
			}
			else
			{
				_loadStateItem.IsSelected = false;
			}
		}
		catch (Exception ex)
		{
			_loadStateItem.IsSelected = false;
			while (App.Director.PeekState() != Game)
			{
				await Game.UntilInput();
			}
			OneButtonDialog.Show(Strings.FormatText("Misc/LoadShipError", StringTools.EscapeForXml(ex.Message)));
		}
	}

	/// <summary>
	/// Returns the BackgroundKey to use for the SimRoot background of the specified MapNode.
	/// </summary>
	protected override BackgroundKey GetNewSimBackgroundKey(MapNode mapNode, Rand rand)
	{
		ID<BackgroundStyleRules> style = GameApp.Rules.Game.Backgrounds.Styles[0].ID;
		return new BackgroundKey(style, rand.UInt64());
	}

	[Rpc(Mode = TransmitMode.Unreliable)]
	private void SetMouseLocRpc(Vector2 worldMouseLoc, bool isMap, RpcInfo rpcInfo)
	{
		if (OtherPlayerWorldMouseLocs.TryGetValue(rpcInfo.SenderID, out CursorLoc cl))
		{
			cl.Target = worldMouseLoc;
			cl.IsMap = isMap;
		}
		else
		{
			OtherPlayerWorldMouseLocs[rpcInfo.SenderID] = new CursorLoc(worldMouseLoc, isMap);
		}
	}
}
