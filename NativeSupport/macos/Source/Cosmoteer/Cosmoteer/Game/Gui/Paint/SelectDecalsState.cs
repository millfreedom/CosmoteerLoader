using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Game.Gui.Brushes;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Paint;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Paint;

/// <summary>
/// The state active when the select decals button is selected.
/// </summary>
internal class SelectDecalsState : BaseDecalState, TileBrush.IBrushable
{
	private static readonly List<Decal> s_copiedDecals = new List<Decal>();

	private static ShipRules? s_copiedShipRules;

	private readonly Func<bool> _clearOnEscape;

	private readonly Func<Ship, Color> _getDecalColor;

	private readonly HashSet<Decal> _selectedDecals = new HashSet<Decal>();

	private RotRect? _frSelectionRect;

	private bool _canSelect = true;

	private readonly ImageButton _cancelBtn;

	private readonly ImageButton _copyBtn;

	private readonly ImageButton _cutBtn;

	private readonly ImageButton _deleteBtn;

	private readonly ImageButton _invertBtn;

	private readonly ImageButton _pasteBtn;

	private readonly FillTileBrush _fillBrush = new FillTileBrush();

	private BatchedNineSliceRenderer<Decal>? _nineSliceOverlays;

	private BatchedNineSliceRenderer<Decal>? _mirroredNineSliceOverlays;

	private BatchedNineSliceRenderer<Decal>? _tentativeNineSliceOverlays;

	private BatchedNineSliceRenderer<Decal>? _tentativeMirroredNineSliceOverlays;

	/// <summary>
	/// Gets or sets whether this selection state should be cleared when the escape key is pressed.
	/// </summary>
	public override bool ClearOnEscape => _clearOnEscape();

	/// <summary>
	/// Gets or sets the selection state that has been "grabbed" by this SelectDecalsState.
	/// </summary>
	public BaseDecalState? GrabbedState
	{
		get;
		private set
		{
			if (value != field)
			{
				if (field != null)
				{
					field.OnDeselected();
					field.Executed -= OnGrabStateExecuted;
				}
				field = value;
				if (field != null)
				{
					field.OnSelected();
					field.Executed += OnGrabStateExecuted;
				}
			}
		}
	}

	/// <summary>
	/// Creates a new SelectDecalsState.
	/// </summary>
	public SelectDecalsState(GameRoot game, IPaintModeProvider paintModeProvider, Func<int> getLayer, Func<bool> clearOnEscape, Func<Ship, Color> getDecalColor)
		: base(game, paintModeProvider, getLayer)
	{
		if (clearOnEscape == null)
		{
			throw new ArgumentNullException("clearOnEscape");
		}
		if (getDecalColor == null)
		{
			throw new ArgumentNullException("getDecalColor");
		}
		_clearOnEscape = clearOnEscape;
		_getDecalColor = getDecalColor;
		_cancelBtn = new ImageButton(Rules.CancelPasteDecalsSprite);
		_cancelBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
		_cancelBtn.Size = new Vector2(50f, 50f);
		_cancelBtn.ToolTips.TextProvider = Strings.KeyString("PaintBox/CancelPasteTip");
		_cancelBtn.Clicked += OnCancelClicked;
		_copyBtn = new ImageButton(Rules.CopyDecalsSprite);
		_copyBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
		_copyBtn.Size = new Vector2(50f, 50f);
		_copyBtn.ToolTips.TextProvider = Strings.KeyString("PaintBox/CopyTip");
		_copyBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("PaintBox/NoDecalsSelected");
		_copyBtn.Hotkey = Inputs.Design.CopySelected;
		_copyBtn.Clicked += OnCopyClicked;
		_cutBtn = new ImageButton(Rules.CutDecalsSprite);
		_cutBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
		_cutBtn.Size = new Vector2(50f, 50f);
		_cutBtn.ToolTips.TextProvider = Strings.KeyString("PaintBox/CutTip");
		_cutBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("PaintBox/NoDecalsSelected");
		_cutBtn.Hotkey = Inputs.Design.CutSelected;
		_cutBtn.Clicked += OnCutClicked;
		_deleteBtn = new ImageButton(Rules.DeleteDecalsSprite);
		_deleteBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
		_deleteBtn.Size = new Vector2(50f, 50f);
		_deleteBtn.ToolTips.TextProvider = Strings.KeyString("PaintBox/DeleteTip");
		_deleteBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("PaintBox/NoDecalsSelected");
		_deleteBtn.Hotkey = Inputs.Design.Delete;
		_deleteBtn.Clicked += OnDeleteClicked;
		_invertBtn = new ImageButton(Rules.InvertSprite);
		_invertBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
		_invertBtn.Size = new IntVector2(50, 50);
		_invertBtn.ToolTips.TextProvider = Strings.KeyString("PaintBox/InvertTip");
		_invertBtn.Hotkey = Inputs.Design.Invert;
		_invertBtn.Clicked += OnInvertClicked;
		_pasteBtn = new ImageButton(Rules.PasteDecalsSprite);
		_pasteBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
		_pasteBtn.Size = new Vector2(50f, 50f);
		_pasteBtn.ToolTips.TextProvider = Strings.KeyString("PaintBox/PasteTip");
		_pasteBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("PaintBox/NoDecalsCopied");
		_pasteBtn.Clicked += OnPasteClicked;
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public override void OnDeselected()
	{
		GrabbedState = null;
		_selectedDecals.Clear();
		_frSelectionRect = null;
		_nineSliceOverlays?.Dispose();
		_nineSliceOverlays = null;
		_mirroredNineSliceOverlays?.Dispose();
		_mirroredNineSliceOverlays = null;
		_tentativeNineSliceOverlays?.Dispose();
		_tentativeNineSliceOverlays = null;
		_tentativeMirroredNineSliceOverlays?.Dispose();
		_tentativeMirroredNineSliceOverlays = null;
	}

	/// <summary>
	/// Will be called when this selection state should be reset.
	/// </summary>
	/// <returns>
	/// True if there was anything to reset.
	/// </returns>
	public override bool TryReset()
	{
		if (GrabbedState != null)
		{
			GrabbedState = null;
			_frSelectionRect = null;
			return true;
		}
		return false;
	}

	/// <summary>
	/// Adds any context buttons to be shown when this state is selected to the specified list.
	/// </summary>
	public override void GetContextButtons(List<Widget> btns)
	{
		base.GetContextButtons(btns);
		if (GrabbedState != null)
		{
			btns.Add(_cancelBtn);
			GrabbedState.GetContextButtons(btns);
			return;
		}
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		CullSelectedDecals();
		btns.Add(_copyBtn);
		btns.Add(_cutBtn);
		btns.Add(_deleteBtn);
		btns.Add(_invertBtn);
		btns.Add(_pasteBtn);
		_copyBtn.SelfInputActive = _selectedDecals.Count > 0;
		_cutBtn.SelfInputActive = _selectedDecals.Count > 0;
		_deleteBtn.SelfInputActive = _selectedDecals.Count > 0;
		_invertBtn.SelfInputActive = _selectedDecals.Count > 0;
		_pasteBtn.SelfInputActive = ship.Rules == s_copiedShipRules && s_copiedDecals.Count > 0;
		_copyBtn.ImageSprite.Shader = (_copyBtn.SelfInputActive ? null : WidgetRules.Instance.DisabledIconShader);
		_cutBtn.ImageSprite.Shader = (_cutBtn.SelfInputActive ? null : WidgetRules.Instance.DisabledIconShader);
		_deleteBtn.ImageSprite.Shader = (_deleteBtn.SelfInputActive ? null : WidgetRules.Instance.DisabledIconShader);
		_invertBtn.ImageSprite.Shader = (_invertBtn.SelfInputActive ? null : WidgetRules.Instance.DisabledIconShader);
		_pasteBtn.ImageSprite.Shader = (_pasteBtn.SelfInputActive ? null : WidgetRules.Instance.DisabledIconShader);
	}

	/// <summary>
	/// Selects all decals of the current layer on the currently-selected ship.
	/// </summary>
	public void SelectAll()
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship != null)
		{
			foreach (Decal d in ship.DecalLayers[_getLayer()])
			{
				_selectedDecals.Add(d);
			}
		}
		GrabbedState = null;
	}

	/// <summary>
	/// Switches to paste mode, but only if there are decals copied.
	/// </summary>
	public bool SwitchToPasteMode(Vector2 mouseLocOffset = default(Vector2), bool playSound = true)
	{
		if (s_copiedDecals.Count > 0)
		{
			GrabbedState = new PasteDecalsState(Game, s_copiedShipRules, _paintModeProvider, _getDecalColor, _getLayer, s_copiedDecals, mouseLocOffset);
			_selectedDecals.Clear();
			_frSelectionRect = null;
			if (playSound)
			{
				App.Audio.Play(Game.Gui.Rules.PasteSound, AudioGroups.Interface);
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Draws the state immediately before the scene is drawn.
	/// </summary>
	protected override void DrawUnderlayImpl()
	{
		GrabbedState?.DrawUnderlay();
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	protected override void DrawOverlayImpl()
	{
		if (GrabbedState != null)
		{
			GrabbedState.DrawOverlay();
			return;
		}
		CullSelectedDecals();
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		if (_selectedDecals.Count > 0 && (!Inputs.Game.Selection || (bool)Inputs.Game.AppendSelection || Game.Gui.Reacted))
		{
			using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
			{
				foreach (Decal d in _selectedDecals)
				{
					if (_nineSliceOverlays == null)
					{
						_nineSliceOverlays = new BatchedNineSliceRenderer<Decal>(Rules.SelectedDecalNineSlice);
					}
					_nineSliceOverlays.QueueNineSlice(d, d.GetRect(ship.Rules));
					foreach (Decal mirrored in GetMirroredDecals(ship, d))
					{
						if (!_selectedDecals.Contains(mirrored))
						{
							if (_mirroredNineSliceOverlays == null)
							{
								_mirroredNineSliceOverlays = new BatchedNineSliceRenderer<Decal>(Rules.SelectedMirroredDecalNineSlice);
							}
							_mirroredNineSliceOverlays.QueueNineSlice(mirrored, mirrored.GetRect(ship.Rules));
						}
					}
				}
				_nineSliceOverlays?.Draw(Sim);
				_mirroredNineSliceOverlays?.Draw(Sim);
			}
		}
		if (Game.Gui.Reacted)
		{
			return;
		}
		if (_frSelectionRect.HasValue)
		{
			using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
			{
				using TempHashSet<Decal> tentativeDecals = TempHashSet<Decal>.Alloc();
				GetDecalsToSelect(ship, tentativeDecals);
				foreach (Decal d2 in tentativeDecals)
				{
					if (_tentativeNineSliceOverlays == null)
					{
						_tentativeNineSliceOverlays = new BatchedNineSliceRenderer<Decal>(Rules.TentativeSelectedDecalNineSlice);
					}
					_tentativeNineSliceOverlays.QueueNineSlice(d2, d2.GetRect(ship.Rules));
					foreach (Decal mirrored2 in GetMirroredDecals(ship, d2))
					{
						if (!tentativeDecals.Contains(mirrored2))
						{
							if (_tentativeMirroredNineSliceOverlays == null)
							{
								_tentativeMirroredNineSliceOverlays = new BatchedNineSliceRenderer<Decal>(Rules.TentativeSelectedMirroredDecalNineSlice);
							}
							_tentativeMirroredNineSliceOverlays.QueueNineSlice(mirrored2, mirrored2.GetRect(ship.Rules));
						}
					}
				}
				_tentativeNineSliceOverlays?.Draw(Sim);
				_tentativeMirroredNineSliceOverlays?.Draw(Sim);
			}
		}
		ref RotRect? frSelectionRect = ref _frSelectionRect;
		if (frSelectionRect.HasValue && frSelectionRect.GetValueOrDefault().Size.Length >= 0.01f)
		{
			RotRect worldSelectionRect = Sim.Camera.ViewController.TransformFrameShapeToWorld(_frSelectionRect.Value.Regularize());
			App.Graphics.SetToMaterial(Rules.DecalSelectionFillSprite);
			App.Graphics.Draw<Quad>(new Quad(worldSelectionRect, Rules.DecalSelectionFillSprite));
			App.Graphics.SetToMaterial(Rules.DecalSelectionOutlineSprite);
			App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Edge1, Rules.DecalSelectionOutlineSprite.VertexColor, Rules.DecalSelectionOutlineSprite.UVRect.LeftEdge));
			App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Edge2, Rules.DecalSelectionOutlineSprite.VertexColor, Rules.DecalSelectionOutlineSprite.UVRect.TopEdge));
			App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Edge3, Rules.DecalSelectionOutlineSprite.VertexColor, Rules.DecalSelectionOutlineSprite.UVRect.RightEdge));
			App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Edge4, Rules.DecalSelectionOutlineSprite.VertexColor, Rules.DecalSelectionOutlineSprite.UVRect.BottomEdge));
		}
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	protected override void InputImpl()
	{
		if (GrabbedState != null)
		{
			GrabbedState.Input();
			_canSelect = false;
			return;
		}
		CullSelectedDecals();
		if (!_canSelect)
		{
			_canSelect = !Inputs.Game.Selection;
		}
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		bool useGrabMode = false;
		ref RotRect? frSelectionRect = ref _frSelectionRect;
		if (frSelectionRect.HasValue && frSelectionRect.GetValueOrDefault().Size.Length < 0.01f)
		{
			Decal? decalUnderCursor = ship.DecalLayers[_getLayer()].GetDecalUnderWorldPoint(Sim.WorldMouseLoc);
			if (decalUnderCursor.HasValue && !Inputs.Game.AppendSelection && _selectedDecals.Contains(decalUnderCursor.Value))
			{
				useGrabMode = true;
			}
		}
		if (useGrabMode)
		{
			Game.Cursor = Rules.GrabDecalCursor;
		}
		else
		{
			Game.Cursor = Rules.SelectDecalsCursor;
		}
		if (_frSelectionRect.HasValue && (bool)Inputs.Game.Selection && !Inputs.Game.Selection.WasPressed)
		{
			RotRect r = _frSelectionRect.Value;
			r.Rotation = Sim.Camera.WorldRotation - (float)(Sim.Camera.ViewController.FrameOfReference?.Rotation ?? Direction.Zero);
			Vector2 rotatedMouseLoc = Sim.Camera.ViewController.FRMouseLoc.RotateAround(r.Location, 0f - (float)r.Rotation);
			r.Right = rotatedMouseLoc.X;
			r.Bottom = rotatedMouseLoc.Y;
			_frSelectionRect = r;
			return;
		}
		bool grabbed = false;
		if (Inputs.Game.Selection.WasReleased && _frSelectionRect.HasValue)
		{
			TempHashSet<Decal> tentativeDecals = TempHashSet<Decal>.Alloc();
			try
			{
				GetDecalsToSelect(ship, tentativeDecals);
				if (useGrabMode)
				{
					Vector2 shipMouseLoc = ship.TransformPointFromWorld(Sim.WorldMouseLoc);
					Vector2 mouseLocOffset = ((Rect)GetBounds(ship)).Center - shipMouseLoc;
					CopySelectedDecals();
					if (!Inputs.Game.AppendSelection)
					{
						DeleteSelectedDecals();
					}
					SwitchToPasteMode(mouseLocOffset);
					grabbed = true;
				}
				else if ((bool)Inputs.Game.AppendSelection)
				{
					if (tentativeDecals.All((Decal d) => _selectedDecals.Contains(d)))
					{
						_selectedDecals.RemoveAll((Decal d) => tentativeDecals.Contains(d));
					}
					else
					{
						_selectedDecals.AddRange(tentativeDecals);
					}
				}
				else
				{
					_selectedDecals.Clear();
					_selectedDecals.AddRange(tentativeDecals);
				}
			}
			finally
			{
				if (tentativeDecals != null)
				{
					((IDisposable)tentativeDecals).Dispose();
				}
			}
		}
		if (!Game.Gui.Reacted && _canSelect && !grabbed)
		{
			_frSelectionRect = new RotRect(Sim.Camera.ViewController.FRMouseLoc, in Vector2.Zero, Sim.Camera.ViewController.FRRotation);
		}
		else
		{
			_frSelectionRect = null;
		}
	}

	/// <summary>
	/// Fills the specified collection with the decals that should be selected.
	/// </summary>
	private void GetDecalsToSelect(Ship ship, HashSet<Decal> decals)
	{
		RotRect worldSelectionRect = Sim.Camera.ViewController.TransformFrameShapeToWorld(_frSelectionRect.Value.Regularize());
		DecalsManager layer = ship.DecalLayers[_getLayer()];
		if (worldSelectionRect.Size.Length < 0.01f && (bool)Inputs.Design.ContiguousSelectionMode)
		{
			Vector2 shipMouseLoc = ship.TransformPointFromWorld(worldSelectionRect.Location);
			IntVector2 rootTile = BaseSelectionState.GetPartLoc(shipMouseLoc, IntVector2.One);
			using TempList<IntVector2> tiles = TempList<IntVector2>.Alloc();
			_fillBrush.GetTiles(rootTile, rootTile, tiles, ship, this);
			for (int i = 0; i < tiles.Count; i++)
			{
				Decal? decal = layer[tiles[i]];
				if (decal.HasValue)
				{
					decals.Add(decal.Value);
				}
			}
			return;
		}
		layer.FindIntersectsWithWorldShape(worldSelectionRect, decals);
		if (worldSelectionRect.Size.Length < 0.01f && Inputs.Game.SelectSameTypedParts.WasReleased && (bool)Inputs.Game.AppendSelection && decals.Count >= 1 && _selectedDecals.Contains(decals.GetAnyItem()))
		{
			decals.AddRange(layer.GetDecalsMatchingSelection(decals.First(), Inputs.Game.SelectSameTypedPartsIgnoreRotation.WasReleased));
		}
	}

	/// <summary>
	/// Deselects any decals that no longer exist on the selected ship.
	/// </summary>
	private void CullSelectedDecals()
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship != null)
		{
			_selectedDecals.RemoveWhere((Decal d) => !ship.DecalLayers[_getLayer()].HasExactDecal(d));
		}
		else
		{
			_selectedDecals.Clear();
		}
	}

	/// <summary>
	/// Copies the selected decals to the clipboard.
	/// </summary>
	private void CopySelectedDecals()
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship != null)
		{
			s_copiedDecals.Clear();
			s_copiedDecals.AddRange(_selectedDecals);
			s_copiedShipRules = ship.Rules;
		}
	}

	/// <summary>
	/// Deletes the selected decals from the ship.
	/// </summary>
	private void DeleteSelectedDecals(bool playSound = true)
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		using PaintUpdateInfo pui = PaintUpdateInfo.Alloc(ship);
		foreach (Decal d in _selectedDecals)
		{
			int layer = _getLayer();
			pui.TryRemoveDecal(layer, d, allowUnrendered: true);
			foreach (Decal mirrored in GetMirroredDecals(pui.Ship, d))
			{
				if (!_selectedDecals.Contains(mirrored))
				{
					pui.TryRemoveDecal(layer, mirrored, allowUnrendered: true);
				}
			}
		}
		ApplyUpdate(pui, playSound);
		_selectedDecals.Clear();
	}

	/// <summary>
	/// Inverts the selected decals.
	/// </summary>
	private void InvertSelectedDecals()
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		using PaintUpdateInfo pui = PaintUpdateInfo.Alloc(ship);
		using TempHashSet<Decal> newSelectedDecals = TempHashSet<Decal>.Alloc();
		foreach (Decal d in _selectedDecals)
		{
			int layer = _getLayer();
			Decal inverted = d with
			{
				Invert = !d.Invert
			};
			pui.TryAddDecal(layer, inverted, allowOverwrite: true, allowUnrendered: true);
			newSelectedDecals.Add(inverted);
			foreach (Decal mirrored in GetMirroredDecals(pui.Ship, d))
			{
				if (!_selectedDecals.Contains(mirrored))
				{
					pui.TryAddDecal(layer, mirrored with
					{
						Invert = !mirrored.Invert
					}, allowOverwrite: true, allowUnrendered: true);
				}
			}
		}
		ApplyUpdate(pui);
		_selectedDecals.Clear();
		_selectedDecals.AddRange(newSelectedDecals);
	}

	/// <summary>
	/// Called when the player clicks to cancel paste mode.
	/// </summary>
	private void OnCancelClicked(object? sender, EventArgs e)
	{
		GrabbedState = null;
		_frSelectionRect = null;
	}

	/// <summary>
	/// Called when the player clicks the cut button.
	/// </summary>
	private void OnCopyClicked(object? sender, EventArgs e)
	{
		CullSelectedDecals();
		CopySelectedDecals();
		_frSelectionRect = null;
		App.Audio.Play(Game.Gui.Rules.CopySound, AudioGroups.Interface);
	}

	/// <summary>
	/// Called when the player clicks the delete button.
	/// </summary>
	private void OnCutClicked(object? sender, EventArgs e)
	{
		CullSelectedDecals();
		CopySelectedDecals();
		DeleteSelectedDecals(playSound: false);
		SwitchToPasteMode(default, playSound: false);
		App.Audio.Play(Game.Gui.Rules.CutSound, AudioGroups.Interface);
	}

	/// <summary>
	/// Called when the player clicks the delete button.
	/// </summary>
	private void OnDeleteClicked(object? sender, EventArgs e)
	{
		CullSelectedDecals();
		DeleteSelectedDecals(playSound: false);
		_frSelectionRect = null;
		App.Audio.Play(Game.Gui.Rules.DeletePartInBinSound, AudioGroups.Interface);
	}

	/// <summary>
	/// Called when the player clicks the invert button.
	/// </summary>
	private void OnInvertClicked(object? sender, EventArgs e)
	{
		CullSelectedDecals();
		InvertSelectedDecals();
	}

	/// <summary>
	/// Called when the player clicks the paste button.
	/// </summary>
	private void OnPasteClicked(object? sender, EventArgs e)
	{
		SwitchToPasteMode();
	}

	/// <summary>
	/// Called when the grab state has executed its action.
	/// </summary>
	private void OnGrabStateExecuted(object? sender, EventArgs e)
	{
		if (!Inputs.Game.AppendSelection)
		{
			GrabbedState = null;
		}
	}

	/// <summary>
	/// Returns the bounds around all the selected parts.
	/// </summary>
	private IntRect GetBounds(Ship ship)
	{
		IntRect? bounds = null;
		foreach (Decal selectedDecal in _selectedDecals)
		{
			IntRect decalRect = selectedDecal.GetRect(ship.Rules);
			bounds = (bounds.HasValue ? new IntRect?(IntRect.BoundRects(bounds.Value, in decalRect)) : new IntRect?(decalRect));
		}
		return bounds.Value;
	}

	/// <summary>
	/// Returns whether the specified tile is prohibited.
	/// </summary>
	/// <param name="inBounds">True if the tile is within the ship bounds, otherwise false.</param>
	bool TileBrush.IBrushable.IsProhibitedTile(Ship ship, IntVector2 tile, out bool inBounds)
	{
		inBounds = true;
		return !ship.DecalLayers[_getLayer()].HasDecalAt(tile);
	}

	/// <summary>
	/// Returns an object that can be used to represent the "type" of the specified tile.
	/// </summary>
	object? TileBrush.IBrushable.GetTileType(Ship ship, IntVector2 tile)
	{
		return ship.DecalLayers[_getLayer()][tile]?.ID;
	}
}
