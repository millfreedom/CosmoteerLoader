using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Game;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Creative.MPInputs;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Cameras;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Geometry.Containers;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Dialogs;
using Halfling.Pooling;
using Halfling.Scene2D;

namespace Cosmoteer.Modes.Creative.SelectionStates.SelectObjects;

/// <summary>
/// Allows the player to select and manipulate objects in the game simulation.
/// </summary>
internal class SelectObjectsState : BaseSelectionState
{
	/// <summary>
	/// Creates and manages all of the widgets for a SimObject.
	/// </summary>
	private class SOSObjectWidgets
	{
		private readonly List<ISOSWidget> _widgets = new List<ISOSWidget>();

		/// <summary>
		/// Creates the widgets for the specified object.
		/// </summary>
		public SOSObjectWidgets(SelectObjectsState state, ISelectableSimObject obj)
		{
			if (obj == null)
			{
				throw new ArgumentNullException("obj");
			}
			if (obj is ITransformableSimObject tso)
			{
				if (tso.CanMove)
				{
					_widgets.Add(new SOSMoverWidget(state, GameApp.Rules.CreativeMode.Gui.ObjectMoverWidget, tso));
				}
				if (tso.CanRotate)
				{
					_widgets.Add(new SOSRotatorWidget(state, GameApp.Rules.CreativeMode.Gui.ObjectRotatorWidget, tso, Direction.Up));
				}
				if (tso.CanScale)
				{
					_widgets.Add(new SOSScalerWidget(state, GameApp.Rules.CreativeMode.Gui.ObjectScalerWidget, tso, Direction.UpLeft));
					_widgets.Add(new SOSScalerWidget(state, GameApp.Rules.CreativeMode.Gui.ObjectScalerWidget, tso, Direction.UpRight));
					_widgets.Add(new SOSScalerWidget(state, GameApp.Rules.CreativeMode.Gui.ObjectScalerWidget, tso, Direction.DownRight));
					_widgets.Add(new SOSScalerWidget(state, GameApp.Rules.CreativeMode.Gui.ObjectScalerWidget, tso, Direction.DownLeft));
				}
			}
			if (obj is IConfigurableSimObject cso)
			{
				_widgets.Add(new SOSConfigWidget(state, GameApp.Rules.CreativeMode.Gui.ObjectConfigWidget, cso));
			}
		}

		/// <summary>
		/// Handles player input.
		/// </summary>
		/// <returns>Whether any widgets reacted to player input.</returns>
		public bool Input(float pixelToWorldScale, Vector2 worldMouseLoc)
		{
			bool reacted = false;
			foreach (ISOSWidget widget in _widgets)
			{
				reacted |= widget.Input(pixelToWorldScale, worldMouseLoc, reacted);
			}
			return reacted;
		}

		/// <summary>
		/// Draws thw widgets' underlays to the screen.
		/// </summary>
		public void DrawUnderlays(float pixelToWorldScale, Vector2 worldMouseLoc)
		{
			foreach (ISOSWidget widget in _widgets)
			{
				widget.DrawUnderlays(pixelToWorldScale, worldMouseLoc);
			}
		}

		/// <summary>
		/// Draws thw widgets' overlays to the screen.
		/// </summary>
		public void DrawOverlays(float pixelToWorldScale, Vector2 worldMouseLoc)
		{
			foreach (ISOSWidget widget in _widgets)
			{
				widget.DrawOverlays(pixelToWorldScale, worldMouseLoc);
			}
		}
	}

	private RotRect? _frSelectionRect;

	private Vector2? _mouseOriginWorldLoc;

	private Vector2? _mouseOriginScreenLoc;

	private readonly Dictionary<ISelectableSimObject, SOSObjectWidgets> _selectedObjects = new Dictionary<ISelectableSimObject, SOSObjectWidgets>();

	/// <summary>
	/// Gets the creative mode gui rules.
	/// </summary>
	public CreativeModeGuiRules Rules => GameApp.Rules.CreativeMode.Gui;

	/// <summary>
	/// Gets whether selection overlays for ships and parts should be disabled.
	/// </summary>
	public override bool DisableSelectionOverlays => true;

	/// <summary>
	/// Gets whether the player should be able to use hotkeys to select ships.
	/// </summary>
	public override bool AllowShipSelectionHotkeys => true;

	/// <summary>
	/// Gets whether this state being active will still allow the player to be able to interact with the miniview in the standard ways.
	/// </summary>
	public override bool AllowStandardMiniviewInteraction => true;

	/// <summary>
	/// Gets whether this selection state has been temporarily disabled and should be treated as if it is not active.
	/// </summary>
	public override bool IsTempDisabled
	{
		get
		{
			if ((bool)Inputs.View.FocusCursorMode)
			{
				return !Inputs.View.RotationFocusSelected.WasPressed;
			}
			return false;
		}
	}

	/// <summary>
	/// Creates a new SelectObjectsState.
	/// </summary>
	public SelectObjectsState(GameRoot game)
		: base(game)
	{
	}

	/// <summary>
	/// Will be called when this selection state is selected.
	/// </summary>
	public override void OnSelected()
	{
		MirrorSelectedShips();
		Sim.Camera.ViewController.FrameOfReferenceChanged += OnFrameOfReferenceChanged;
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public override void OnDeselected()
	{
		_frSelectionRect = null;
		_mouseOriginWorldLoc = null;
		_mouseOriginScreenLoc = null;
		_selectedObjects.Clear();
		Sim.Camera.ViewController.FrameOfReferenceChanged -= OnFrameOfReferenceChanged;
	}

	/// <summary>
	/// Draws the state immediately before the scene is drawn.
	/// </summary>
	public override void DrawUnderlay()
	{
		CullSelectedObjects();
		if (_selectedObjects.Count > 0 && (!Inputs.Game.Selection || (bool)Inputs.Game.AppendSelection || Game.Gui.Reacted || !_frSelectionRect.HasValue))
		{
			float pixelToWorldScale = Sim.PixelToWorldScale;
			foreach (SOSObjectWidgets widgets in _selectedObjects.Values)
			{
				widgets.DrawUnderlays(pixelToWorldScale, Sim.WorldMouseLoc);
			}
		}
		if (!Inputs.Game.Command)
		{
			return;
		}
		using TempDictionary<ITransformableSimObject, (Vector2, Direction)> locs = TempDictionary<ITransformableSimObject, (Vector2, Direction)>.Alloc();
		GetMovementLocations(locs);
		foreach (KeyValuePair<ITransformableSimObject, (Vector2, Direction)> item in locs)
		{
			item.Deconstruct(out var key, out var value);
			(Vector2, Direction) tuple = value;
			ITransformableSimObject obj = key;
			var (center, rot) = tuple;
			obj.DrawGhost(center, rot, obj.WorldScale, Rules.ObjectGhostColor);
		}
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	public override void DrawOverlay()
	{
		if (!Game.Gui.Reacted)
		{
			Game.Cursor = Rules.SelectObjectsCursor;
		}
		CullSelectedObjects();
		if (_selectedObjects.Count > 0 && (!Inputs.Game.Selection || (bool)Inputs.Game.AppendSelection || Game.Gui.Reacted || !_frSelectionRect.HasValue))
		{
			foreach (ISelectableSimObject obj in _selectedObjects.Keys)
			{
				Rules.SelectedObjectNineSlice.Draw(GetSelectionRect(obj), Color.White, Sim.Camera.WorldUniformScale);
			}
			float pixelToWorldScale = Sim.PixelToWorldScale;
			foreach (SOSObjectWidgets widgets in _selectedObjects.Values)
			{
				widgets.DrawOverlays(pixelToWorldScale, Sim.WorldMouseLoc);
			}
		}
		if (_frSelectionRect.HasValue)
		{
			using TempHashSet<ISelectableSimObject> tentativeObjects = TempHashSet<ISelectableSimObject>.Alloc();
			GetObjectsToSelect(tentativeObjects);
			foreach (ISelectableSimObject obj2 in tentativeObjects)
			{
				Rules.TentativeSelectedObjectNineSlice.Draw(GetSelectionRect(obj2), Color.White, Sim.Camera.WorldUniformScale);
			}
		}
		RotRect? frSelectionRect = _frSelectionRect;
		if (frSelectionRect.HasValue && frSelectionRect.GetValueOrDefault().Size.Length >= 0.01f)
		{
			RotRect worldSelectionRect = GetWorldSelectionRect(_frSelectionRect.Value);
			App.Graphics.SetToMaterial(Rules.ObjectSelectionFillSprite);
			App.Graphics.Draw<Quad>(new Quad(worldSelectionRect, Rules.ObjectSelectionFillSprite));
			App.Graphics.SetToMaterial(Rules.ObjectSelectionOutlineSprite);
			App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Edge1, Rules.ObjectSelectionOutlineSprite.VertexColor, Rules.ObjectSelectionOutlineSprite.UVRect.LeftEdge));
			App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Edge2, Rules.ObjectSelectionOutlineSprite.VertexColor, Rules.ObjectSelectionOutlineSprite.UVRect.TopEdge));
			App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Edge3, Rules.ObjectSelectionOutlineSprite.VertexColor, Rules.ObjectSelectionOutlineSprite.UVRect.RightEdge));
			App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Edge4, Rules.ObjectSelectionOutlineSprite.VertexColor, Rules.ObjectSelectionOutlineSprite.UVRect.BottomEdge));
		}
	}

	/// <summary>
	/// Called in place of Input() while input is disabled.
	/// </summary>
	public override void NoInput()
	{
		HandleHotkeys();
		CullSelectedObjects();
		MirrorSelectedShips();
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		CullSelectedObjects();
		MirrorSelectedShips();
		bool widgetsReacted = false;
		float pixelToWorldScale = Sim.PixelToWorldScale;
		foreach (SOSObjectWidgets widgets in _selectedObjects.Values)
		{
			widgetsReacted = widgetsReacted || widgets.Input(pixelToWorldScale, Sim.WorldMouseLoc);
		}
		if (_frSelectionRect.HasValue && (bool)Inputs.Game.Selection && !Inputs.Game.Selection.WasPressed)
		{
			Vector2 frameLoc = Sim.Camera.ViewController.FrameOfReference?.WorldLocation ?? Vector2.Zero;
			Vector2 frameMouseLoc = Sim.WorldMouseLoc - frameLoc;
			RotRect r = _frSelectionRect.Value;
			r.Rotation = Sim.Camera.WorldRotation;
			Vector2 rotatedMouseLoc = frameMouseLoc.RotateAround(r.Location, 0f - (float)r.Rotation);
			r.Right = rotatedMouseLoc.X;
			r.Bottom = rotatedMouseLoc.Y;
			_frSelectionRect = r;
		}
		else
		{
			if (Inputs.Game.Selection.WasReleased && _frSelectionRect.HasValue)
			{
				using TempHashSet<ISelectableSimObject> tentativeObjects = TempHashSet<ISelectableSimObject>.Alloc();
				GetObjectsToSelect(tentativeObjects);
				if ((bool)Inputs.Game.AppendSelection)
				{
					if (tentativeObjects.Count == 1 && _selectedObjects.ContainsKey(tentativeObjects.First()))
					{
						ISelectableSimObject obj = tentativeObjects.First();
						_selectedObjects.Remove(obj);
						if (obj is Ship { IsSelectable: not false } ship)
						{
							Sim.PlayerInput.DeselectShip(ship);
						}
					}
					else
					{
						foreach (ISelectableSimObject obj2 in tentativeObjects)
						{
							if (!_selectedObjects.ContainsKey(obj2))
							{
								_selectedObjects.Add(obj2, new SOSObjectWidgets(this, obj2));
							}
						}
						Sim.PlayerInput.SelectShips(from s in tentativeObjects.OfType<Ship>()
							where s.IsSelectable
							select s);
					}
				}
				else
				{
					_selectedObjects.Clear();
					foreach (ISelectableSimObject obj3 in tentativeObjects)
					{
						_selectedObjects.Add(obj3, new SOSObjectWidgets(this, obj3));
					}
					Sim.PlayerInput.ClearSelectedShips();
					Sim.PlayerInput.SelectShips(from s in tentativeObjects.OfType<Ship>()
						where s.IsSelectable
						select s);
				}
			}
			if (!Game.Gui.Reacted && !widgetsReacted)
			{
				Vector2 frameLoc2 = Sim.Camera.ViewController.FrameOfReference?.WorldLocation ?? Vector2.Zero;
				_frSelectionRect = new RotRect(Sim.WorldMouseLoc - frameLoc2, in Vector2.Zero, Sim.Camera.WorldRotation);
			}
			else
			{
				_frSelectionRect = null;
			}
			if (Inputs.Game.Command.WasPressed)
			{
				_mouseOriginWorldLoc = Sim.WorldMouseLoc;
				_mouseOriginScreenLoc = App.Mouse.Location;
			}
			else if (Inputs.Game.Command.WasReleased && _mouseOriginWorldLoc.HasValue && _mouseOriginScreenLoc.HasValue)
			{
				using TempDictionary<ITransformableSimObject, (Vector2, Direction)> locs = TempDictionary<ITransformableSimObject, (Vector2, Direction)>.Alloc();
				GetMovementLocations(locs);
				MPTransformObjectsInput mpInput = new MPTransformObjectsInput();
				foreach (KeyValuePair<ITransformableSimObject, (Vector2, Direction)> item in locs)
				{
					item.Deconstruct(out var key, out var value);
					(Vector2, Direction) tuple = value;
					ITransformableSimObject obj4 = key;
					var (center, rot) = tuple;
					obj4.GetLocalTransform(center, rot, obj4.WorldScale, out var localCenter, out var localRot, out var localScale);
					mpInput.Objects.Add(((SimObject)obj4, localCenter, localRot, localScale));
				}
				Game.NetManager.EnqueueInput(mpInput);
			}
			if (!Inputs.Game.Command)
			{
				_mouseOriginWorldLoc = null;
				_mouseOriginScreenLoc = null;
			}
		}
		HandleHotkeys();
	}

	/// <summary>
	/// Selects the specified object.
	/// </summary>
	public void SelectObject(ISelectableSimObject obj, bool append)
	{
		if (!append)
		{
			_selectedObjects.Clear();
		}
		_selectedObjects.Add(obj, new SOSObjectWidgets(this, obj));
	}

	/// <summary>
	/// Returns whether the specified object is currently selected.
	/// </summary>
	public bool IsObjectSelected(ISelectableSimObject obj)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		return _selectedObjects.ContainsKey(obj);
	}

	/// <summary>
	/// Returns the selection rect of the specified object, possibly increased in size so it's not too small.
	/// </summary>
	public RotRect GetSelectionRect(ISelectableSimObject obj)
	{
		RotRect rr = obj.SelectionRect;
		float minSize = Sim.Camera.Camera.Node.WorldUniformScale;
		float newWidth = Mathx.Max(rr.Width, minSize);
		float newHeight = Mathx.Max(rr.Height, minSize);
		return RotRect.CenteredOn(rr.Center, new Vector2(newWidth, newHeight), rr.Rotation);
	}

	/// <summary>
	/// Fills the specified collection with the objects that should be selected.
	/// </summary>
	private void GetObjectsToSelect(HashSet<ISelectableSimObject> found)
	{
		Vector2 minSize = new Vector2(0.4f, 0.4f) * Sim.Camera.UniformScale;
		RotRect worldSelectionRect = GetWorldSelectionRect(_frSelectionRect.Value);
		worldSelectionRect = worldSelectionRect.Inflate(Mathx.Max(0f, (minSize.X - worldSelectionRect.Width) / 2f), Mathx.Max(0f, (minSize.Y - worldSelectionRect.Height) / 2f));
		using TempList<Geo<IRenderableSceneObject, Rect>> geos = TempList<Geo<IRenderableSceneObject, Rect>>.Alloc();
		Sim.BoundedRenderables.FindIntersectsWith(worldSelectionRect, geos);
		foreach (var (obj, _) in geos)
		{
			if (obj is SceneComponent { Node: ISelectableSimObject sobj } && sobj.IntersectsWith(worldSelectionRect))
			{
				found.Add(sobj);
			}
		}
		using TempList<Nugget> nuggets = TempList<Nugget>.Alloc();
		Sim.Nuggets.FindIntersectingWith(worldSelectionRect, nuggets);
		foreach (Nugget n in nuggets)
		{
			found.Add(n);
		}
		foreach (ObjectIndicatorSource source in ObjectIndicatorSource.GetAllInScene(Sim))
		{
			if (source.Node is ISelectableSimObject sobj2 && sobj2.IntersectsWith(worldSelectionRect))
			{
				found.Add(sobj2);
			}
		}
	}

	/// <summary>
	/// Outputs the movement locations (and rotations) for all the selected objects that can be moved.
	/// </summary>
	private void GetMovementLocations(IDictionary<ITransformableSimObject, (Vector2, Direction)> locs)
	{
		if (_selectedObjects.Count == 0)
		{
			return;
		}
		Vector2 boundsCenter = Rect.BoundPoints(from transformableSimObject in _selectedObjects.Keys.OfType<ITransformableSimObject>()
			select transformableSimObject.WorldCenter).Center;
		Vector2 screenMouseLoc = App.Mouse.Location;
		Direction? dir = null;
		if (_mouseOriginScreenLoc.HasValue && _mouseOriginWorldLoc.HasValue)
		{
			Vector2 v = Sim.WorldMouseLoc;
			Vector2? mouseOriginWorldLoc = _mouseOriginWorldLoc;
			if ((!mouseOriginWorldLoc.HasValue || v != mouseOriginWorldLoc.GetValueOrDefault()) && screenMouseLoc.DistanceSquaredTo(_mouseOriginScreenLoc.Value) >= (GameApp.Rules.Commands.Move.RightClickAdjustPixelThreshold * GuiRoot.GlobalUIScale).Squared())
			{
				dir = _mouseOriginWorldLoc.Value.DirectionTo(Sim.WorldMouseLoc);
			}
		}
		foreach (ITransformableSimObject obj in _selectedObjects.Keys.OfType<ITransformableSimObject>())
		{
			Vector2 offset = obj.WorldCenter - boundsCenter;
			Vector2 loc = (_mouseOriginWorldLoc ?? Sim.WorldMouseLoc) + offset;
			Direction rot = ((!dir.HasValue) ? obj.WorldRotation : (dir.Value - (((float?)(obj as Ship)?.FlightDirection) ?? (0f - (float)Angle.Ninety))));
			locs.Add(obj, (loc, rot));
		}
	}

	/// <summary>
	/// Handles any hotkey presses.
	/// </summary>
	private void HandleHotkeys()
	{
		if (Inputs.Game.SelectAllShips.WasPressed)
		{
			_selectedObjects.Clear();
			foreach (ISelectableSimObject sobj in Sim.Descendants.OfType<ISelectableSimObject>())
			{
				_selectedObjects.Add(sobj, new SOSObjectWidgets(this, sobj));
			}
		}
		if (Inputs.View.RotationFocusSelected.WasPressed)
		{
			IEnumerable<IFocusTarget> objs = _selectedObjects.Keys.OfType<IFocusTarget>();
			if (objs.Count() == 1)
			{
				IFocusTarget obj = objs.First();
				Sim.Camera.ViewController.FocusOn(obj, Inputs.Game.AppendSelection, playSound: true, cancelOnArrival: false, obj is IFrameOfReference, obj is IFrameOfRotation, zeroFRRotation: false, clearFrameOfReference: true, clearFrameOfRotation: true);
				if (obj is Ship ship)
				{
					Sim.Camera.ViewController.FRTargetRotation = ship.FlightDirection + Angle.Ninety;
				}
				else
				{
					Sim.Camera.ViewController.FRTargetRotation = Direction.Zero;
				}
			}
			else
			{
				Sim.Camera.ViewController.FocusOn(objs, Inputs.Game.AppendSelection, playSound: true, clearFrameOfReference: true, clearFrameOfRotation: true);
			}
		}
		else if (Inputs.View.FocusSelected.WasPressed)
		{
			IEnumerable<IFocusTarget> objs2 = _selectedObjects.Keys.OfType<IFocusTarget>();
			if (objs2.Count() == 1)
			{
				IFocusTarget obj2 = objs2.First();
				Sim.Camera.ViewController.FocusOn(obj2, Inputs.Game.AppendSelection, playSound: true, cancelOnArrival: false, obj2 is IFrameOfReference, setFrameOfRotation: false, zeroFRRotation: false, clearFrameOfReference: true, Sim.Camera.ViewController.FrameOfRotation != obj2);
			}
			else
			{
				Sim.Camera.ViewController.FocusOn(objs2, Inputs.Game.AppendSelection, playSound: true, clearFrameOfReference: true, clearFrameOfRotation: true);
			}
		}
		if (Inputs.CreativeMode.Delete.WasPressed && _selectedObjects.Count > 0)
		{
			DeleteSelectedObjects();
		}
	}

	/// <summary>
	/// Removes the selected object, but not before requesting confirmation from the player.
	/// </summary>
	private async void DeleteSelectedObjects()
	{
		bool flag = Inputs.General.SuppressConfirmation;
		bool flag2 = flag;
		if (!flag2)
		{
			flag2 = await TwoButtonDialog.Show(Strings.GetText("CreativeMode/ConfirmRemoveObject"), Strings.GetText("CreativeMode/RemoveObjectOkay")) == TwoButtonDialog.DialogResponse.Option1;
		}
		if (flag2)
		{
			Game.NetManager.EnqueueInput(new MPDeleteObjectsInput(_selectedObjects.Keys.OfType<SimObject>()));
		}
	}

	/// <summary>
	/// Deselects and objects that no longer exist.
	/// </summary>
	private void CullSelectedObjects()
	{
		using TempList<ISelectableSimObject> toRemove = TempList<ISelectableSimObject>.Alloc(_selectedObjects.Keys.Where((ISelectableSimObject selectableSimObject) => ((SimObject)selectableSimObject).Sim != Sim));
		foreach (ISelectableSimObject obj in toRemove)
		{
			_selectedObjects.Remove(obj);
		}
	}

	/// <summary>
	/// Updates the selected ships to match the selected objects.
	/// </summary>
	private void MirrorSelectedShips()
	{
		using TempList<ISelectableSimObject> toRemove = TempList<ISelectableSimObject>.Alloc(_selectedObjects.Keys.Where((ISelectableSimObject selectableSimObject) => selectableSimObject is Ship { IsSelectable: not false } ship2 && !ship2.IsSelected));
		foreach (ISelectableSimObject obj in toRemove)
		{
			_selectedObjects.Remove(obj);
		}
		foreach (Ship ship in Sim.PlayerInput.SelectedShips)
		{
			if (!_selectedObjects.ContainsKey(ship))
			{
				_selectedObjects.Add(ship, new SOSObjectWidgets(this, ship));
			}
		}
	}

	private RotRect GetWorldSelectionRect(in RotRect frRect)
	{
		Vector2 frameLoc = Sim.Camera.ViewController.FrameOfReference?.WorldLocation ?? Vector2.Zero;
		RotRect selectionRect = frRect.Regularize();
		Vector2 worldRectLoc = selectionRect.Location + frameLoc;
		Direction worldRectRot = selectionRect.Rotation;
		return new RotRect(in worldRectLoc, selectionRect.Size, worldRectRot);
	}

	/// <summary>
	/// Called when the frame of reference has changed.
	/// </summary>
	private void OnFrameOfReferenceChanged(object? sender, ValueChangedEventArgs<IFrameOfReference?> e)
	{
		RotRect? frSelectionRect = _frSelectionRect;
		if (frSelectionRect.HasValue)
		{
			RotRect rr = frSelectionRect.GetValueOrDefault();
			Vector2 oldFrameLoc = e.OldValue?.WorldLocation ?? Vector2.Zero;
			Vector2 newFrameLoc = e.NewValue?.WorldLocation ?? Vector2.Zero;
			rr.Location = rr.Corner1 + oldFrameLoc - newFrameLoc;
			_frSelectionRect = rr;
		}
	}
}
