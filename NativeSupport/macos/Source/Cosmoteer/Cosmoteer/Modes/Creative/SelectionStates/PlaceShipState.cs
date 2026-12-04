using System;
using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Dialogs;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative.SelectionStates;

/// <summary>
/// The state active when the place/load ship button is selected.
/// </summary>
internal class PlaceShipState : BaseSelectionState
{
	/// <summary>
	/// Places a ship into a creative mode game.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "PlaceShip")]
	public class MPPlaceShipInput : MPInput
	{
		private readonly bool _localAppend;

		/// <summary>
		/// The ship blueprint prototype that will be used to generate the actual ship.
		/// </summary>
		[Serialize(OverrideSerializer = typeof(WholeShipSerializer), OverrideDeserializer = typeof(WholeShipSerializer))]
		public Ship ShipPrototype { get; private set; }

		/// <summary>
		/// The world-relative center of the ship.
		/// </summary>
		[Serialize]
		public Vector2 Center { get; private set; }

		/// <summary>
		/// The world-relative rotation of the ship.
		/// </summary>
		[Serialize]
		public Direction Rotation { get; private set; }

		/// <summary>
		/// The player index of the ship to spawn.
		/// </summary>
		[Serialize]
		public int ShipPlayerIndex { get; private set; }

		/// <summary>
		/// Whether the ship should be initialized with full resources and with crew in operating positions.
		/// </summary>
		[Serialize]
		public bool InitToMax { get; private set; }

		/// <summary>
		/// Gets the name of the ship.
		/// </summary>
		[Serialize]
		public string Name { get; private set; }

		/// <summary>
		/// Gets a modifiable list of special components to add to the spawned ship.
		/// </summary>
		[Serialize(ReadContentOnly = true)]
		public List<SpecialShipComponent> SpecialComponents { get; } = new List<SpecialShipComponent>();

		/// <summary>
		/// Needed for deserialization.
		/// </summary>
		private MPPlaceShipInput()
		{
		}

		/// <summary>
		/// Creates a new MPPlaceShipInput.
		/// </summary>
		public MPPlaceShipInput(Ship shipPrototype, Vector2 center, Direction rotation, int shipPlayerIndex, bool initToMax, string name, bool localAppend)
		{
			ShipPrototype = shipPrototype;
			Center = center;
			Rotation = rotation;
			ShipPlayerIndex = shipPlayerIndex;
			InitToMax = initToMax;
			Name = name;
			_localAppend = localAppend;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (!IsShipLocValid(game.Sim, GetShipCircle(ShipPrototype, Center)))
			{
				return;
			}
			Ship newShip = Ship.CloneFromBlueprints(ShipPrototype, ShipPlayerIndex, cloneAesthetics: true, blueprintsOnly: false, spawnCrew: true, InitToMax, builtByPlayer: true, game.Sim.Rand.UInt64());
			newShip.Metadata.PlainShipName = Name;
			newShip.Rotation = Rotation;
			newShip.WorldCenter = Center;
			foreach (SpecialShipComponent component in SpecialComponents)
			{
				newShip.AddSpecialComponent(component);
			}
			game.Sim.Ships.Add(newShip, giveDefaultCommand: true);
			if (playerID == game.NetManager.LocalPlayerID)
			{
				if (_localAppend)
				{
					game.Sim.PlayerInput.SelectShip(newShip);
				}
				else
				{
					game.Sim.PlayerInput.SelectSingleShip(newShip);
				}
				game.Sim.PlayerInput.ClearSelectedParts();
			}
		}
	}

	protected Direction _rotation;

	protected Vector2 _potentialShipLoc;

	private readonly ITextProvider? _shipName;

	private bool _pressedWhileValid;

	/// <summary>
	/// Gets the currently-set prototype ship from which the new placed ships will be cloned.
	/// </summary>
	public Ship? ShipPrototype
	{
		get;
		set
		{
			field = value;
		}
	}

	/// <summary>
	/// Gets the desired allegiance of the new ship, or null to use the current player allegiance.
	/// </summary>
	public int? Allegiance { get; init; }

	/// <summary>
	/// Invoked when this selection state has executed its action.
	/// </summary>
	public event EventHandler<EventArgs>? Executed;

	/// <summary>
	/// Creates a new PlaceShipState.
	/// </summary>
	public PlaceShipState(GameRoot game, Ship? shipPrototype, ITextProvider? shipName = null)
		: base(game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		_shipName = shipName;
		SetShipPrototype(shipPrototype, disposeOld: false);
	}

	/// <summary>
	/// Sets the prototype ship to be copied.
	/// </summary>
	/// <param name="disposeOld">If true, the old ship prototype (if there is one) will be disposed.</param>
	public void SetShipPrototype(Ship? ship, bool disposeOld)
	{
		if (ShipPrototype != ship)
		{
			if (disposeOld)
			{
				ShipPrototype?.Dispose();
			}
			ShipPrototype = ship;
			ShipPrototype?.UpdateBlueprintValidity();
			if (ship != null)
			{
				_rotation = -(float)Math.PI / 2f - ship.FlightDirection;
			}
			else
			{
				_rotation = Direction.Zero;
			}
		}
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	public override void DrawOverlay()
	{
		if (ShipPrototype == null)
		{
			using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(App.Graphics)))
			{
				ISprite spinner = GameApp.Rules.Menus.Spinner;
				Direction rot = (Direction)((float)GameApp.Rules.Menus.SpinnerSpeed * (float)App.Clock.Time);
				RotRect r = RotRect.CenteredOn((Vector2)App.Mouse.Location, spinner.Size * GuiRoot.GlobalUIScale, rot);
				App.Graphics.SetToMaterial(spinner);
				App.Graphics.Draw<Quad>(new Quad(r, spinner));
				return;
			}
		}
		Direction rot2 = GetShipRotation() ?? _rotation;
		ShipPrototype.BlueprintRenderer.DrawBlueprintsAt(_potentialShipLoc, rot2, BlueprintGraphicsMode.Full, IsShipLocValid(Sim, GetShipCircle(ShipPrototype, _potentialShipLoc)), drawSpecialBlueprints: true, drawAtCenter: true);
		if (ShipPrototype.BlueprintParts.Count > 0 && !Game.Gui.ShipGui.HasOpenToolbox)
		{
			Sim.Camera.ViewController.ZoomOutToFit((Vector2)ShipPrototype.BlueprintParts.BoundingRect.Value.Size * ShipPrototype.Scale * 1.5f);
		}
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		if (ShipPrototype == null)
		{
			return;
		}
		if (Inputs.Game.UseTool.WasPressed)
		{
			_pressedWhileValid = true;
		}
		if ((bool)Inputs.Game.UseTool && _pressedWhileValid)
		{
			if (Sim.WorldMouseLoc.DistanceSquaredTo(in _potentialShipLoc) > 1f)
			{
				_rotation = _potentialShipLoc.DirectionTo(Sim.WorldMouseLoc) - (float)ShipPrototype.FlightDirection;
			}
		}
		else if (Inputs.Game.UseTool.WasReleased && _pressedWhileValid)
		{
			if (IsShipLocValid(Sim, GetShipCircle(ShipPrototype, _potentialShipLoc)))
			{
				SpawnShip();
			}
		}
		else
		{
			_potentialShipLoc = Sim.WorldMouseLoc;
		}
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public override void OnDeselected()
	{
		_pressedWhileValid = false;
	}

	/// <summary>
	/// Spawns the ship into the game.
	/// </summary>
	private async void SpawnShip()
	{
		if (!ShipPrototype.AreBlueprintsValid)
		{
			bool flag = !Inputs.General.SuppressConfirmation;
			bool flag2 = flag;
			if (flag2)
			{
				flag2 = await TwoButtonDialog.Show(Strings.GetText("CreativeMode/IllegalShipWarning")) != TwoButtonDialog.DialogResponse.Option1;
			}
			if (flag2)
			{
				return;
			}
		}
		MPPlaceShipInput mpInput = new MPPlaceShipInput(ShipPrototype, _potentialShipLoc, GetShipRotation() ?? _rotation, GetShipPlayerIndex(), !Inputs.CreativeMode.SpawnNotReady, _shipName?.Text ?? ShipPrototype.Metadata.PlainShipName, Inputs.Game.AppendSelection);
		CreateSpecialComponents(mpInput.SpecialComponents);
		Game.NetManager.EnqueueInput(mpInput);
		App.Audio.Play(Game.Gui.Rules.GenericPutdownSound, AudioGroups.Interface);
		OnShipPlaced();
		Executed?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Returns the player index of the ship to be created.
	/// </summary>
	private int GetShipPlayerIndex()
	{
		if (Allegiance.HasValue)
		{
			return Allegiance.Value;
		}
		int localPlayerIndex = Game.LocalPlayerIndex;
		if (localPlayerIndex < 0)
		{
			return 0;
		}
		return localPlayerIndex;
	}

	/// <summary>
	/// Returns the rotation for the ship. If not null, this will override whatever the player is choosing.
	/// </summary>
	protected virtual Direction? GetShipRotation()
	{
		return null;
	}

	/// <summary>
	/// Creates any special components that should be added to the ship and adds them to the specified list.
	/// </summary>
	protected virtual void CreateSpecialComponents(List<SpecialShipComponent> specialComponents)
	{
	}

	/// <summary>
	/// Returns the full ship circle centered on the specified location.
	/// </summary>
	protected static Circle GetShipCircle(Ship shipPrototype, Vector2 loc)
	{
		return new Circle(in loc, shipPrototype.BlueprintParts.WorldBoundingRadius);
	}

	/// <summary>
	/// Returns whether the specified location is a valid place to create a ship.
	/// </summary>
	protected static bool IsShipLocValid(SimRoot sim, Circle c)
	{
		return !sim.Ships.DetHasIntersectingWith(c);
	}

	/// <summary>
	/// Called when the specified ship is placed.
	/// </summary>
	protected virtual void OnShipPlaced()
	{
		if (!Inputs.Game.AppendSelection)
		{
			Game.Gui.StateSelectionManager.ClearSelected();
		}
	}
}
