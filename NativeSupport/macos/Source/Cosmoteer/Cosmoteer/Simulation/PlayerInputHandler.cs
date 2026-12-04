using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Formations;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Weapons;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Simulation.Cameras;
using Halfling;
using Halfling.Collections;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Simulation;

/// <summary>
/// Handles all player interaction with objects in game space.
/// </summary>
internal class PlayerInputHandler : SimComponent
{
	private readonly Dictionary<Ship, Time> _selectedShips = new Dictionary<Ship, Time>();

	private readonly Dictionary<Part, Time> _selectedParts = new Dictionary<Part, Time>();

	private bool _pressedToSelect;

	private Vector2? _camRelSelectionStart;

	private Vector2 _camRelSelectionEnd;

	private Vector2 _prevFRViewLoc;

	private bool _commandWidgetsReacted;

	/// <summary>
	/// Gets the set of currently-selected ships.
	/// </summary>
	public Dictionary<Ship, Time>.KeyCollection SelectedShips => _selectedShips.Keys;

	/// <summary>
	/// Gets the set of currently-selected parts on the currently-selected ship.
	/// </summary>
	public Dictionary<Part, Time>.KeyCollection SelectedParts => _selectedParts.Keys;

	/// <summary>
	/// Gets the currently-selected ships that are currently viewable by the local player.
	/// </summary>
	public IEnumerable<Ship> SelectedViewableShips => SelectedShips.Where((Ship s) => s.IsViewableByLocalPlayer);

	/// <summary>
	/// Gets the currently-selected ships whose allegiance allows them to be commanded by the local player, even if their control isn't currently operational.
	/// </summary>
	public IEnumerable<Ship> SelectedCommandableShips => SelectedShips.Where((Ship s) => s.Commands.IsCommandableByLocalPlayer);

	/// <summary>
	/// Gets the currently-selected ships that can currently execute commands from the local player.
	/// </summary>
	public IEnumerable<Ship> SelectedCommandExecutableShips => SelectedShips.Where((Ship s) => s.Commands.CanExecuteCommandsFromLocalPlayer);

	/// <summary>
	/// Gets the currently-selected ships that can currently execute crew commands from the local player.
	/// </summary>
	public IEnumerable<Ship> SelectedCrewCommandableShips => SelectedShips.Where((Ship s) => s.Commands.CanExecuteCrewCommandsFromLocalPlayer);

	/// <summary>
	/// Gets the world-relative rectangle indicating the current selection rectangle, or null if there is no valid selection rectangle.
	/// This will have a value even if the player isn't dragging a rectangle.
	/// </summary>
	public RotRect? WorldSelectionRect
	{
		get
		{
			if (!_camRelSelectionStart.HasValue)
			{
				return null;
			}
			Rect screenRect = Rect.BoundPoints(Sim.Viewport.TransformScreenPointFromWorld(TransformWorldPointFromCamRel(_camRelSelectionStart.Value)), Sim.Viewport.TransformScreenPointFromWorld(TransformWorldPointFromCamRel(_camRelSelectionEnd)));
			if (screenRect.Width < 5f && screenRect.Height < 5f)
			{
				screenRect = new Rect((Vector2)App.Mouse.Location, in Vector2.Zero);
			}
			return Sim.Viewport.TransformScreenShapeToWorld((RotRect)screenRect);
		}
	}

	/// <summary>
	/// Gets the commands that the player is about to give.
	/// </summary>
	public Dictionary<Ship, Command> PendingCommands { get; } = new Dictionary<Ship, Command>();

	/// <summary>
	/// Gets whether the current selection state and toolbox permit normal player control.
	/// </summary>
	public bool IsPlayerControlEnabled
	{
		get
		{
			ISelectionState? selectionState = Game.Gui.GetSelectionState();
			if (selectionState == null || selectionState.AllowPlayerControl)
			{
				return !Game.Gui.ShipGui.HasOpenToolbox;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the screen-relative location of the mouse when the command button was last pressed.
	/// </summary>
	public IntVector2? ScreenMouseLocOnCommandPressed { get; private set; }

	/// <summary>
	/// Creates the PlayerInputHandler.
	/// </summary>
	public PlayerInputHandler(SimRoot sim)
		: base(sim)
	{
		UpdateBucket = 19;
		sim.BeforeDraw += CullBeforeDraw;
		sim.Ships.Added += OnShipAdded;
		Sim.Ships.Removing += OnShipRemoving;
		sim.Camera.ViewController.FrameOfReferenceChanged += OnFrameOfReferenceChanged;
		sim.Components.Add(this);
	}

	/// <summary>
	/// Writes the state of the player's ship and part selections to the specified writer.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		CullSelectedShipsAndParts();
		writer.WriteToPath("SelectedShips", new HashSet<Ship>(_selectedShips.Keys));
		writer.WriteToPath("SelectedParts", new HashSet<Part>(_selectedParts.Keys));
	}

	/// <summary>
	/// Reads the state of the player's ship and part selections from the specified reader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		if (reader.TryReadFromPath<HashSet<Ship>>("SelectedShips", out var selectedShips))
		{
			SelectShips(selectedShips);
		}
		if (reader.TryReadFromPath<HashSet<Part>>("SelectedParts", out var selectedParts))
		{
			SelectParts(selectedParts);
		}
	}

	/// <summary>
	/// Handles player input of game objects.
	/// </summary>
	public void HandleInput()
	{
		if (Inputs.Game.Command.WasPressed)
		{
			ScreenMouseLocOnCommandPressed = App.Mouse.Location;
		}
		else if (!Inputs.Game.Command)
		{
			ScreenMouseLocOnCommandPressed = null;
		}
		CullPendingCommands();
		_commandWidgetsReacted = false;
		GetPlayerInputState(out var _, out var appendMode, out var widgetMode, out var focusMode, out var partsMode);
		if (Game.Gui.GetSelectionState() is AdjustWeaponCoverageState { IsDragging: not false })
		{
			_pressedToSelect = false;
			_camRelSelectionStart = null;
			return;
		}
		bool didInputSelectShips = false;
		if (IsPlayerControlEnabled)
		{
			if (focusMode)
			{
				Game.Cursor = Sim.Rules.SimGui.FocusModeCursor;
			}
			else if (partsMode == PartInputMode.On)
			{
				Game.Cursor = Sim.Rules.SimGui.PartModeCursor;
			}
			_commandWidgetsReacted = InputCommandWidgets(widgetMode, appendMode);
			if (!_commandWidgetsReacted)
			{
				InputSelectShipsAndParts(appendMode, focusMode, partsMode);
				didInputSelectShips = true;
				if (!focusMode)
				{
					InputCommands(appendMode, partsMode);
				}
			}
			for (int i = 0; i < Inputs.Formations.MakeFormation.Length; i++)
			{
				if (!Inputs.Formations.MakeFormation[i].WasPressed)
				{
					continue;
				}
				CollisionAvoidanceFlags collisionAvoidance = Command.GetDesiredCollisionAvoidanceFlags();
				if (i < GameApp.Rules.Formations.Length)
				{
					MPInput mpInput = GameApp.Rules.Formations[i].MakeFormationInput(SelectedCommandExecutableShips, collisionAvoidance, playSound: true);
					Game.NetManager.EnqueueInput(mpInput);
				}
				else if (i < GameApp.Rules.CustomFormations.Length + GameApp.Rules.Formations.Length)
				{
					int index = i - GameApp.Rules.Formations.Length;
					if (Game.LocalPlayerMemory.CustomFormations.TryGetValue(index, out CustomFormation cf))
					{
						MPInput mpInput2 = cf.MakeFormationInput(SelectedCommandExecutableShips, collisionAvoidance, playSound: true);
						Game.NetManager.EnqueueInput(mpInput2);
					}
				}
			}
		}
		else
		{
			_pressedToSelect = false;
		}
		if (!IsPlayerControlEnabled)
		{
			ISelectionState? selectionState = Game.Gui.GetSelectionState();
			if (selectionState == null || !selectionState.AllowShipSelectionHotkeys)
			{
				goto IL_0527;
			}
		}
		for (int j = 0; j < Inputs.ControlGroups.SelectShipGroup.Length; j++)
		{
			if (!Inputs.ControlGroups.SelectShipGroup[j].WasPressed)
			{
				continue;
			}
			using TempList<Ship> ships = TempList<Ship>.Alloc();
			MetadataPlayerKey playerKey = Game.Mode.LocalMetadataPlayerKey;
			Sim.Ships.GetInControlGroup(playerKey, j, ships);
			if (ships.Count <= 0)
			{
				continue;
			}
			if (SelectedParts.Count == 0 && SelectedShips.UnorderedEqual(ships))
			{
				Sim.Camera.ViewController.FocusOn(ships, append: false, playSound: true, clearFrameOfReference: true, clearFrameOfRotation: true);
				continue;
			}
			if (!Inputs.Game.AppendSelection)
			{
				ClearSelectedShips();
			}
			ClearSelectedParts();
			SelectShips(ships);
			App.Audio.Play(Sim.Rules.SimGui.ShipSelectSound, AudioGroups.Interface);
		}
		for (int k = 0; k < Inputs.ControlGroups.CreateShipGroup.Length; k++)
		{
			if (!Inputs.ControlGroups.CreateShipGroup[k].WasPressed || SelectedShips.Count <= 0 || SelectedParts.Count != 0)
			{
				continue;
			}
			if (!Inputs.Game.AppendSelection)
			{
				MetadataPlayerKey playerKey2 = Game.Mode.LocalMetadataPlayerKey;
				foreach (Ship ship in Sim.Ships)
				{
					if (ship.Metadata.ControlGroupsByPlayer.TryGetValue(playerKey2, out HashSet<int> controlGroups) && controlGroups.Contains(k))
					{
						Game.NetManager.EnqueueInput(new MPRemoveShipGroupInput(ship, k));
					}
				}
			}
			foreach (Ship ship2 in SelectedShips)
			{
				Game.NetManager.EnqueueInput(new MPAddShipGroupInput(ship2, k));
			}
		}
		for (int l = 0; l < Inputs.ControlGroups.RemoveFromShipGroup.Length; l++)
		{
			if (!Inputs.ControlGroups.RemoveFromShipGroup[l].WasPressed || SelectedShips.Count <= 0 || SelectedParts.Count != 0)
			{
				continue;
			}
			foreach (Ship ship3 in SelectedShips)
			{
				Game.NetManager.EnqueueInput(new MPRemoveShipGroupInput(ship3, l));
			}
		}
		if (Inputs.Game.SelectAllShips.WasPressed)
		{
			SelectShips(Sim.Ships.Where((Ship ship12) => ship12.IsLocalPlayerShip), playSound: true);
		}
		goto IL_0527;
		IL_097d:
		if (!didInputSelectShips)
		{
			_camRelSelectionStart = null;
		}
		if (SelectedParts.Count > 0)
		{
			if (Inputs.View.RotationFocusSelected.WasPressed)
			{
				Sim.Camera.ViewController.FocusOn(SelectedParts, Inputs.Game.AppendSelection, playSound: true);
				Part anyPart = SelectedParts.GetAnyItem();
				bool sameShip = SelectedParts.All((Part p) => p.Ship == anyPart.Ship);
				Sim.Camera.ViewController.SetFrameOfReference(sameShip ? anyPart.Ship : null);
				Sim.Camera.ViewController.SetFrameOfRotation(sameShip ? anyPart.Ship : null);
				Sim.Camera.ViewController.FRTargetRotation = anyPart.Ship.FlightDirection + Angle.Ninety;
			}
			else if (Inputs.View.FocusSelected.WasPressed)
			{
				Sim.Camera.ViewController.FocusOn(SelectedParts, Inputs.Game.AppendSelection, playSound: true);
				Part anyPart2 = SelectedParts.GetAnyItem();
				bool sameShip2 = SelectedParts.All((Part p) => p.Ship == anyPart2.Ship);
				Sim.Camera.ViewController.SetFrameOfReference(sameShip2 ? anyPart2.Ship : null);
				if (!sameShip2 || Sim.Camera.ViewController.FrameOfRotation != anyPart2.Ship)
				{
					Sim.Camera.ViewController.SetFrameOfRotation(null);
				}
			}
		}
		else
		{
			if (SelectedShips.Count <= 0)
			{
				return;
			}
			bool panelOpen = Sim.Camera.ViewController.FrameOfReference is UnbreakableFrameOfReference;
			if (Inputs.View.FocusMidpoint.WasPressed && !panelOpen)
			{
				HashSet<Ship> targets = new HashSet<Ship>();
				foreach (Ship s in SelectedShips)
				{
					if (s.Commands.CurDisplayedCommand is AttackCommand atkCmd)
					{
						targets.Add(s);
						targets.Add(atkCmd.Target);
					}
				}
				if (targets.Count > 1)
				{
					Sim.Camera.ViewController.FocusOn(targets, Inputs.Game.AppendSelection, playSound: true, clearFrameOfReference: true, clearFrameOfRotation: true);
				}
			}
			else if (Inputs.View.RotationFocusTargets.WasPressed && !panelOpen)
			{
				HashSet<Ship> targets2 = new HashSet<Ship>();
				foreach (Ship s2 in SelectedShips)
				{
					if (s2.Commands.CurDisplayedCommand is AttackCommand atkCmd2)
					{
						targets2.Add(atkCmd2.Target);
					}
				}
				if (targets2.Count == 1)
				{
					Ship ship4 = targets2.GetAnyItem();
					Sim.Camera.ViewController.FocusOn(ship4, Inputs.Game.AppendSelection, playSound: true, cancelOnArrival: false, setFrameOfReference: true, setFrameOfRotation: true, zeroFRRotation: true);
				}
				else if (targets2.Count > 1)
				{
					Sim.Camera.ViewController.FocusOn(targets2, Inputs.Game.AppendSelection, playSound: true, clearFrameOfReference: true, clearFrameOfRotation: true);
				}
			}
			else if (Inputs.View.FocusTargets.WasPressed && !panelOpen)
			{
				HashSet<Ship> targets3 = new HashSet<Ship>();
				foreach (Ship s3 in SelectedShips)
				{
					if (s3.Commands.CurDisplayedCommand is AttackCommand atkCmd3)
					{
						targets3.Add(atkCmd3.Target);
					}
				}
				if (targets3.Count == 1)
				{
					Ship ship5 = targets3.GetAnyItem();
					Sim.Camera.ViewController.FocusOn(ship5, Inputs.Game.AppendSelection, playSound: true, cancelOnArrival: false, setFrameOfReference: true, setFrameOfRotation: false, zeroFRRotation: false, clearFrameOfReference: false, Sim.Camera.ViewController.FrameOfRotation != ship5);
				}
				else if (targets3.Count > 1)
				{
					Sim.Camera.ViewController.FocusOn(targets3, Inputs.Game.AppendSelection, playSound: true, clearFrameOfReference: true, clearFrameOfRotation: true);
				}
			}
			else if (Inputs.View.RotationFocusSelected.WasPressed)
			{
				if (SelectedShips.Count == 1)
				{
					Ship ship6 = SelectedShips.GetAnyItem();
					Sim.Camera.ViewController.FocusOn(ship6, Inputs.Game.AppendSelection, playSound: true, panelOpen, !panelOpen, !panelOpen);
					if (panelOpen)
					{
						Sim.Camera.ViewController.SetFrameOfRotation(ship6);
					}
					Sim.Camera.ViewController.FRTargetRotation = ship6.FlightDirection + Angle.Ninety;
				}
				else
				{
					Sim.Camera.ViewController.FocusOn(SelectedShips, Inputs.Game.AppendSelection, playSound: true, clearFrameOfReference: true, clearFrameOfRotation: true);
				}
			}
			else
			{
				if (!Inputs.View.FocusSelected.WasPressed)
				{
					return;
				}
				bool doublePressed = Inputs.View.FocusSelectedDoublePress.WasPressed;
				if (SelectedShips.Count == 1)
				{
					Ship ship7 = SelectedShips.GetAnyItem();
					if (doublePressed && Sim.Camera.ViewController.IsFocusedOn(ship7, only: true))
					{
						float size = ship7.Parts.GetWorldBoundingRadius(1f) * 2f;
						Sim.Camera.ViewController.ZoomInToFit(new Vector2(size, size));
					}
					else
					{
						Sim.Camera.ViewController.FocusOn(ship7, Inputs.Game.AppendSelection, playSound: true, panelOpen, !panelOpen, setFrameOfRotation: false, zeroFRRotation: false, clearFrameOfReference: false, !panelOpen && Sim.Camera.ViewController.FrameOfRotation != ship7);
					}
					return;
				}
				if (doublePressed && Sim.Camera.ViewController.IsFocusedOn(SelectedShips, only: true))
				{
					using TempList<Circle> shipCircles = TempList<Circle>.Alloc();
					foreach (Ship ship8 in SelectedShips)
					{
						shipCircles.Add(ship8.WorldBoundingCircle);
					}
					RotRect totalBounds = RotRect.BoundCircles(Sim.Camera.WorldRotation, shipCircles);
					Sim.Camera.ViewController.ZoomToFit(totalBounds.Size);
				}
				Sim.Camera.ViewController.FocusOn(SelectedShips, Inputs.Game.AppendSelection, playSound: true, clearFrameOfReference: true, clearFrameOfRotation: true);
			}
		}
		return;
		IL_0527:
		if (!IsPlayerControlEnabled)
		{
			ISelectionState? selectionState2 = Game.Gui.GetSelectionState();
			if (selectionState2 == null || !selectionState2.AllowPartSelectionHotkeys)
			{
				goto IL_097d;
			}
		}
		for (int i2 = 0; i2 < Inputs.ControlGroups.SelectPartGroup.Length; i2++)
		{
			if (!Inputs.ControlGroups.SelectPartGroup[i2].WasPressed)
			{
				continue;
			}
			using TempList<Part> parts = TempList<Part>.Alloc();
			if (SelectedCommandableShips.Count() > 0)
			{
				foreach (Ship ship9 in SelectedCommandableShips)
				{
					ship9.Metadata.GetPartsInControlGroup(i2, parts);
				}
			}
			else
			{
				foreach (Ship ship10 in Sim.Ships.LocalPlayerShips)
				{
					ship10.Metadata.GetPartsInControlGroup(i2, parts);
				}
			}
			if (parts.Count > 0)
			{
				if (!Inputs.Game.AppendSelection)
				{
					ClearSelectedParts();
				}
				SelectParts(parts, playSound: true);
			}
		}
		for (int i3 = 0; i3 < Inputs.ControlGroups.CreatePartGroup.Length; i3++)
		{
			if (!Inputs.ControlGroups.CreatePartGroup[i3].WasPressed || SelectedParts.Count <= 0)
			{
				continue;
			}
			using TempDictionary<Ship, MPSetPartGroupInput> mpInputs = TempDictionary<Ship, MPSetPartGroupInput>.Alloc();
			foreach (Part part in SelectedParts)
			{
				if (!mpInputs.TryGetValue(part.Ship, out var mpInput3))
				{
					mpInput3 = new MPSetPartGroupInput(part.Ship, i3);
					if ((bool)Inputs.Game.AppendSelection && part.Ship.Metadata.PartControlGroups.TryGetValue(i3, out HashSet<PartSaveData> existing))
					{
						mpInput3.Parts.AddRange(existing);
					}
					mpInputs.Add(part.Ship, mpInput3);
				}
				mpInput3.Parts.Add(new PartSaveData(part));
			}
			foreach (MPSetPartGroupInput mpInput4 in mpInputs.Values)
			{
				Game.NetManager.EnqueueInput(mpInput4);
			}
		}
		for (int i4 = 0; i4 < Inputs.ControlGroups.RemoveFromPartGroup.Length; i4++)
		{
			if (!Inputs.ControlGroups.RemoveFromPartGroup[i4].WasPressed || SelectedParts.Count <= 0)
			{
				continue;
			}
			using TempDictionary<Ship, MPSetPartGroupInput> mpInputs2 = TempDictionary<Ship, MPSetPartGroupInput>.Alloc();
			foreach (Part part2 in SelectedParts)
			{
				if (!mpInputs2.TryGetValue(part2.Ship, out var mpInput5))
				{
					mpInput5 = new MPSetPartGroupInput(part2.Ship, i4);
					if (part2.Ship.Metadata.PartControlGroups.TryGetValue(i4, out HashSet<PartSaveData> existing2))
					{
						mpInput5.Parts.AddRange(existing2);
					}
					mpInputs2.Add(part2.Ship, mpInput5);
				}
				mpInput5.Parts.Remove(new PartSaveData(part2));
			}
			foreach (MPSetPartGroupInput mpInput6 in mpInputs2.Values)
			{
				Game.NetManager.EnqueueInput(mpInput6);
			}
		}
		if (Inputs.Game.SelectAllParts.WasPressed)
		{
			bool added = false;
			foreach (Ship ship11 in SelectedShips)
			{
				foreach (Part part3 in ship11.Parts)
				{
					SelectPart(part3);
					added = true;
				}
			}
			if (added)
			{
				App.Audio.Play(Sim.Rules.SimGui.PartSelectSound);
			}
		}
		goto IL_097d;
	}

	/// <summary>
	/// Adds the specified ship to the collection of currently-selected ships.
	/// </summary>
	public bool SelectShip(Ship ship, bool playSound = false)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		bool ret = !_selectedShips.ContainsKey(ship);
		_selectedShips[ship] = App.Clock.Time;
		if (playSound)
		{
			App.Audio.Play(Sim.Rules.SimGui.ShipSelectSound, AudioGroups.Interface);
		}
		return ret;
	}

	/// <summary>
	/// Adds the specified ships to the collection of currently-selected ships.
	/// </summary>
	public void SelectShips(IEnumerable<Ship> ships, bool playSound = false)
	{
		if (ships == null)
		{
			throw new ArgumentNullException("ships");
		}
		foreach (Ship ship in ships)
		{
			_selectedShips[ship] = App.Clock.Time;
		}
		if (playSound)
		{
			App.Audio.Play(Sim.Rules.SimGui.ShipSelectSound, AudioGroups.Interface);
		}
	}

	/// <summary>
	/// Removes the specified ship from the collection of currently-selected ships.
	/// </summary>
	public bool DeselectShip(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		return _selectedShips.Remove(ship);
	}

	/// <summary>
	/// Removes the specified ships from the collection of currently-selected ships.
	/// </summary>
	public void DeselectShips(IEnumerable<Ship> ships)
	{
		if (ships == null)
		{
			throw new ArgumentNullException("ships");
		}
		foreach (Ship ship in ships)
		{
			_selectedShips.Remove(ship);
		}
	}

	/// <summary>
	/// Deselects all ships that match the specified predicate.
	/// </summary>
	public void DeselectShips(Predicate<Ship> predicate)
	{
		if (predicate == null)
		{
			throw new ArgumentNullException("predicate");
		}
		using TempList<Ship> toRemove = TempList<Ship>.Alloc();
		foreach (Ship ship in SelectedShips)
		{
			if (predicate(ship))
			{
				toRemove.Add(ship);
			}
		}
		foreach (Ship ship2 in toRemove)
		{
			_selectedShips.Remove(ship2);
		}
	}

	/// <summary>
	/// Deselects all currently-selected ships.
	/// </summary>
	public void ClearSelectedShips()
	{
		_selectedShips.Clear();
	}

	/// <summary>
	/// Sets the currently-selected ships to the specified ship, or clears all selected ships if null is specified.
	/// </summary>
	public void SelectSingleShip(Ship? ship, bool playSound = false)
	{
		_selectedShips.Clear();
		_selectedShips.Clear();
		if (ship != null)
		{
			_selectedShips[ship] = App.Clock.Time;
			if (playSound)
			{
				App.Audio.Play(Sim.Rules.SimGui.ShipSelectSound, AudioGroups.Interface);
			}
		}
	}

	/// <summary>
	/// Returns whether the specified ship is currently selected.
	/// </summary>
	public bool IsShipSelected(Ship ship)
	{
		return _selectedShips.ContainsKey(ship);
	}

	/// <summary>
	/// Returns the time at which the specified ship was selected (or reselected), or null if it is not selected.
	/// </summary>
	public Time? GetShipSelectedTime(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (_selectedShips.TryGetValue(ship, out var time))
		{
			return time;
		}
		return null;
	}

	/// <summary>
	/// Adds the specified part to the collection of currently-selected parts.
	/// </summary>
	public bool SelectPart(Part part, bool playSound = false)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		bool ret = !_selectedParts.ContainsKey(part);
		_selectedParts[part] = App.Clock.Time;
		if (playSound)
		{
			App.Audio.Play(Sim.Rules.SimGui.PartSelectSound, AudioGroups.Interface);
		}
		return ret;
	}

	/// <summary>
	/// Adds the specified parts to the collection of currently-selected parts.
	/// </summary>
	public void SelectParts(IEnumerable<Part> parts, bool playSound = false)
	{
		if (parts == null)
		{
			throw new ArgumentNullException("parts");
		}
		foreach (Part part in parts)
		{
			_selectedParts[part] = App.Clock.Time;
		}
		if (playSound)
		{
			App.Audio.Play(Sim.Rules.SimGui.PartSelectSound, AudioGroups.Interface);
		}
	}

	/// <summary>
	/// Removes the specified part from the collection of currently-selected parts.
	/// </summary>
	public bool DeselectPart(Part part, bool playSound = false)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (playSound)
		{
			App.Audio.Play(Sim.Rules.SimGui.PartDeselectSound, AudioGroups.Interface);
		}
		return _selectedParts.Remove(part);
	}

	/// <summary>
	/// Removes the specified parts from the collection of currently-selected parts.
	/// </summary>
	public void DeselectParts(IEnumerable<Part> parts, bool playSound = false)
	{
		if (parts == null)
		{
			throw new ArgumentNullException("parts");
		}
		foreach (Part part in parts)
		{
			_selectedParts.Remove(part);
		}
		if (playSound)
		{
			App.Audio.Play(Sim.Rules.SimGui.PartDeselectSound, AudioGroups.Interface);
		}
	}

	/// <summary>
	/// Deselects all parts that match the specified predicate.
	/// </summary>
	public void DeselectParts(Predicate<Part> predicate, bool playSound = false)
	{
		if (predicate == null)
		{
			throw new ArgumentNullException("predicate");
		}
		using TempList<Part> toRemove = TempList<Part>.Alloc();
		foreach (Part part in SelectedParts)
		{
			if (predicate(part))
			{
				toRemove.Add(part);
			}
		}
		foreach (Part part2 in toRemove)
		{
			_selectedParts.Remove(part2);
		}
		if (playSound)
		{
			App.Audio.Play(Sim.Rules.SimGui.PartDeselectSound, AudioGroups.Interface);
		}
	}

	/// <summary>
	/// Deselects all currently-selected parts.
	/// </summary>
	public void ClearSelectedParts(bool playSound = false)
	{
		_selectedParts.Clear();
		if (playSound)
		{
			App.Audio.Play(Sim.Rules.SimGui.PartDeselectSound, AudioGroups.Interface);
		}
	}

	/// <summary>
	/// Sets the currently-selected parts to the specified part, or clears all selected ships if null is specified.
	/// </summary>
	public void SelectSinglePart(Part? part, bool playSound = false)
	{
		_selectedParts.Clear();
		if (part != null)
		{
			_selectedParts[part] = App.Clock.Time;
			if (playSound)
			{
				App.Audio.Play(Sim.Rules.SimGui.PartSelectSound, AudioGroups.Interface);
			}
		}
	}

	/// <summary>
	/// Returns whether the specified part is currently selected.
	/// </summary>
	public bool IsPartSelected(Part part)
	{
		return _selectedParts.ContainsKey(part);
	}

	/// <summary>
	/// Returns the time at which the specified part was selected (or reselected), or null if it is not selected.
	/// </summary>
	public Time? GetPartSelectedTime(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (_selectedParts.TryGetValue(part, out var time))
		{
			return time;
		}
		return null;
	}

	/// <summary>
	/// Returns the single ship under the mouse cursor, or null if there are no ships under the mouse cursor.
	/// </summary>
	public Ship? GetShipUnderCursor(Predicate<Ship>? condition = null)
	{
		if (WorldSelectionRect.HasValue && WorldSelectionRect.Value.Size != Vector2.Zero)
		{
			return null;
		}
		using TempList<Ship> ships = TempList<Ship>.Alloc();
		RotRect rr = new RotRect(Sim.WorldMouseLoc, in Vector2.Zero, Direction.Zero);
		GetShipsInRect(rr, ships, inSightOnly: true, (Ship s) => s.ExistsInSim(Sim) && (condition == null || condition(s)));
		return (ships.Count > 0) ? ships[0] : null;
	}

	/// <summary>
	/// Outputs the ships inside the current selection rect.
	/// </summary>
	public void GetShipsInSelectionRect(ICollection<Ship> found, bool onlySelectable = false, bool preferLocalPlayerShips = false, bool preferSignificantShips = false)
	{
		RotRect? wsr = WorldSelectionRect;
		if (!wsr.HasValue)
		{
			return;
		}
		if (onlySelectable | preferLocalPlayerShips | preferSignificantShips)
		{
			using (TempList<Ship> ships = TempList<Ship>.Alloc())
			{
				GetShipsInRect(wsr.Value, ships, inSightOnly: true);
				if (onlySelectable)
				{
					ships.RemoveAll((Ship s) => !s.IsSelectable);
				}
				if (preferLocalPlayerShips && ships.Any((Ship s) => s.IsLocalPlayerShip))
				{
					ships.RemoveAll((Ship s) => !s.IsLocalPlayerShip);
				}
				if (preferSignificantShips && ships.Any((Ship s) => s.IsSignificant))
				{
					ships.RemoveAll((Ship s) => !s.IsSignificant);
				}
				found.AddRange(ships);
				return;
			}
		}
		GetShipsInRect(wsr.Value, found, inSightOnly: true);
	}

	/// <summary>
	/// Returns whether there are currently any ships in the selection rect.
	/// </summary>
	public bool HasShipsInSelectionRect(bool onlySelectable = false)
	{
		using TempList<Ship> ships = TempList<Ship>.Alloc();
		GetShipsInSelectionRect(ships, onlySelectable);
		return ships.Count > 0;
	}

	/// <summary>
	/// Outputs the parts of the specified ship that are inside the current selection rect.
	/// </summary>
	public void GetPartsInSelectionRect(Ship? ship, ICollection<Part> found)
	{
		if (ship == null)
		{
			return;
		}
		RotRect? wsr = WorldSelectionRect;
		if (!wsr.HasValue || (wsr.Value.Size.Length < 0.01f && GetNuggetUnderCursor() != null))
		{
			return;
		}
		using TempList<Part> parts = TempList<Part>.Alloc();
		ship.Parts.FindIntersectsWithWorldShape(wsr.Value, parts);
		parts.RemoveAll((Part p) => !p.IsWithinSightOfLocalPlayer);
		if (parts.Count > 0)
		{
			int highestPriority = parts.Max((Part p) => p.Rules.SelectionPriority);
			found.AddRange(parts.Where((Part p) => p.Rules.SelectionPriority == highestPriority));
		}
	}

	/// <summary>
	/// Gets the part of the specified ship that is currently under the mouse cursor, or null if there is no such part.
	/// </summary>
	public Part? GetPartUnderCursor(Ship? ship)
	{
		if (GetNuggetUnderCursor() != null && _NuggetIsBlocking())
		{
			return null;
		}
		Part part = ship?.Parts.GetPartUnderWorldPoint(Sim.WorldMouseLoc);
		if (part == null || !part.IsWithinSightOfLocalPlayer)
		{
			return null;
		}
		return part;
		bool _NuggetIsBlocking()
		{
			if (Game?.Gui.GetSelectionState() == null)
			{
				return !SelectedShips.All((Ship s) => s.Commands.CurDisplayedCommand is BaseFollowCommand baseFollowCommand && baseFollowCommand.Target == ship && baseFollowCommand.AllowCommandContextClickThrough);
			}
			return true;
		}
	}

	/// <summary>
	/// Gets the part of any ship that is currently under the mouse cursor, or null if there is no such part.
	/// </summary>
	public Part? GetPartUnderCursor()
	{
		return GetPartUnderCursor(GetShipUnderCursor());
	}

	/// <summary>
	/// Returns whether there are currently any parts of the specified ship inside the selection rect.
	/// </summary>
	public bool HasPartsInSelectionRect(Ship ship)
	{
		using TempList<Part> parts = TempList<Part>.Alloc();
		GetPartsInSelectionRect(ship, parts);
		return parts.Count > 0;
	}

	/// <summary>
	/// Returns the resource nugget that is currently under the mouse cursor, or null if there are no nuggets under the cursor.
	/// </summary>
	public Nugget? GetNuggetUnderCursor()
	{
		using TempList<Nugget> nuggets = TempList<Nugget>.Alloc();
		Vector2 worldMouseLoc = Sim.WorldMouseLoc;
		Sim.Nuggets.FindUnderPoint(worldMouseLoc, nuggets, (Nugget nugget) => nugget.IsWithinSightOfLocalPlayer);
		float closestSqrDist = float.PositiveInfinity;
		Nugget closestNugget = null;
		for (int i = 0; i < nuggets.Count; i++)
		{
			Nugget n = nuggets[i];
			float sqrDist = n.WorldLocation.DistanceSquaredTo(in worldMouseLoc);
			if (sqrDist < closestSqrDist)
			{
				closestSqrDist = sqrDist;
				closestNugget = n;
			}
		}
		return closestNugget;
	}

	/// <summary>
	/// Fills the specified list with any additional nuggets to collect when collecting the specified context nugget.
	/// The context nugget will *not* be added to the list. This assumes that a displayed resource transfer has already been added for the context nugget.
	/// </summary>
	public void GetAdditionalNuggetsToCollect(Nugget contextNugget, List<Nugget> nuggets)
	{
		if (contextNugget == null)
		{
			throw new ArgumentNullException("contextNugget");
		}
		if (nuggets == null)
		{
			throw new ArgumentNullException("nuggets");
		}
		int capacity = _GetCapacity();
		if (capacity <= 0)
		{
			return;
		}
		using (TempList<Nugget> onScreen = TempList<Nugget>.Alloc())
		{
			Sim.Nuggets.FindIntersectingWith(Sim.WorldViewRect, onScreen);
			onScreen.Sort((Nugget nugget, Nugget nugget2) =>
			{
				float num = nugget.WorldLocation.DistanceSquaredTo(contextNugget.WorldLocation);
				float value = nugget2.WorldLocation.DistanceSquaredTo(contextNugget.WorldLocation);
				return num.CompareTo(value);
			});
			for (int i = 0; i < onScreen.Count; i++)
			{
				if (capacity <= 0)
				{
					break;
				}
				Nugget n = onScreen[i];
				if (_CheckNugget(n))
				{
					nuggets.Add(n);
					capacity -= n.Quantity;
				}
			}
		}
		bool _CheckNugget(Nugget nugget)
		{
			if (nugget != contextNugget && nugget.ResourceType == contextNugget.ResourceType && nugget.Quantity <= capacity && nugget.IsWithinSightOfLocalPlayer)
			{
				return SelectedCrewCommandableShips.All((Ship s) => s.Resources.GetAnticipatedPickUp(nugget, MPValueType.Displayed) == 0);
			}
			return false;
		}
		int _GetCapacity()
		{
			int totalTyped = 0;
			int totalUntyped = 0;
			foreach (Ship ship in SelectedCrewCommandableShips)
			{
				int typedCount = ship.Resources.GetResourceTotal(contextNugget.ResourceType, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: true, includeAnticipatedPickups: false, MPValueType.Displayed);
				int typedCapacity = ship.Resources.GetCapacityTotal(contextNugget.ResourceType, includeImplicit: true, includeUntyped: false);
				int untypedCapacity = ship.Resources.GetCapacityTotal(contextNugget.ResourceType);
				totalTyped += Mathx.Max(typedCapacity - typedCount, 0);
				totalUntyped += Mathx.Max(untypedCapacity - typedCount, 0);
			}
			if (totalTyped >= contextNugget.Quantity)
			{
				return totalTyped;
			}
			if (totalUntyped > totalTyped)
			{
				if (contextNugget.ResourceTypeRules.MaxStackSize <= 1)
				{
					return totalUntyped;
				}
				return contextNugget.ResourceTypeRules.MaxStackSize;
			}
			return 0;
		}
	}

	/// <summary>
	/// Outputs the ships inside the current selection rect that can be commanded by the local player.
	/// </summary>
	public void GetCommandableShipsInSelectionRect(ICollection<Ship> found)
	{
		RotRect? wsr = WorldSelectionRect;
		if (wsr.HasValue)
		{
			GetShipsInRect(wsr.Value, found, inSightOnly: true, (Ship ship) => ship.Commands.CanExecuteCommandsFromLocalPlayer);
		}
	}

	/// <summary>
	/// Returns the currently-selected ship if one and only one ship is selected, or null if there are zero or more than one ships selected.
	/// </summary>
	/// <param name="allowSelectedParts">If false, any selected parts will cause this to return false.</param>
	public Ship? GetSingleSelectedShip(bool allowSelectedParts = true)
	{
		if (SelectedShips.Count != 1 || (!allowSelectedParts && SelectedParts.Count != 0))
		{
			return null;
		}
		return SelectedShips.GetAnyItem();
	}

	/// <summary>
	/// Returns the currently-selected part if one and only one part is selected, or null if there are zero or more than one parts selected.
	/// </summary>
	public Part? GetSingleSelectedPart()
	{
		if (SelectedParts.Count != 1)
		{
			return null;
		}
		return SelectedParts.GetAnyItem();
	}

	/// <summary>
	/// Gets the current command context depending on the mouse location.
	/// </summary>
	public CommandContext GetCommandContext(bool allowShip = true, bool allowPart = true, bool allowNugget = true, bool allowSelf = false)
	{
		if (allowShip)
		{
			Ship ship = GetShipUnderCursor();
			if (ship != null && (allowSelf || !IsShipSelected(ship)) && !SelectedShips.All((Ship s) => (_GetDisplayedCommand(s) is BaseFollowCommand baseFollowCommand && baseFollowCommand.Target == ship && baseFollowCommand.AllowCommandContextClickThrough) & allowPart))
			{
				return new CommandContext.ShipContext(ship);
			}
		}
		if (allowPart)
		{
			Part part = GetPartUnderCursor();
			if (part != null)
			{
				bool hasCommandablePartFromDifferentShip = SelectedParts.Any((Part p) => p.Ship.Commands.CanExecuteCommandsFromLocalPlayer && p.Ship != part.Ship);
				if ((allowSelf || !IsShipSelected(part.Ship)) | hasCommandablePartFromDifferentShip)
				{
					if (part.CanBeSalvagedByLocalPlayer(allowSalvageOwnShip: false) && SelectedCrewCommandableShips.Any())
					{
						return new CommandContext.PartContext(part);
					}
					if (SelectedCommandExecutableShips.Any() | hasCommandablePartFromDifferentShip)
					{
						return new CommandContext.PartContext(part);
					}
				}
			}
		}
		if (allowNugget && SelectedCrewCommandableShips.Any())
		{
			Nugget nugget = GetNuggetUnderCursor();
			if (nugget != null)
			{
				return new CommandContext.NuggetContext(nugget);
			}
		}
		return new CommandContext.PointContext(Game.Gui.Minimap.WorldMouseLoc ?? Sim.WorldMouseLoc);
		Command? _GetDisplayedCommand(Ship s)
		{
			if (PendingCommands.TryGetValue(s, out Command c))
			{
				return c;
			}
			return s.Commands.CurDisplayedCommand;
		}
	}

	/// <summary>
	/// Outputs various input state variables depending on player input.
	/// </summary>
	public void GetPlayerInputState(out bool showSelected, out bool appendMode, out bool widgetMode, out bool focusMode, out PartInputMode partsMode)
	{
		appendMode = Inputs.Game.AppendSelection;
		widgetMode = (bool)Inputs.Game.ShowCommandWidgets != Settings.AlwaysShowCommandWidgets && !Inputs.Game.SelectParts;
		focusMode = PendingCommands.Count == 0 && (bool)Inputs.View.FocusCursorMode;
		if (focusMode || PendingCommands.Count > 0)
		{
			partsMode = PartInputMode.Off;
		}
		else if ((bool)Inputs.Game.SelectParts)
		{
			partsMode = PartInputMode.On;
		}
		else if (!Settings.CtrlSelectsParts)
		{
			partsMode = PartInputMode.SelectedShipOnly;
		}
		else
		{
			partsMode = PartInputMode.Off;
		}
		showSelected = (appendMode | focusMode) || !Inputs.Game.Selection || !IsPlayerControlEnabled || _commandWidgetsReacted || (!Settings.AllowShipDeselection && !HasShipsInSelectionRect(onlySelectable: true));
	}

	/// <summary>
	/// Handles the act of clicking to target weapons on a part.
	/// </summary>
	public void HandleWeaponTargetContextClicked(Part targetPart, bool appendMode)
	{
		if (targetPart == null)
		{
			throw new ArgumentNullException("targetPart");
		}
		using TempList<Weapon> selectedWeapons = TempList<Weapon>.Alloc();
		if (SelectedParts.Count > 0)
		{
			foreach (Part part in SelectedParts)
			{
				foreach (Weapon w in Weapon.GetAllOnPart(part))
				{
					if (w.Ship.Commands.CanExecuteCommandsFromLocalPlayer && w.Rules.CanBeGivenExplicitTarget)
					{
						selectedWeapons.Add(w);
					}
				}
			}
		}
		else
		{
			foreach (Ship ship in SelectedShips)
			{
				if (ship.Commands.CanExecuteCommandsFromLocalPlayer)
				{
					selectedWeapons.AddRange(ship.Weapons.GetShipWideTargetableWeapons(confirmed: false));
				}
			}
		}
		if (selectedWeapons.Count <= 0)
		{
			return;
		}
		if (appendMode && selectedWeapons.All((Weapon weapon) => weapon.ExplicitTargets.HasTarget(targetPart, requireValid: false)))
		{
			MPRemoveTargetsInput mpInput = new MPRemoveTargetsInput();
			foreach (Weapon w2 in selectedWeapons)
			{
				WeaponTarget wt = w2.ExplicitTargets.GetWeaponTarget(targetPart, requireValid: false);
				mpInput.Targets.Add((w2, wt.UniqueID));
			}
			Game.NetManager.EnqueueInput(mpInput);
			return;
		}
		MPEnqueueTargetsInput mpInput2 = new MPEnqueueTargetsInput(appendMode, playLocalSound: true);
		foreach (Weapon w3 in selectedWeapons)
		{
			if (!w3.Rules.IsShipWideExplicitTargetingSuppressed(w3.Ship, targetPart))
			{
				WeaponTarget wt2 = new WeaponTarget(w3, targetPart, w3.Ship.Weapons.AllocLocalTargetID());
				mpInput2.Targets.Add((w3, wt2));
			}
		}
		Game.NetManager.EnqueueInput(mpInput2);
	}

	/// <summary>
	/// Handles the act of clicking to salvage a whole ship.
	/// </summary>
	/// <returns>True if an action was taken.</returns>
	public bool HandleSalvageContextClicked(Ship salvageShip, bool cancelOnly = false)
	{
		if (salvageShip == null)
		{
			throw new ArgumentNullException("salvageShip");
		}
		if (!salvageShip.CanBeSalvagedByLocalPlayer(Inputs.Game.AllowSalvageOwnShip))
		{
			cancelOnly = true;
		}
		bool salvaged = false;
		bool canceled = false;
		if (!cancelOnly)
		{
			CollisionAvoidanceFlags collisionAvoidance = Command.GetDesiredCollisionAvoidanceFlags();
			foreach (Ship ship in SelectedCrewCommandableShips)
			{
				if ((!Inputs.Game.AppendSelection || !ship.Commands.DisplayedCommands.Any((Command command) => command is BaseFollowCommand baseFollowCommand && baseFollowCommand.Target == salvageShip)) && ship != salvageShip)
				{
					HashSet<ID<ResourceRules>> autoCollectTypes = ship.Metadata.GetAutoCollectResourceTypes();
					SalvageCommand cmd = new SalvageCommand(ship, ship.Commands.AllocLocalCommandID(), salvageShip, autoCollectTypes, collisionAvoidance, isTentative: false, waitForCrew: true);
					Game.NetManager.EnqueueInput(new MPEnqueueCommandsInput(cmd, Inputs.Game.AppendSelection, playLocalSound: false)
					{
						AutoCancelSalvageJobs = false
					});
					salvaged = true;
				}
			}
		}
		else
		{
			foreach (Ship ship2 in SelectedCrewCommandableShips)
			{
				foreach (Part part in salvageShip.Parts)
				{
					if (ship2.Resources.IsSalvaging(part, MPValueType.Displayed))
					{
						Game.NetManager.EnqueueInput(new MPCancelSalvagePartInput(ship2, part));
						canceled = true;
					}
				}
				foreach (Command c in ship2.Commands.DisplayedCommands)
				{
					if (c is SalvageCommand sc && sc.Target == salvageShip)
					{
						Game.NetManager.EnqueueInput(new MPRemoveCommandInput(sc, autoCancelSalvageJobs: false));
						canceled = true;
					}
				}
			}
		}
		if (salvaged)
		{
			App.Audio.Play(Sim.Rules.SimGui.SalvageMineSound, AudioGroups.Interface);
		}
		if (canceled)
		{
			App.Audio.Play(Sim.Rules.SimGui.SalvageCancelSound, AudioGroups.Interface);
		}
		return salvaged | canceled;
	}

	/// <summary>
	/// Handles the act of clicking to salvage a part.
	/// </summary>
	/// <returns>True if an action was taken.</returns>
	public bool HandleSalvageContextClicked(Part salvagePart, int clicks, bool autoCancel, bool cancelOnly = false)
	{
		if (salvagePart == null)
		{
			throw new ArgumentNullException("salvagePart");
		}
		if (!salvagePart.CanBeSalvagedByLocalPlayer(Inputs.Game.AllowSalvageOwnShip))
		{
			cancelOnly = true;
		}
		bool salvaged = false;
		bool canceled = false;
		bool hasSalvageWeapons = SelectedCrewCommandableShips.Any((Ship s) => s.Weapons.HasOperationalSalvageWeapons);
		if (clicks >= 4 && !cancelOnly)
		{
			foreach (Ship ship in SelectedCrewCommandableShips)
			{
				HashSet<ID<ResourceRules>> autoCollectTypes = ship.Metadata.GetAutoCollectResourceTypes();
				foreach (Part part in salvagePart.Ship.Parts)
				{
					if (_CanSalvage(ship, part))
					{
						Game.NetManager.EnqueueInput(new MPSalvagePartInput(ship, part, autoCollectTypes));
						salvaged = true;
					}
				}
			}
		}
		else if (clicks == 3 && !cancelOnly)
		{
			foreach (Ship ship2 in SelectedCrewCommandableShips)
			{
				HashSet<ID<ResourceRules>> autoCollectTypes2 = ship2.Metadata.GetAutoCollectResourceTypes();
				foreach (Part part2 in salvagePart.Ship.Parts.GetPartsMatchingSelection(salvagePart, dontCheckRotationFlip: true, exactType: false))
				{
					if (_CanSalvage(ship2, part2))
					{
						Game.NetManager.EnqueueInput(new MPSalvagePartInput(ship2, part2, autoCollectTypes2));
						salvaged = true;
					}
				}
			}
		}
		else if (clicks == 2 && !cancelOnly)
		{
			foreach (Ship ship3 in SelectedCrewCommandableShips)
			{
				HashSet<ID<ResourceRules>> autoCollectTypes3 = ship3.Metadata.GetAutoCollectResourceTypes();
				foreach (Part part3 in salvagePart.Ship.Parts.GetContiguousPartsMatchingSelection(salvagePart, dontCheckRotationFlip: true, exactType: false))
				{
					if (_CanSalvage(ship3, part3))
					{
						Game.NetManager.EnqueueInput(new MPSalvagePartInput(ship3, part3, autoCollectTypes3));
						salvaged = true;
					}
				}
			}
		}
		else
		{
			foreach (Ship ship4 in SelectedCrewCommandableShips)
			{
				if (ship4.Resources.IsSalvaging(salvagePart, MPValueType.Displayed))
				{
					Game.NetManager.EnqueueInput(new MPCancelSalvagePartInput(ship4, salvagePart));
					canceled = true;
				}
			}
			if (!canceled && !cancelOnly)
			{
				foreach (Ship ship5 in SelectedCrewCommandableShips)
				{
					if (_CanSalvage(ship5, salvagePart))
					{
						HashSet<ID<ResourceRules>> autoCollectTypes4 = ship5.Metadata.GetAutoCollectResourceTypes();
						Game.NetManager.EnqueueInput(new MPSalvagePartInput(ship5, salvagePart, autoCollectTypes4));
						salvaged = true;
					}
				}
			}
		}
		if (salvaged)
		{
			App.Audio.Play(Sim.Rules.SimGui.SalvageMineSound, AudioGroups.Interface);
		}
		if (canceled)
		{
			App.Audio.Play(Sim.Rules.SimGui.SalvageCancelSound, AudioGroups.Interface);
		}
		return salvaged | canceled;
		bool _CanSalvage(Ship ship6, Part part4)
		{
			if (part4.Ship.CanBeAttackedByLocalPlayer && (part4.Rules.IsCrewSalvageable | hasSalvageWeapons) && !ship6.Resources.IsSalvaging(part4, MPValueType.Displayed))
			{
				return part4.DetWorldCenter.DistanceTo(ship6.DetWorldBoundingCircle) < GameApp.Rules.Crew.LoseHomeShipWarningDistance;
			}
			return false;
		}
	}

	/// <summary>
	/// Handles the act of clicking on a resource nugget.
	/// </summary>
	/// <returns>True if an action was taken.</returns>
	public bool HandleNuggetContextClicked(Nugget nugget, int clicks, bool cancelOnly = false, bool allowMultiCancel = false)
	{
		if (nugget == null)
		{
			throw new ArgumentNullException("nugget");
		}
		if (clicks >= 2 && !cancelOnly)
		{
			using (TempList<Nugget> nuggets = TempList<Nugget>.Alloc())
			{
				nuggets.Add(nugget);
				GetAdditionalNuggetsToCollect(nugget, nuggets);
				bool collected = false;
				foreach (Nugget n in nuggets)
				{
					collected |= _TryCollectNugget(n);
				}
				if (collected)
				{
					App.Audio.Play(Sim.Rules.SimGui.NuggetCollectSound, AudioGroups.Interface);
				}
				return collected;
			}
		}
		if (!cancelOnly && _TryCollectNugget(nugget))
		{
			App.Audio.Play(Sim.Rules.SimGui.NuggetCollectSound, AudioGroups.Interface);
			return true;
		}
		bool canceled = false;
		foreach (Ship ship in SelectedCrewCommandableShips)
		{
			foreach (ResourceTransferJob job in ship.Resources.GetTransferJobs(autoJobs: false))
			{
				if (job.Source is Nugget n2 && (n2 == nugget || (allowMultiCancel && clicks >= 2 && n2.ResourceType == nugget.ResourceType && Sim.WorldViewRect.IntersectsWith(n2.WorldSelectionCircle))))
				{
					Game.NetManager.EnqueueInput(new MPCancelMoveResourcesInput(job));
					canceled = true;
				}
			}
		}
		if (canceled)
		{
			App.Audio.Play(Sim.Rules.SimGui.NuggetCollectCancelSound, AudioGroups.Interface);
		}
		if (!canceled && !cancelOnly)
		{
			Game.Gui.PlayErrorSound();
			if (Sim.PlayerInput.SelectedCrewCommandableShips.All((Ship s) => nugget.Quantity - s.Resources.GetAnticipatedPickUp(nugget, MPValueType.Displayed) <= 0))
			{
				Game.Gui.CreateFloatingText(Strings.GetText("Hud/NuggetCollectAlreadyClaimed"), Sim.WorldMouseLoc, WidgetRules.Instance.BadTextColor);
			}
			else if (Sim.PlayerInput.SelectedCrewCommandableShips.All((Ship s) => s.WorldBoundingCircle.DistanceTo(nugget.WorldLocation) >= GameApp.Rules.Crew.LoseHomeShipWarningDistance))
			{
				Game.Gui.CreateFloatingText(Strings.GetText("Hud/NuggetCollectTooFar"), Sim.WorldMouseLoc, WidgetRules.Instance.BadTextColor);
			}
			else if (Sim.PlayerInput.SelectedCrewCommandableShips.Any((Ship s) => s.Resources.HasCapacityFor(nugget, MPValueType.Displayed, allowPartial: true)))
			{
				Game.Gui.CreateFloatingText(Strings.GetText("Hud/NuggetCollectNoPath"), Sim.WorldMouseLoc, WidgetRules.Instance.BadTextColor);
			}
			else
			{
				Game.Gui.CreateFloatingText(Strings.GetText("Hud/NuggetCollectFull"), Sim.WorldMouseLoc, WidgetRules.Instance.BadTextColor);
			}
		}
		return canceled;
		IResourceSink? _GetBestReceivingSink(Nugget nugget2, int quantity, out int bestCapacity)
		{
			foreach (Ship ship2 in SelectedCrewCommandableShips.OrderBy((Ship s) => s.WorldBoundingCircle.DistanceTo(nugget2.WorldLocation)))
			{
				if (ship2.WorldBoundingCircle.DistanceTo(nugget2.WorldLocation) < GameApp.Rules.Crew.LoseHomeShipWarningDistance)
				{
					IResourceSink ret = ship2.Resources.GetBestReceivingSink(nugget2, quantity, MPValueType.Displayed, out bestCapacity);
					if (ret != null)
					{
						return ret;
					}
				}
			}
			bestCapacity = 0;
			return null;
		}
		bool _TryCollectNugget(Nugget nugget2)
		{
			int remainingQuantity = nugget2.Quantity;
			if (SelectedCrewCommandableShips.All((Ship s) => s.Resources.GetAnticipatedPickUp(nugget2, MPValueType.Displayed) == 0))
			{
				while (remainingQuantity > 0)
				{
					IResourceSink sink = _GetBestReceivingSink(nugget2, remainingQuantity, out var capacity);
					if (sink == null)
					{
						break;
					}
					int quantity = Mathx.Min(remainingQuantity, capacity);
					CommandID jobID = MPMoveResourcesInput.GetJobOwner(nugget2, sink, Game.LocalPlayerIndex).Jobs.AllocLocalJobID();
					Game.NetManager.EnqueueInput(new MPMoveResourcesInput(nugget2, sink, quantity, jobID));
					remainingQuantity -= quantity;
				}
			}
			return remainingQuantity < nugget2.Quantity;
		}
	}

	/// <summary>
	/// Outputs all of the currently-selected weapons.
	/// </summary>
	public void GetSelectedWeapons(ICollection<Weapon> weapons, Predicate<Weapon>? condition = null)
	{
		if (weapons == null)
		{
			throw new ArgumentNullException("weapons");
		}
		if (SelectedParts.Count == 0)
		{
			return;
		}
		foreach (Part part in SelectedParts)
		{
			foreach (Weapon w in Weapon.GetAllOnPart(part))
			{
				if (condition == null || condition(w))
				{
					weapons.Add(w);
				}
			}
		}
	}

	/// <summary>
	/// Returns whether there are currently any weapon parts selected.
	/// </summary>
	public bool HasSelectedWeapons(Predicate<Weapon>? condition = null)
	{
		if (SelectedParts.Count == 0)
		{
			return false;
		}
		foreach (Part part in SelectedParts)
		{
			foreach (Weapon w in Weapon.GetAllOnPart(part))
			{
				if (condition == null || condition(w))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Removes any invalid pending commands.
	/// </summary>
	private void CullPendingCommands()
	{
		PendingCommands.RemoveAll((KeyValuePair<Ship, Command> kvp) => !IsShipSelected(kvp.Key) || !kvp.Value.IsValid());
	}

	/// <summary>
	/// Updates this component's logic. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's Updateables collection.
	/// </summary>
	protected override void Update(SceneRoot root)
	{
		CullSelectedShipsAndParts();
		CullPendingCommands();
	}

	private void CullBeforeDraw(object? sender, DrawEventArgs e)
	{
		CullSelectedShipsAndParts();
		CullPendingCommands();
	}

	/// <summary>
	/// Deselects any ships and parts that should no longer be selectable by the player.
	/// </summary>
	private void CullSelectedShipsAndParts()
	{
		DeselectShips((Ship s) => s.Sim == null || !s.IsWithinSightOfLocalPlayer);
		DeselectParts((Part p) => p.Ship?.Sim == null || !p.IsWithinSightOfLocalPlayer);
	}

	/// <summary>
	/// Called to handle player input for all command widgets.
	/// </summary>
	/// <returns>Whether any widgets reacted to player input.</returns>
	private bool InputCommandWidgets(bool widgetMode, bool appendMode)
	{
		if (SelectedShips.Count > 0 && SelectedParts.Count == 0)
		{
			float camScale = Sim.Camera.UniformScale;
			float pixelToWorldScale = Sim.PixelToWorldScale;
			GameRoot? game = Game;
			bool guiReacted = game != null && game.Gui.Reacted && !Inputs.NonWorldCommandEnabled && (!Inputs.General.UIClick || Inputs.General.UIClick.WasPressed) && !Inputs.General.UIClick.WasReleased;
			bool reacted = guiReacted;
			foreach (Ship ship in SelectedCommandExecutableShips)
			{
				CommandManager commands = ship.Commands;
				Vector2 worldMouseLoc = Sim.WorldMouseLoc;
				Vector2 screenMouseLoc = App.Mouse.Location;
				IntVector2? screenMouseLocOnCommandPressed = ScreenMouseLocOnCommandPressed;
				reacted = commands.InputCommands(worldMouseLoc, screenMouseLoc, screenMouseLocOnCommandPressed.HasValue ? new Vector2?(screenMouseLocOnCommandPressed.GetValueOrDefault()) : ((Vector2?)null), camScale, pixelToWorldScale, widgetMode, appendMode, reacted) | reacted;
			}
			if (reacted)
			{
				return !guiReacted;
			}
			return false;
		}
		return false;
	}

	/// <summary>
	/// Allows the user to left-click and click-and-drag to select ships and parts.
	/// </summary>
	private void InputSelectShipsAndParts(bool appendMode, bool focusMode, PartInputMode partsMode)
	{
		if (_camRelSelectionStart.HasValue)
		{
			Vector2 curWorldViewLoc = Sim.Camera.ViewController.FrameOfReference?.SelectionRectFrameOfReference.TransformPointToWorld(Sim.Camera.ViewController.SelectionRectFRLocation) ?? Sim.Camera.ViewController.SelectionRectFRLocation;
			Vector2 prevWorldViewLoc = Sim.Camera.ViewController.FrameOfReference?.SelectionRectFrameOfReference.TransformPointToWorld(_prevFRViewLoc) ?? _prevFRViewLoc;
			Vector2 crCamMovement = TransformWorldPointToCamRel(curWorldViewLoc) - TransformWorldPointToCamRel(prevWorldViewLoc);
			Vector2? camRelSelectionStart = _camRelSelectionStart;
			Vector2 v = crCamMovement;
			_camRelSelectionStart = (camRelSelectionStart.HasValue ? new Vector2?(camRelSelectionStart.GetValueOrDefault() - v) : ((Vector2?)null));
			_prevFRViewLoc = Sim.Camera.ViewController.SelectionRectFRLocation;
			_camRelSelectionEnd = TransformWorldPointToCamRel(Sim.WorldMouseLoc);
		}
		if (_camRelSelectionStart.HasValue && (bool)Inputs.Game.Selection && !Inputs.Game.Selection.WasPressed)
		{
			return;
		}
		if (Inputs.Game.Selection.WasReleased && _camRelSelectionStart.HasValue && _pressedToSelect)
		{
			_pressedToSelect = false;
			if (focusMode)
			{
				using TempList<Ship> ships = TempList<Ship>.Alloc();
				GetShipsInSelectionRect(ships, onlySelectable: false, preferLocalPlayerShips: false, preferSignificantShips: true);
				if (ships.Count == 1 && (Sim.Camera.ViewController.FrameOfReference == ships[0] || ships[0].WorldBoundingCircle.Contains(Sim.Camera.WorldLocation)))
				{
					TempList<Part> parts = TempList<Part>.Alloc();
					try
					{
						Sim.PlayerInput.GetPartsInSelectionRect(ships[0], parts);
						if (parts.Count > 0)
						{
							Sim.Camera.ViewController.FocusOn(parts, appendMode, playSound: true);
							bool sameShip = parts.All((Part p) => p.Ship == parts[0].Ship);
							Sim.Camera.ViewController.SetFrameOfReference(sameShip ? parts[0].Ship : null);
							if (!sameShip || Sim.Camera.ViewController.FrameOfRotation != parts[0].Ship)
							{
								Sim.Camera.ViewController.SetFrameOfRotation(null);
							}
						}
					}
					finally
					{
						if (parts != null)
						{
							((IDisposable)parts).Dispose();
						}
					}
				}
				else if (ships.Count == 1)
				{
					Sim.Camera.ViewController.FocusOn(ships[0], appendMode, playSound: true, cancelOnArrival: false, setFrameOfReference: true, setFrameOfRotation: false, zeroFRRotation: false, clearFrameOfReference: false, Sim.Camera.ViewController.FrameOfRotation != ships[0]);
				}
				else if (ships.Count > 1)
				{
					Sim.Camera.ViewController.FocusOn(ships, appendMode, playSound: true, clearFrameOfReference: true, clearFrameOfRotation: true);
				}
			}
			else
			{
				using TempList<Ship> ships2 = TempList<Ship>.Alloc();
				GetShipsInSelectionRect(ships2, onlySelectable: true, preferLocalPlayerShips: true);
				Ship selectedShip = GetSingleSelectedShip();
				bool preserveEmptyPartSelection = Game.Gui.GetSelectionState() is AdjustWeaponCoverageState;
				if (partsMode == PartInputMode.On || (partsMode == PartInputMode.SelectedShipOnly && selectedShip != null && ships2.Count == 1 && ships2[0] == selectedShip))
				{
					using TempList<Part> parts2 = TempList<Part>.Alloc();
					if (partsMode == PartInputMode.On)
					{
						foreach (Ship ship in ships2)
						{
							GetPartsInSelectionRect(ship, parts2);
						}
					}
					else
					{
						GetPartsInSelectionRect(selectedShip, parts2);
					}
					if (parts2.Count == 1 && Inputs.Game.SelectSameTypedParts.WasReleased && SelectedParts.Contains(parts2[0]))
					{
						parts2.AddRange(parts2[0].Ship.Parts.GetPartsMatchingSelection(parts2[0], Inputs.Game.SelectSameTypedPartsIgnoreRotation.WasReleased, exactType: false));
					}
					if (!appendMode && (!preserveEmptyPartSelection || parts2.Count > 0))
					{
						ClearSelectedParts();
					}
					bool addedPart = false;
					if (appendMode && parts2.Count > 0 && parts2.All((Part p) => p.IsSelected))
					{
						DeselectParts(parts2, playSound: true);
					}
					else
					{
						foreach (Part part in parts2)
						{
							SelectPart(part);
							addedPart = true;
						}
					}
					if (addedPart)
					{
						App.Audio.Play(Sim.Rules.SimGui.PartSelectSound, AudioGroups.Interface);
					}
				}
				else if ((Settings.AllowShipDeselection && SelectedParts.Count == 0) || ships2.Count > 0)
				{
					if (!appendMode)
					{
						ClearSelectedShips();
						ClearSelectedParts();
					}
					bool addedShip = false;
					if (appendMode && ships2.Count > 0 && ships2.All((Ship s) => s.IsSelected) && SelectedParts.Count == 0 && (Settings.AllowShipDeselection || SelectedShips.Count > ships2.Count))
					{
						DeselectShips(ships2);
						App.Audio.Play(Sim.Rules.SimGui.ShipSelectSound, AudioGroups.Interface);
					}
					else
					{
						foreach (Ship ship2 in ships2)
						{
							SelectShip(ship2);
							ClearSelectedParts();
							addedShip = true;
						}
					}
					if (addedShip)
					{
						App.Audio.Play(Sim.Rules.SimGui.ShipSelectSound, AudioGroups.Interface);
						Inputs.Game.SelectSameTypedParts.ResetPresses();
						Inputs.Game.SelectSameTypedPartsIgnoreRotation.ResetPresses();
					}
				}
				else if (!appendMode && !preserveEmptyPartSelection)
				{
					ClearSelectedParts();
				}
			}
		}
		else if (Inputs.Game.Selection.WasPressed)
		{
			_pressedToSelect = true;
		}
		if (!Game.Gui.Reacted)
		{
			_camRelSelectionStart = TransformWorldPointToCamRel(Sim.WorldMouseLoc);
			_prevFRViewLoc = Sim.Camera.ViewController.SelectionRectFRLocation;
			_camRelSelectionEnd = TransformWorldPointToCamRel(Sim.WorldMouseLoc);
		}
		else
		{
			_camRelSelectionStart = null;
		}
	}

	/// <summary>
	/// Allows the user right-click to command ships.
	/// </summary>
	private void InputCommands(bool appendMode, PartInputMode partMode)
	{
		if (Inputs.Game.Command.WasReleased)
		{
			bool partsSelected = Sim.PlayerInput.SelectedParts.Count > 0;
			CommandContext context = Game.Gui.UICommandContext ?? GetCommandContext(!partsSelected && partMode != PartInputMode.On, allowPart: true, !partsSelected);
			CommandContext.PartContext partContext = context as CommandContext.PartContext;
			if (partContext != null)
			{
				if (partContext.Part.Ship.DefaultToAttack || Sim.PlayerInput.SelectedShips.Any((Ship s) => s.Commands.CurDisplayedCommand is AttackCommand attackCommand && attackCommand.Target == partContext.Part.Ship))
				{
					HandleWeaponTargetContextClicked(partContext.Part, appendMode);
				}
				else if (!partsSelected && partContext.Part.CanBeSalvagedByLocalPlayer(allowSalvageOwnShip: false))
				{
					HandleSalvageContextClicked(partContext.Part, _GetClicks(), autoCancel: true);
				}
				else if (partMode == PartInputMode.On)
				{
					HandleWeaponTargetContextClicked(partContext.Part, appendMode);
				}
				else if (partsSelected)
				{
					Game.Gui.ShipGui.FlashCancelButton();
				}
				return;
			}
			if (context is CommandContext.NuggetContext nuggetContext)
			{
				HandleNuggetContextClicked(nuggetContext.Nugget, _GetClicks());
				return;
			}
		}
		if (Inputs.Game.Command.WasPressed)
		{
			ISelectionState? selectionState = Game.Gui.GetSelectionState();
			if (selectionState == null || selectionState.AllowShipCommands)
			{
				bool partsSelected2 = Sim.PlayerInput.SelectedParts.Count > 0;
				CommandContext context2 = Game.Gui.UICommandContext ?? GetCommandContext(!partsSelected2 && partMode != PartInputMode.On);
				if (context2 is CommandContext.PartContext || context2 is CommandContext.NuggetContext)
				{
					return;
				}
				if (partsSelected2 && !(context2 is CommandContext.PartContext))
				{
					Game.Gui.ShipGui.FlashCancelButton();
					return;
				}
				foreach (Ship ship in SelectedCommandExecutableShips)
				{
					if (!PendingCommands.ContainsKey(ship))
					{
						Command c = ship.Commands.CreateCommand(context2, appendMode, isTentative: true, SelectedShips);
						if (c != null)
						{
							PendingCommands[ship] = c;
						}
					}
				}
				Command.SeparateCommands(PendingCommands.Values, Sim.WorldMouseLoc);
				Inputs.Game.CommandDoubleClick.ResetPresses();
				Inputs.Game.CommandTripleClick.ResetPresses();
				Inputs.Game.CommandQuadrupleClick.ResetPresses();
				return;
			}
		}
		if (partMode != PartInputMode.On && Inputs.Game.Command.WasReleased)
		{
			MPEnqueueCommandsInput mpInput = new MPEnqueueCommandsInput(appendMode, playLocalSound: true);
			foreach (Command pendingCommand in PendingCommands.Values)
			{
				pendingCommand.PlayerTimeGiven = App.Clock.Time;
				if (pendingCommand.IsValid() && pendingCommand.Ship.Commands.CanExecuteCommandsFromLocalPlayer)
				{
					mpInput.Commands.Add(pendingCommand);
				}
			}
			if (Inputs.Game.CommandDoubleClick.WasReleased != Settings.EnableArrivalMatching)
			{
				mpInput.MatchArrivalTimes();
			}
			if (appendMode && Inputs.Game.CommandDoubleClick.WasReleased)
			{
				Game.NetManager.EnqueueInput(mpInput.CreateRemovePreviousDoubleClickCommandsInput(autoCancelSalvageJobs: true));
			}
			Game.NetManager.EnqueueInput(mpInput);
			PendingCommands.Clear();
			return;
		}
		if (partMode != PartInputMode.On && (bool)Inputs.Game.Command)
		{
			Vector2 worldMouseLoc = Game.Gui.Minimap.WorldMouseLoc ?? Sim.WorldMouseLoc;
			{
				foreach (Command pendingCommand2 in PendingCommands.Values.Where((Command command) => command.PlayerTimeGiven == Time.MaxValue))
				{
					pendingCommand2.HoldClickAdjust(worldMouseLoc, App.Mouse.Location, ScreenMouseLocOnCommandPressed.Value);
				}
				return;
			}
		}
		PendingCommands.Clear();
		static int _GetClicks()
		{
			if (Inputs.Game.CommandQuadrupleClick.WasReleased)
			{
				return 4;
			}
			if (Inputs.Game.CommandTripleClick.WasReleased)
			{
				return 3;
			}
			if (Inputs.Game.CommandDoubleClick.WasReleased)
			{
				return 2;
			}
			return 1;
		}
	}

	/// <summary>
	/// Outputs the ships inside the specified selection rect.
	/// </summary>
	/// <param name="inSightOnly">If true, only ships that are within sight of the local player's ships will be returned.</param>
	private void GetShipsInRect(RotRect rect, ICollection<Ship> found, bool inSightOnly, Predicate<Ship>? condition = null)
	{
		Vector2 minSize = new Vector2(0.4f, 0.4f) * Sim.Camera.UniformScale;
		RotRect inflated = rect.Inflate(Mathx.Max(0f, (minSize.X - rect.Width) / 2f), Mathx.Max(0f, (minSize.Y - rect.Height) / 2f));
		Sim.Ships.FindIntersectingWith(inflated, found, approximate: false, (Ship ship) =>
		{
			if (inSightOnly && !ship.IsWithinSightOfLocalPlayer)
			{
				return false;
			}
			return (condition == null || condition(ship)) && rect.IntersectsWith(ship.WorldBoundingCircle);
		});
	}

	/// <summary>
	/// Called when a ship is added to the game.
	/// </summary>
	private void OnShipAdded(object? sender, Ship ship)
	{
		ship.StructureContiguity.ShipSplit += OnShipSplit;
	}

	/// <summary>
	/// Called when a ship is removed from the game.
	/// </summary>
	private void OnShipRemoving(object? sender, Ship ship)
	{
		ship.StructureContiguity.ShipSplit -= OnShipSplit;
	}

	/// <summary>
	/// Called when a ship in the game has split into a new ship.
	/// </summary>
	private void OnShipSplit(Ship oldShip, Ship newShip)
	{
		if (IsShipSelected(oldShip) && newShip.IsSignificant && Game?.Gui.GetSelectionState(evenWhenTempDisabled: true)?.DisableSplitShipSelection != true)
		{
			SelectShip(newShip);
		}
	}

	/// <summary>
	/// Called when the camera's frame of reference has changed.
	/// </summary>
	private void OnFrameOfReferenceChanged(object? sender, ValueChangedEventArgs<IFrameOfReference?> e)
	{
		if (_camRelSelectionStart.HasValue)
		{
			Vector2 worldPoint = e.OldValue?.SelectionRectFrameOfReference.TransformPointToWorld(_prevFRViewLoc) ?? _prevFRViewLoc;
			_prevFRViewLoc = e.NewValue?.SelectionRectFrameOfReference.TransformPointFromWorld(worldPoint) ?? worldPoint;
		}
	}

	/// <summary>
	/// Transforms the specified world point to a camera-relative point.
	/// </summary>
	private Vector2 TransformWorldPointToCamRel(Vector2 worldPoint)
	{
		return (worldPoint - Sim.Camera.Camera.Node.WorldLocation).RotateAroundOrigin(0f - (float)Sim.Camera.Camera.Node.WorldRotation);
	}

	/// <summary>
	/// Transforms the specified camera-relative point to a world-relative point.
	/// </summary>
	private Vector2 TransformWorldPointFromCamRel(Vector2 camRelPoint)
	{
		return camRelPoint.RotateAroundOrigin(Sim.Camera.Camera.Node.WorldRotation) + Sim.Camera.Camera.Node.WorldLocation;
	}
}
