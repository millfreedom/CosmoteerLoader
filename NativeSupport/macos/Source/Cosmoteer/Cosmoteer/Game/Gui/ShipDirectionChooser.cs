using System;
using System.Linq;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Gui;
using Cosmoteer.Ships;
using Halfling.Geometry;
using Halfling.Gui;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Allows the player to modify a ship's "forward" direction.
/// </summary>
internal class ShipDirectionChooser : LayoutBox
{
	private readonly GameRoot _game;

	private readonly ListItem _upLeft;

	private readonly ListItem _up;

	private readonly ListItem _upRight;

	private readonly ListItem _right;

	private readonly ListItem _downRight;

	private readonly ListItem _down;

	private readonly ListItem _downLeft;

	private readonly ListItem _left;

	private readonly ShipIconButton _icon;

	/// <summary>
	/// Creates a new ShipDirectionChooser.
	/// </summary>
	public ShipDirectionChooser(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		_game = game;
		NineSlice.Flags = NineSliceFlags.None;
		AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_upLeft = new ListItem(WidgetRules.Instance.ArrowUpLeft);
		_upLeft.Rect = new Rect(0f, 0f, 48f, 48f);
		_upLeft.Clicked += delegate
		{
			SetFlightDirection(ShipFlightDirection.UpLeft);
		};
		AddChild(_upLeft);
		_up = new ListItem(WidgetRules.Instance.ArrowUp);
		_up.Rect = new Rect(48f, 0f, 48f, 48f);
		_up.Clicked += delegate
		{
			SetFlightDirection(ShipFlightDirection.Up);
		};
		AddChild(_up);
		_upRight = new ListItem(WidgetRules.Instance.ArrowUpRight);
		_upRight.Rect = new Rect(96f, 0f, 48f, 48f);
		_upRight.Clicked += delegate
		{
			SetFlightDirection(ShipFlightDirection.UpRight);
		};
		AddChild(_upRight);
		_right = new ListItem(WidgetRules.Instance.ArrowRight);
		_right.Rect = new Rect(96f, 48f, 48f, 48f);
		_right.Clicked += delegate
		{
			SetFlightDirection(ShipFlightDirection.Right);
		};
		AddChild(_right);
		_downRight = new ListItem(WidgetRules.Instance.ArrowDownRight);
		_downRight.Rect = new Rect(96f, 96f, 48f, 48f);
		_downRight.Clicked += delegate
		{
			SetFlightDirection(ShipFlightDirection.DownRight);
		};
		AddChild(_downRight);
		_down = new ListItem(WidgetRules.Instance.ArrowDown);
		_down.Rect = new Rect(48f, 96f, 48f, 48f);
		_down.Clicked += delegate
		{
			SetFlightDirection(ShipFlightDirection.Down);
		};
		AddChild(_down);
		_downLeft = new ListItem(WidgetRules.Instance.ArrowDownLeft);
		_downLeft.Rect = new Rect(0f, 96f, 48f, 48f);
		_downLeft.Clicked += delegate
		{
			SetFlightDirection(ShipFlightDirection.DownLeft);
		};
		AddChild(_downLeft);
		_left = new ListItem(WidgetRules.Instance.ArrowLeft);
		_left.Rect = new Rect(0f, 48f, 48f, 48f);
		_left.Clicked += delegate
		{
			SetFlightDirection(ShipFlightDirection.Left);
		};
		AddChild(_left);
		_icon = new ShipIconButton(game, null, Settings.GetCurrentPlayerColor);
		_icon.Rect = new Rect(48f, 48f, 48f, 48f);
		_icon.StateNormalNineSlice.Flags = NineSliceFlags.None;
		_icon.InputStateController.SelfActive = false;
		AddChild(_icon);
		this.BeforeInputWhileActive(OnUpdatingUIState);
	}

	/// <summary>
	/// Called every frame to update the state of this ShipDirectionChooser.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		_icon.Ship = _game.Sim.PlayerInput.GetSingleSelectedShip();
		_upLeft.IsSelected = _game.Sim.PlayerInput.SelectedShips.Any((Ship ship) => ship.Metadata.FlightDirection.Displayed == ShipFlightDirection.UpLeft);
		_up.IsSelected = _game.Sim.PlayerInput.SelectedShips.Any((Ship ship) => ship.Metadata.FlightDirection.Displayed == ShipFlightDirection.Up);
		_upRight.IsSelected = _game.Sim.PlayerInput.SelectedShips.Any((Ship ship) => ship.Metadata.FlightDirection.Displayed == ShipFlightDirection.UpRight);
		_right.IsSelected = _game.Sim.PlayerInput.SelectedShips.Any((Ship ship) => ship.Metadata.FlightDirection.Displayed == ShipFlightDirection.Right);
		_downRight.IsSelected = _game.Sim.PlayerInput.SelectedShips.Any((Ship ship) => ship.Metadata.FlightDirection.Displayed == ShipFlightDirection.DownRight);
		_down.IsSelected = _game.Sim.PlayerInput.SelectedShips.Any((Ship ship) => ship.Metadata.FlightDirection.Displayed == ShipFlightDirection.Down);
		_downLeft.IsSelected = _game.Sim.PlayerInput.SelectedShips.Any((Ship ship) => ship.Metadata.FlightDirection.Displayed == ShipFlightDirection.DownLeft);
		_left.IsSelected = _game.Sim.PlayerInput.SelectedShips.Any((Ship ship) => ship.Metadata.FlightDirection.Displayed == ShipFlightDirection.Left);
	}

	/// <summary>
	/// Sets the flight direction of the currently-selected ship.
	/// </summary>
	private void SetFlightDirection(ShipFlightDirection sfd)
	{
		foreach (Ship ship in _game.Sim.PlayerInput.SelectedShips)
		{
			_game.NetManager.EnqueueInput(new MPSetFlightDirectionInput(ship, sfd));
		}
	}
}
