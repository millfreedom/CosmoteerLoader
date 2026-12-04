using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Creative.MPInputs;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Animation;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Dialogs;
using Halfling.Gui.Triggers.TweenTriggers;
using Halfling.Network;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// The GUI that appears when ships are spooling their FTL drives.
/// </summary>
internal class FtlJumpGui : WindowBox
{
	/// <summary>
	/// A button that displays a ship's FTL status and can be clicked to select/focus that ship.
	/// </summary>
	private class ShipStatus : Widget
	{
		private readonly GameRoot _game;

		private readonly Ship _ship;

		private readonly Label _statusLbl;

		private readonly Label _costLbl;

		/// <summary>
		/// Creates a new ShipStatus for the specified ship.
		/// </summary>
		public ShipStatus(GameRoot game, Ship ship)
		{
			if (game == null)
			{
				throw new ArgumentNullException("game");
			}
			if (ship == null)
			{
				throw new ArgumentNullException("ship");
			}
			_game = game;
			_ship = ship;
			Width = 74f;
			Height = 109f;
			_costLbl = new Label();
			_costLbl.Rect = new Rect(0f, 0f, Width, 24f);
			_costLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
			_costLbl.TextRenderer.XmlFormatting = true;
			_costLbl.TextRenderer.VAlignment = VAlignment.Top;
			_costLbl.TextRenderer.FontSize = 16;
			_costLbl.TextRenderer.OversizeMode = OversizeMode.Shrink;
			Components.Add(new WidgetSingleChild<Label>(this, _costLbl));
			ShipIconButton logo = new ShipIconButton(game, ship, () => ship.GetAllegianceColor());
			logo.Rect = new Rect(5f, _costLbl.Bottom, 64f, 64f);
			logo.StateNormalNineSlice.Flags = NineSliceFlags.None;
			logo.StateHighlightedNineSlice.Flags = NineSliceFlags.None;
			logo.StatePressedNineSlice.Flags = NineSliceFlags.None;
			logo.StateDisabledNineSlice.Flags = NineSliceFlags.None;
			logo.Clicked += OnShipLogoClicked;
			Components.Add(new WidgetSingleChild<ShipIconButton>(this, logo));
			_statusLbl = new Label();
			_statusLbl.Rect = new Rect(0f, logo.Bottom + 4f, Width, 20f);
			_statusLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
			_statusLbl.TextRenderer.XmlFormatting = true;
			_statusLbl.TextRenderer.VAlignment = VAlignment.Center;
			_statusLbl.TextRenderer.FontStyle = FontStyle.Bold;
			Components.Add(new WidgetSingleChild<Label>(this, _statusLbl));
			BeforeFrameInput += OnUpdateStatus;
			OnUpdateStatus(null, null);
		}

		/// <summary>
		/// Called every frame to update the FTL status display.
		/// </summary>
		private void OnUpdateStatus(object? sender, EventArgs? e)
		{
			if (!_ship.ExistsInSim(_game.Sim))
			{
				return;
			}
			int cost = 0;
			int available = 0;
			if (_game.DestinationMapNode.Confirmed != null)
			{
				if (_ship.Ftl.HasFtlDrives)
				{
					using TempList<MapNode> path = TempList<MapNode>.Alloc();
					_game.Map.Nodes.FindPathTo(_game.DestinationMapNode.Confirmed, path, requireJumpable: true);
					cost = ((path.Count >= 2) ? _ship.Ftl.GetTotalFtlMapJumpFuelCost(path) : 0);
					available = _ship.Ftl.GetTotalFuel();
					_costLbl.SelfActive = true;
					_costLbl.Text = cost.ToXmlFuelCostAndAvailableString(available);
				}
				else
				{
					_costLbl.SelfActive = false;
				}
			}
			if (!_ship.Ftl.HasFtlDrives || !_ship.Commands.CanExecuteCommands)
			{
				_statusLbl.Text = Strings.GetText("Hud/FtlStatusNoFtl");
			}
			else if (cost > available)
			{
				_statusLbl.Text = Strings.GetText("Hud/FtlStatusNeedFuel");
			}
			else if (_ship.Commands.CurDisplayedCommand is FtlGateJumpCommand)
			{
				if (_ship.Ftl.IsReadyToJump)
				{
					_statusLbl.Text = Strings.GetText("Hud/FtlStatusReady");
					return;
				}
				_statusLbl.Text = Strings.FormatText("Hud/FtlStatusPercentFmt", (int)(_ship.Ftl.FtlReadinessProgress * 100f));
			}
			else
			{
				_statusLbl.Text = Strings.GetText("Hud/FtlStatusCanceled");
			}
		}

		/// <summary>
		/// Called when the player clicks the ship logo button.
		/// </summary>
		private void OnShipLogoClicked(object? sender, EventArgs e)
		{
			if ((bool)Inputs.Game.AppendSelection)
			{
				_game.Sim.PlayerInput.SelectShip(_ship);
				App.Audio.Play(_game.Sim.Rules.SimGui.ShipSelectSound, AudioGroups.Interface);
			}
			else
			{
				_game.Sim.PlayerInput.SelectSingleShip(_ship, playSound: true);
				_game.Sim.Camera.ViewController.FocusOn(_ship, append: false, playSound: false, cancelOnArrival: false, setFrameOfReference: true, Inputs.View.FocusCursorMode, zeroFRRotation: true, clearFrameOfReference: false, clearFrameOfRotation: true);
			}
		}
	}

	private readonly Button _jumpBtn;

	private readonly Label _waitingLbl;

	private readonly Dictionary<Ship, ShipStatus> _ships = new Dictionary<Ship, ShipStatus>();

	private bool _wereAllShipsReadyToJump;

	/// <summary>
	/// Gets the GameRoot that owns this FtlJumpGui.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Creates the FtlJumpGui.
	/// </summary>
	public FtlJumpGui(GameRoot game, GameGui gameGui)
		: base(WidgetRules.Instance.FixedWindowBox)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (gameGui == null)
		{
			throw new ArgumentNullException("gameGui");
		}
		Game = game;
		SelfActive = false;
		Name = "FtlJumpGui";
		AnchorRect = AnchorPresets.TopCenter;
		Height = 155f;
		AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		AutoSize.MinHeight = Height;
		AutoSize.Anchor = new Vector2(0.5f, 0f);
		AutoSize.Bounds = new PaddedRectProvider(gameGui.ScaledBoundsProvider, new Borders(150f, 0f, 150f, 0f));
		ResizeController.SelfActive = false;
		DragController.SelfActive = false;
		TitleBox.NineSlice.Flags = NineSliceFlags.None;
		CloseButton.SelfActive = false;
		TitleLabel.TextProvider = Strings.KeyString("Hud/FtlGuiTitle");
		TitleLabel.TextRenderer.OversizeMode = OversizeMode.Wrap;
		TitleLabel.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		TitleLabel.AutoSize.MinHeight = TitleBox.Height;
		TitleBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		TitleBox.AutoSize.MinHeight = TitleBox.Height;
		Children.BorderPadding = new Borders(0f, 0f, 0f, 10f);
		Children.ClipPadding = new Borders(10f, 0f, 10f, 0f);
		Children.WidgetPadding = new Vector2(10f, 10f);
		Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontal;
		_waitingLbl = new Label();
		_waitingLbl.TextRenderer.HAlignment = HAlignment.Center;
		_waitingLbl.TextRenderer.OversizeMode = OversizeMode.Wrap;
		_waitingLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_waitingLbl.AutoSize.HeightPadding = 10f;
		_waitingLbl.DockMode = DockMode.Bottom;
		DockedChildren.Add(_waitingLbl);
		LayoutBox buttonsBox = new LayoutBox();
		buttonsBox.DockMode = DockMode.Right;
		buttonsBox.Width = 140f;
		buttonsBox.NineSlice.Flags = NineSliceFlags.None;
		buttonsBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		buttonsBox.Children.BorderPadding = new Borders(0f, 0f, 10f, 10f);
		buttonsBox.Children.WidgetPadding = new Vector2(10f, 10f);
		DockedChildren.Add(buttonsBox);
		_jumpBtn = new Button();
		_jumpBtn.Height = 70f;
		_jumpBtn.ToolTips.TextProvider = Strings.KeyString("Hud/FtlDoJumpTip");
		_jumpBtn.Hotkey = Inputs.Game.DoFtlJump;
		_jumpBtn.StateNormalTextRenderer.XmlFormatting = true;
		_jumpBtn.StateHighlightedTextRenderer.XmlFormatting = true;
		_jumpBtn.StatePressedTextRenderer.XmlFormatting = true;
		_jumpBtn.StateDisabledTextRenderer.XmlFormatting = true;
		_jumpBtn.Clicked += OnJumpClicked;
		buttonsBox.AddChild(_jumpBtn);
		Button cancelBtn = new Button(WidgetRules.Instance.BadButton);
		cancelBtn.Height = 30f;
		cancelBtn.TextProvider = Strings.KeyString("Hud/FtlCancelJump");
		cancelBtn.ToolTips.TextProvider = Strings.KeyString("Hud/FtlCancelJumpTip");
		cancelBtn.Hotkey = Inputs.Game.CancelFtlJump;
		cancelBtn.Clicked += OnCancelClicked;
		buttonsBox.AddChild(cancelBtn);
		Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
		{
			widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
			widget.Animator.AddActiveInfluencer(new OffsetInfluencer(new Vector2(0f, -50f), () => 1f - weightFunc(), forceWidgetRendering: true));
		})
		{
			InTime = 0.3f,
			OutTime = 0.3f,
			DontAnimateAtFull = true
		});
		RenderingActivated += OnRenderingActivated;
		BeforeFrameInput += OnUpdatingUIState;
		WidgetRules.AddBlur(this);
	}

	/// <summary>
	/// Called when rendering of this widget has been activated.
	/// </summary>
	private void OnRenderingActivated(object? sender, EventArgs e)
	{
		Root.AddOneTimePreInputOrDrawCallback((IGuiRoot _) =>
		{
			Left = 0f;
			Right = 0f;
		}, int.MaxValue);
	}

	/// <summary>
	/// Called when the UI state should be updated.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		SelfActive = !Game.IsDoingNodeJump && Game.MapDisplayFactor <= 0f && Game.DestinationMapNode.Confirmed != null && Sim.Ships.HumanPlayerSignificantShips.Any((Ship s) => s.Ftl.IsPreparingToGateJump);
		if (!SelfActive)
		{
			return;
		}
		if (Game.Gui.PausedLabel.IsActive)
		{
			Y = Game.Gui.PausedLabel.Bottom + 10f;
		}
		else
		{
			Y = Game.Gui.GameSpeedBar.Bottom + 10f;
		}
		IEnumerable<Ship> shipsToJump = Sim.Ships.LocalPlayerSignificantShips.Where((Ship s) => s.Ftl.IsReadyToJump);
		bool canAfford = false;
		int jumpFuelCost = ((Game.DestinationMapNode.Confirmed != null) ? Game.Map.GetTotalFtlJumpFuelCost(shipsToJump, Game.DestinationMapNode.Confirmed, out canAfford, out var _) : 0);
		_jumpBtn.SelfInputActive = ((!Game.IsGameSavingBlocked && !Game.PlayersReadyToJump.Contains(Game.NetManager.LocalPlayerID)) & canAfford) && Sim.Ships.HumanPlayerSignificantShips.Any((Ship s) => s.Ftl.IsReadyToJump);
		_jumpBtn.Text = Strings.FormatText("Hud/FtlDoJumpFmt", jumpFuelCost.ToXmlFuelCostString(canAfford));
		_waitingLbl.SelfActive = Game.HumanPlayerCount > 1;
		if (_waitingLbl.SelfActive)
		{
			int waitingCount = Game.HumanPlayersByID.Keys.Count((MessengerID id) => !Game.PlayersReadyToJump.Contains(id));
			if (waitingCount == 1 && !Game.PlayersReadyToJump.Contains(Game.NetManager.LocalPlayerID))
			{
				_waitingLbl.Text = Strings.GetText("Hud/FtlWaitingYou");
			}
			else
			{
				_waitingLbl.Text = Strings.FormatText("Hud/FtlWaitingCountFmt", waitingCount);
			}
		}
		if (IsRenderingActive)
		{
			using (TempHashSet<Ship> curShips = TempHashSet<Ship>.Alloc())
			{
				foreach (Ship ship in Sim.Ships.HumanPlayerSignificantShips)
				{
					curShips.Add(ship);
				}
				using TempList<Ship> toRemove = TempList<Ship>.Alloc();
				foreach (Ship ship2 in _ships.Keys)
				{
					if (!curShips.Contains(ship2))
					{
						toRemove.Add(ship2);
					}
				}
				foreach (Ship ship3 in toRemove)
				{
					Children.Remove(_ships[ship3]);
					_ships.Remove(ship3);
				}
				foreach (Ship ship4 in curShips)
				{
					if (!_ships.ContainsKey(ship4))
					{
						ShipStatus ssb = new ShipStatus(Game, ship4);
						Children.Add(ssb);
						_ships.Add(ship4, ssb);
					}
				}
				bool allReady = AreAllShipsReadyToJump(onlyWithCommands: true);
				if (allReady && !Game.IsDoingNodeJump && _jumpBtn.SelfInputActive && !_wereAllShipsReadyToJump)
				{
					App.Audio.Play(Sim.Rules.SimGui.FtlReadySound, AudioGroups.Interface);
				}
				_wereAllShipsReadyToJump = allReady;
				return;
			}
		}
		foreach (ShipStatus status in _ships.Values)
		{
			Children.Remove(status);
		}
		_ships.Clear();
	}

	/// <summary>
	/// Called when the player clicks the jump button.
	/// </summary>
	private async void OnJumpClicked(object? sender, EventArgs e)
	{
		if (AreAllShipsReadyToJump(onlyWithCommands: false) || await TwoButtonDialog.Show(Strings.GetText("Hud/FtlShipsNotReady")) != TwoButtonDialog.DialogResponse.Option2)
		{
			Game.NetManager.EnqueueInput(new MPReadyFtlJumpInput());
		}
	}

	/// <summary>
	/// Called when the player clicks the cancel button.
	/// </summary>
	private void OnCancelClicked(object? sender, EventArgs e)
	{
		if (Game.DestinationMapNode.Confirmed != null)
		{
			Game.NetManager.EnqueueInput(new MPSetDestinationMapNodeInput(null, playLocalSound: false));
		}
	}

	/// <summary>
	/// Returns whether all ships are currently ready to make an FTL jump.
	/// </summary>
	private bool AreAllShipsReadyToJump(bool onlyWithCommands)
	{
		if (Game.DestinationMapNode.Confirmed == null)
		{
			return false;
		}
		if (onlyWithCommands)
		{
			return Sim.Ships.LocalPlayerSignificantShips.All((Ship s) => s.Ftl.IsReadyToJump || !(s.Commands.CurDisplayedCommand is FtlGateJumpCommand));
		}
		return Sim.Ships.LocalPlayerSignificantShips.All((Ship s) => s.Ftl.IsReadyToJump);
	}
}
