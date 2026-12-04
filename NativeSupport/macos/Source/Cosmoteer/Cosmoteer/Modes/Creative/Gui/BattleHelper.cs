using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Bullets;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.AI;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Simulation.Cameras;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Dialogs;
using Halfling.Gui.Quick;
using Halfling.Gui.Quick.Components;
using Halfling.Pooling;

namespace Cosmoteer.Modes.Creative.Gui;

/// <summary>
/// A user interface that assists with setting up battles.
/// </summary>
internal class BattleHelper : QuickWindowBox
{
	private readonly GameRoot _game;

	private List<(string Name, string Filepath, Ship Ship)> _player1Ships = new List<(string, string, Ship)>();

	private List<(string Name, string Filepath, Ship Ship)> _player2Ships = new List<(string, string, Ship)>();

	private ShipAIRules? _ai = GameApp.Rules.ShipAIs.Values.FirstOrDefault((ShipAIRules ai) => ai.IsCreativeModeDefault);

	private bool _autoCamera;

	private float _playerDist = 600f;

	private float _shipDist = 50f;

	private readonly float _doodadBufferDist = 500f;

	/// <summary>
	/// Creates a new BattleHelper.
	/// </summary>
	public BattleHelper(GameRoot game)
		: base(null)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		_game = game;
		TitleTextProvider = Strings.KeyString("CreativeMode/BattleHelper/Title");
		BoundsProvider = game.Gui.RootWidget;
		Children.BorderPadding = new Borders(5f);
		Children.WidgetPadding = new Vector2(5f, 5f);
		QuickWidgetManager quickWidgetManager = QuickWidgetManager;
		quickWidgetManager.Callback = (QuickGuiCallback)Delegate.Combine(quickWidgetManager.Callback, new QuickGuiCallback(OnEditorGui));
		MenuCategory settingsMenu = new MenuCategory(WidgetRules.Instance.HamburgerMenuDown);
		settingsMenu.DockMode = DockMode.Right;
		settingsMenu.Components.Add(new QuickWidgetManager(OnSettingsMenuGui, settingsMenu.MenuBox));
		TitleBox.DockedChildren.Add(settingsMenu);
		WidgetRules.AddDialogTweens(this);
		BeforeFrameInput += OnAutomateCamera;
		game.MapShown += OnCloseClicked;
	}

	/// <summary>
	/// Called continuously to generate the battle helper GUI.
	/// </summary>
	private void OnEditorGui(QuickGui gui)
	{
		gui.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		gui.Label(Strings.GetText("CreativeMode/BattleHelper/Player1"), QuickWidgetModifiers.FontStyle(FontStyle.Bold));
		OnPlayerGui(gui, _player1Ships, 0);
		gui.EmptySpace(20f);
		gui.Label(Strings.GetText("CreativeMode/BattleHelper/Player2"), QuickWidgetModifiers.FontStyle(FontStyle.Bold));
		OnPlayerGui(gui, _player2Ships, 1);
		gui.EmptySpace(20f);
		using (gui.LayoutRegion(LayoutAlgorithms.TileTopLeftHorizontalWrap))
		{
			bool canGo = _game.Sim.IsPaused.Displayed && _player1Ships.Count > 0 && _player2Ships.Count > 0;
			if (gui.Button(Strings.GetText("CreativeMode/BattleHelper/Go"), QuickWidgetModifiers.AutoWidth, QuickWidgetModifiers.MinAutoWidth(75f), QuickWidgetModifiers.Height(50f), canGo ? null : QuickWidgetModifiers.InputDisabled))
			{
				_game.Sim.IsPaused = new MPValue<bool>(value: false);
			}
			bool canReset = _player1Ships.Count > 0 && _player2Ships.Count > 0;
			if (gui.Button(Strings.GetText("CreativeMode/BattleHelper/Reset"), QuickWidgetModifiers.AutoWidth, QuickWidgetModifiers.MinAutoWidth(75f), QuickWidgetModifiers.Height(50f), canReset ? null : QuickWidgetModifiers.InputDisabled))
			{
				Reset();
			}
			if (gui.Button(Strings.GetText("CreativeMode/BattleHelper/ResetSwap"), QuickWidgetModifiers.AutoWidth, QuickWidgetModifiers.MinAutoWidth(75f), QuickWidgetModifiers.Height(50f), canReset ? null : QuickWidgetModifiers.InputDisabled))
			{
				Util.Swap(ref _player1Ships, ref _player2Ships);
				Reset();
			}
			bool canClear = _player1Ships.Count > 0 || _player2Ships.Count > 0;
			if (gui.Button(Strings.GetText("CreativeMode/BattleHelper/Clear"), QuickWidgetModifiers.AutoWidth, QuickWidgetModifiers.MinAutoWidth(75f), QuickWidgetModifiers.Height(50f), canClear ? null : QuickWidgetModifiers.InputDisabled))
			{
				Clear();
			}
		}
	}

	/// <summary>
	/// Resets the battle, respawning all ships.
	/// </summary>
	private void Reset()
	{
		List<(string, string, Ship)> player1Ships = new List<(string, string, Ship)>(_player1Ships);
		List<(string, string, Ship)> player2Ships = new List<(string, string, Ship)>(_player2Ships);
		ClearBattlefield();
		_player1Ships.Clear();
		_player2Ships.Clear();
		ReAddShips(player1Ships, 0);
		ReAddShips(player2Ships, 1);
		MoveAllShipsToAvoidDoodads();
		_game.Sim.IsPaused = new MPValue<bool>(value: true);
		_game.Sim.Clock.ScaleFactor = 0f;
		BoundCurrentShips();
	}

	/// <summary>
	/// Stops the battle and clears all ships.
	/// </summary>
	private void Clear()
	{
		ClearBattlefield();
		_player1Ships.Clear();
		_player2Ships.Clear();
		_game.Sim.IsPaused = new MPValue<bool>(value: true);
		_game.Sim.Clock.ScaleFactor = 0f;
	}

	/// <summary>
	/// Called continuously to generate the GUI for a specific player.
	/// </summary>
	private void OnPlayerGui(QuickGui gui, List<(string Name, string Filepath, Ship Ship)> ships, int playerIndex)
	{
		int totalCost = 0;
		int totalCrew = 0;
		for (int i = 0; i < ships.Count; i++)
		{
			var (name, _, ship) = ships[i];
			using (gui.LayoutRegion(null, QuickWidgetModifiers.DisableAutoHeight, QuickWidgetModifiers.Height(28f)))
			{
				if (gui.Button("X", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(28f)))
				{
					if (ship.ExistsInSim(_game.Sim))
					{
						_game.Sim.Ships.Remove(ship, dispose: true, handleLostShip: true);
					}
					ships.RemoveAt(i);
					break;
				}
				totalCost += ship.TotalPhysicalValue;
				totalCrew += ship.Crew.Assigned.Count;
				string text = Strings.FormatText("CreativeMode/BattleHelper/ShipFmt", StringTools.EscapeForXml(name), ship.TotalPhysicalValue.ToXmlCostString(), ship.Crew.Assigned.Count);
				gui.Label(text, QuickWidgetModifiers.TextAlignLeft, QuickWidgetModifiers.XmlFormatting, QuickWidgetModifiers.PercentileRect(0f, 0f, 100f, 100f));
			}
		}
		if (ships.Count > 1)
		{
			string text2 = Strings.FormatText("CreativeMode/BattleHelper/TotalFmt", totalCost.ToXmlCostString(), totalCrew);
			gui.Label(text2, QuickWidgetModifiers.TextAlignLeft, QuickWidgetModifiers.XmlFormatting);
		}
		if (gui.Button(Strings.GetText("CreativeMode/BattleHelper/AddShip")))
		{
			OnAddShip(ships, playerIndex);
		}
	}

	/// <summary>
	/// Called when the player clicks to add a ship to a player's fleet.
	/// </summary>
	private async void OnAddShip(List<(string Name, string Filepath, Ship Ship)> ships, int playerIndex)
	{
		string filepath = await ShipLibraryDialog.Show(ShipDialogMode.Load);
		if (filepath == null)
		{
			return;
		}
		Ship ship = Ship.TryLoad(filepath, showErrorDialog: true, playerIndex, blueprintsOnly: false, centerOnZero: false, spawnWithCrew: true, initializeToMax: true, builtByPlayer: true);
		if (ship == null)
		{
			return;
		}
		try
		{
			Vector2 loc = GetShipTransform(ship, playerIndex).Location;
			Circle c = new Circle(in loc, ship.WorldBoundingRadius);
			using TempList<Ship> blockingShips = TempList<Ship>.Alloc();
			_game.Sim.Ships.DetFindIntersectingWith(c, blockingShips);
			if (blockingShips.Count > 0)
			{
				if (await TwoButtonDialog.Show(Strings.GetText("CreativeMode/BattleHelper/SpawnBlocked")) != TwoButtonDialog.DialogResponse.Option1)
				{
					return;
				}
				foreach (Ship s in blockingShips)
				{
					_game.Sim.Ships.Remove(s, dispose: true, handleLostShip: true);
				}
			}
			bool flag = ship.UpdateBlueprintValidity();
			bool flag2 = flag;
			if (!flag2)
			{
				flag2 = await TwoButtonDialog.Show(Strings.GetText("CreativeMode/IllegalShipWarning")) == TwoButtonDialog.DialogResponse.Option1;
			}
			if (flag2)
			{
				_game.Sim.Ships.Add(ship);
				InitShip(ship, playerIndex, ships.Count);
				ships.Add((ship.Metadata.PlainShipName, filepath, ship));
				MoveAllShipsToAvoidDoodads();
				_game.Sim.IsPaused = new MPValue<bool>(value: true);
				_game.Sim.Clock.ScaleFactor = 0f;
				if (_autoCamera)
				{
					_game.Sim.Camera.ViewController.FocusOn(ship, append: false, playSound: false, cancelOnArrival: false, setFrameOfReference: false, setFrameOfRotation: false, zeroFRRotation: false, clearFrameOfReference: true, clearFrameOfRotation: true);
					float size = ship.BlueprintParts.GetWorldBoundingRadius(1f) * 2f;
					_game.Sim.Camera.ViewController.ZoomToFit(new Vector2(size, size));
				}
			}
		}
		finally
		{
			if (ship.Sim == null)
			{
				ship.Dispose();
			}
		}
	}

	/// <summary>
	/// Moves all the ships in the BattleHelper out of any AvoidableDoodads.
	/// </summary>
	private void MoveAllShipsToAvoidDoodads()
	{
		if (_player1Ships.Count == 0 && _player2Ships.Count == 0)
		{
			return;
		}
		for (int i = 0; i < _game.Sim.Doodads.AvoidableDoodads.Count; i++)
		{
			Circle shipsCircle = Circle.Zero;
			if (_player1Ships.Count > 0)
			{
				shipsCircle = _player1Ships[0].Ship.DetWorldBoundingCircle;
			}
			if (_player2Ships.Count > 0)
			{
				shipsCircle = ((_player1Ships.Count != 0) ? Circle.BoundCircles(shipsCircle, _player2Ships[0].Ship.DetWorldBoundingCircle) : _player2Ships[0].Ship.DetWorldBoundingCircle);
			}
			for (int j = 1; j < _player1Ships.Count; j++)
			{
				shipsCircle = Circle.BoundCircles(shipsCircle, _player1Ships[j].Ship.DetWorldBoundingCircle);
			}
			for (int k = 1; k < _player2Ships.Count; k++)
			{
				shipsCircle = Circle.BoundCircles(shipsCircle, _player2Ships[k].Ship.DetWorldBoundingCircle);
			}
			IAvoidableDoodad doodad = _game.Sim.Doodads.AvoidableDoodads[i];
			Circle doodadCircle = doodad.WorldCircle;
			if (!doodadCircle.IntersectsWith(in shipsCircle))
			{
				continue;
			}
			foreach (var player1Ship in _player1Ships)
			{
				Ship ship = player1Ship.Ship;
				ship.WorldCenter = new Vector2(doodadCircle.Center.X + doodadCircle.Radius + _doodadBufferDist, ship.WorldCenter.Y);
				_game.Sim.Ships.RefreshShipPosition(ship);
			}
			foreach (var player2Ship in _player2Ships)
			{
				Ship ship2 = player2Ship.Ship;
				ship2.WorldCenter = new Vector2(doodadCircle.Center.X + doodadCircle.Radius + _playerDist + _doodadBufferDist, ship2.WorldCenter.Y);
				_game.Sim.Ships.RefreshShipPosition(ship2);
			}
			i = -1;
		}
	}

	/// <summary>
	/// Called to initialize the position and A.I. of a ship.
	/// </summary>
	private void InitShip(Ship ship, int playerIndex, int shipIndex)
	{
		(Vector2 Location, Direction Rotation) shipTransform = GetShipTransform(ship, playerIndex);
		Vector2 loc = shipTransform.Location;
		Direction rot = shipTransform.Rotation;
		ship.WorldRotation = rot;
		ship.WorldCenter = loc;
		ship.AI = ((_ai != null) ? new ShipAI(_ai) : null);
		_game.Sim.Ships.RefreshShipPosition(ship);
	}

	/// <summary>
	/// Returns the location and rotation for the specified ship.
	/// </summary>
	private (Vector2 Location, Direction Rotation) GetShipTransform(Ship ship, int playerIndex)
	{
		List<(string, string, Ship)> curShips = ((playerIndex == 0) ? _player1Ships : _player2Ships);
		float? bottom = null;
		foreach (var item in curShips)
		{
			Ship ship2 = item.Item3;
			if (ship2 != ship)
			{
				float b = ship2.WorldBoundingCircle.BoundingRect.Bottom;
				bottom = (bottom.HasValue ? new float?(Mathx.Max(bottom.Value, b)) : new float?(b));
			}
		}
		Vector2 loc = new Vector2(_playerDist * (float)playerIndex, bottom.HasValue ? (bottom.Value + _shipDist + ship.WorldBoundingCircle.Radius) : 0f);
		Direction rot = (Direction)(0f - (float)ship.FlightDirection) + (float)Angle.OneEighty * (float)playerIndex;
		return (Location: loc, Rotation: rot);
	}

	/// <summary>
	/// Called continuously to generate the settings menu GUI.
	/// </summary>
	private void OnSettingsMenuGui(QuickGui gui)
	{
		bool open;
		using (gui.MenuSubCategory(Strings.GetText("CreativeMode/BattleHelper/AI"), out open))
		{
			if (open)
			{
				foreach (ShipAIRules ai in GameApp.Rules.ShipAIs.Values)
				{
					if (ai.IsAvailableInCreativeMode)
					{
						string name = ai.NameKey?.Text ?? Strings.GetText("Misc/Unknown");
						if (gui.MenuToggleItem(ToggleButton.Style.Radio, name, _ai == ai) && _ai != ai)
						{
							_ai = ai;
						}
					}
				}
			}
		}
		gui.MenuToggleItem(ToggleButton.Style.Check, Strings.GetText("CreativeMode/BattleHelper/AutoCamera"), ref _autoCamera);
		gui.Label(Strings.GetText("CreativeMode/BattleHelper/AutoCameraLbl"), QuickWidgetModifiers.XmlFormatting, QuickWidgetModifiers.TextAlignLeft);
		using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.DisableAutoHeight, QuickWidgetModifiers.Height(28f), QuickWidgetModifiers.AutoWidth))
		{
			gui.Label(Strings.GetText("CreativeMode/BattleHelper/PlayerDistance"), QuickWidgetModifiers.AutoWidth, QuickWidgetModifiers.TextAlignLeft);
			gui.SingleEditField(ref _playerDist, QuickWidgetModifiers.Dock(DockMode.Right), QuickWidgetModifiers.AutoWidth, QuickWidgetModifiers.MinAutoWidth(100f));
		}
		using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.DisableAutoHeight, QuickWidgetModifiers.Height(28f), QuickWidgetModifiers.AutoWidth))
		{
			gui.Label(Strings.GetText("CreativeMode/BattleHelper/ShipDistance"), QuickWidgetModifiers.AutoWidth, QuickWidgetModifiers.TextAlignLeft);
			gui.SingleEditField(ref _shipDist, QuickWidgetModifiers.Dock(DockMode.Right), QuickWidgetModifiers.AutoWidth, QuickWidgetModifiers.MinAutoWidth(100f));
		}
	}

	/// <summary>
	/// Called every frame to automate the game camera.
	/// </summary>
	private void OnAutomateCamera(object? sender, EventArgs eventArgs)
	{
		if (Inputs.CreativeMode.AutoBattleCamera.WasPressed)
		{
			_autoCamera = !_autoCamera;
		}
		if (_autoCamera && !_game.Sim.IsPaused.Displayed && _player1Ships.Count != 0 && _player2Ships.Count != 0)
		{
			BoundCurrentShips();
		}
	}

	/// <summary>
	/// Updates the position and zoom of the camera to contain all of the ships in the battle.
	/// </summary>
	private void BoundCurrentShips()
	{
		TempHashSet<Ship> ships = TempHashSet<Ship>.Alloc();
		try
		{
			foreach (Ship ship in _game.Sim.Ships.SignificantShips)
			{
				_AddShip(ship);
			}
			foreach (var player1Ship in _player1Ships)
			{
				Ship ship2 = player1Ship.Ship;
				_AddShip(ship2);
			}
			foreach (var player2Ship in _player2Ships)
			{
				Ship ship3 = player2Ship.Ship;
				_AddShip(ship3);
			}
			if (ships.Count == 0)
			{
				return;
			}
			using TempList<Circle> shipCircles = TempList<Circle>.Alloc();
			foreach (Ship ship4 in ships)
			{
				shipCircles.Add(ship4.WorldBoundingCircle);
			}
			RotRect totalBounds = RotRect.BoundCircles(_game.Sim.Camera.WorldRotation, shipCircles);
			_game.Sim.Camera.ViewController.FocusOn(new FixedPointFocusTarget(totalBounds.Center), append: false, playSound: false, cancelOnArrival: false, setFrameOfReference: false, setFrameOfRotation: false, zeroFRRotation: false, clearFrameOfReference: true, clearFrameOfRotation: true);
			_game.Sim.Camera.ViewController.ZoomToFit(totalBounds.Size);
		}
		finally
		{
			if (ships != null)
			{
				((IDisposable)ships).Dispose();
			}
		}
		void _AddShip(Ship ship5)
		{
			if (ship5.ExistsInSim(_game.Sim) && ship5.IsSignificant)
			{
				ships.Add(ship5);
				Ship target = (ship5.Commands.CurDisplayedCommand as IAttackCommand)?.Target;
				if (target != null && target.ExistsInSim(_game.Sim))
				{
					ships.Add(target);
				}
			}
		}
	}

	/// <summary>
	/// Removes all ships and bullets from the game.
	/// </summary>
	private void ClearBattlefield()
	{
		using TempList<Ship> ships = TempList<Ship>.Alloc();
		ships.AddRange(_game.Sim.Ships);
		foreach (Ship ship in ships)
		{
			_game.Sim.Ships.Remove(ship, dispose: true, handleLostShip: true);
		}
		using TempList<Bullet> bullets = TempList<Bullet>.Alloc();
		bullets.AddRange(_game.Sim.Bullets);
		foreach (Bullet bullet in bullets)
		{
			_game.Sim.Bullets.Remove(bullet);
		}
	}

	/// <summary>
	/// Re-adds the specified list of ships to the game.
	/// </summary>
	private void ReAddShips(List<(string Name, string Filepath, Ship Ship)> ships, int playerIndex)
	{
		for (int i = 0; i < ships.Count; i++)
		{
			(string Name, string Filepath, Ship Ship) tuple = ships[i];
			string name = tuple.Name;
			string filepath = tuple.Filepath;
			Ship ship = Ship.TryLoad(filepath, showErrorDialog: true, playerIndex, blueprintsOnly: false, centerOnZero: false, spawnWithCrew: true, initializeToMax: true, builtByPlayer: true);
			if (ship != null)
			{
				_game.Sim.Ships.Add(ship);
				InitShip(ship, playerIndex, i);
				List<(string, string, Ship)> playerShips = ((playerIndex == 0) ? _player1Ships : _player2Ships);
				playerShips.Add((name, filepath, ship));
			}
		}
	}
}
