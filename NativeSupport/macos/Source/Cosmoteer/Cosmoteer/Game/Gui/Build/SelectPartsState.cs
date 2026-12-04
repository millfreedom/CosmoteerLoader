using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Cosmoteer.Data;
using Cosmoteer.Game.Gui.Brushes;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Blueprints.Graphics;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.UI;
using Cosmoteer.Ships.Parts.Weapons;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Input;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Build;

/// <summary>
/// The state active when the select parts button is selected.
/// </summary>
internal class SelectPartsState : BaseBuildState, TileBrush.IBrushable, IBlueprintOverlaySettingsProvider
{
	private static readonly List<(PartInfo Part, PartMetadata Metadata)> s_copiedParts = new List<(PartInfo, PartMetadata)>();

	private static readonly List<DoorInfo> s_copiedDoors = new List<DoorInfo>();

	private static ShipRules? s_copiedShipRules;

	private readonly Func<bool> _clearOnEscape;

	private readonly HashSet<BlueprintPart> _selectedParts = new HashSet<BlueprintPart>();

	private RotRect? _frSelectionRect;

	private bool _canSelect = true;

	private readonly ImageButton _cancelBtn;

	private readonly ImageButton _copyBtn;

	private readonly ImageButton _cutBtn;

	private readonly ImageButton _deleteBtn;

	private readonly WeaponCoverageEditor _coverageEditor;

	private readonly ToggledImageButton _adjustWeaponCoverageBtn;

	private bool _adjustWeaponCoverageActive;

	private readonly ImageButton _pasteBtn;

	private readonly List<BasePartBuildToggleButton> _toggleButtons = new List<BasePartBuildToggleButton>();

	private readonly List<PartBuildColorPickerButton> _colorButtons = new List<PartBuildColorPickerButton>();

	private bool _updatingToggleButtons;

	private bool _updatingColorButtons;

	private readonly FillTileBrush _fillBrush = new FillTileBrush();

	private Ship? _lastShip;

	private BlueprintPart? _lastHoverPart;

	private readonly List<(List<IntVector2>, CappedLine)> _crewPaths = new List<(List<IntVector2>, CappedLine)>();

	private readonly StringBuilder _extraCursorText = new StringBuilder();

	private BatchedNineSliceRenderer<BlueprintPart>? _nineSliceOverlays;

	private BatchedNineSliceRenderer<BlueprintPart>? _mirroredNineSliceOverlays;

	private BatchedNineSliceRenderer<BlueprintPart>? _tentativeNineSliceOverlays;

	private BatchedNineSliceRenderer<BlueprintPart>? _tentativeMirroredNineSliceOverlays;

	private readonly MultiBlueprintOverlayRenderer _multiOverlayRenderer;

	private int _overlayRendererPartsHash;

	private readonly List<PartOverlayRenderData> _overlayRendererData = new List<PartOverlayRenderData>();

	private bool? p_canDeleteSelected;

	/// <summary>
	/// Gets or sets whether this selection state should be cleared when the escape key is pressed.
	/// </summary>
	public override bool ClearOnEscape => _clearOnEscape();

	/// <summary>
	/// Gets whether temporary erase-cursor mode should handle input and drawing.
	/// </summary>
	protected override bool EraseCursorMode
	{
		get
		{
			if (!_adjustWeaponCoverageActive)
			{
				return base.EraseCursorMode;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets or sets the selection state that has been "grabbed" by this SelectPartsState.
	/// </summary>
	public BaseBuildState? GrabbedState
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
	/// Gets whether any parts have been selected.
	/// </summary>
	public bool HasSelectedParts => _selectedParts.Count > 0;

	private bool CanDeleteSelected
	{
		get
		{
			bool valueOrDefault = p_canDeleteSelected == true;
			if (!p_canDeleteSelected.HasValue)
			{
				valueOrDefault = CanDeleteSelectedParts();
				p_canDeleteSelected = valueOrDefault;
				return valueOrDefault;
			}
			return valueOrDefault;
		}
	}

	bool IBlueprintOverlaySettingsProvider.IsValid => true;

	bool IBlueprintOverlaySettingsProvider.ShowBuffs => true;

	/// <summary>
	/// Creates a new SelectPartsState.
	/// </summary>
	public SelectPartsState(GameRoot game, GameGui gameGui, IBuildModeProvider buildModeProvider, Func<bool> clearOnEscape)
		: base(game, buildModeProvider)
	{
		SelectPartsState selectPartsState = this;
		if (gameGui == null)
		{
			throw new ArgumentNullException("gameGui");
		}
		if (clearOnEscape == null)
		{
			throw new ArgumentNullException("clearOnEscape");
		}
		_clearOnEscape = clearOnEscape;
		_cancelBtn = new ImageButton(Rules.CancelPastePartsSprite);
		_cancelBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
		_cancelBtn.Size = new Vector2(50f, 50f);
		_cancelBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/CancelPasteTip");
		_cancelBtn.Clicked += OnCancelClicked;
		_copyBtn = new ImageButton(Rules.CopyPartsSprite);
		_copyBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
		_copyBtn.Size = new Vector2(50f, 50f);
		_copyBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/CopyTip");
		_copyBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("BuildBox/NoPartsSelected");
		_copyBtn.Hotkey = Inputs.Design.CopySelected;
		_copyBtn.Clicked += OnCopyClicked;
		_cutBtn = new ImageButton(Rules.CutPartsSprite);
		_cutBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
		_cutBtn.Size = new Vector2(50f, 50f);
		_cutBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/CutTip");
		_cutBtn.Hotkey = Inputs.Design.CutSelected;
		_cutBtn.Clicked += OnCutClicked;
		_deleteBtn = new ImageButton(Rules.DeletePartsSprite);
		_deleteBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
		_deleteBtn.Size = new Vector2(50f, 50f);
		_deleteBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/DeleteTip");
		_deleteBtn.Hotkey = Inputs.Design.Delete;
		_deleteBtn.Clicked += OnDeleteClicked;
		_coverageEditor = new WeaponCoverageEditor(game, isBuildMode: true);
		_adjustWeaponCoverageBtn = new ToggledImageButton(gameGui.Rules.AdjustWeaponCoverage.CoverageIcon);
		_adjustWeaponCoverageBtn.Size = new Vector2(50f, 50f);
		_adjustWeaponCoverageBtn.ToolTips.TextProvider = Strings.KeyString("Hud/AdjustWeaponCoverageTip");
		_adjustWeaponCoverageBtn.InputStateController.Hotkey = Inputs.Game.AdjustWeaponCoverage;
		_adjustWeaponCoverageBtn.SelectionController.DeselectWhenDeactivated = true;
		_adjustWeaponCoverageBtn.SelectionController.EnableDeselect = true;
		_adjustWeaponCoverageBtn.ClickController.HotkeyMode = ClickMode.OnPress;
		_adjustWeaponCoverageBtn.Selected += delegate
		{
			selectPartsState._adjustWeaponCoverageActive = true;
			selectPartsState._frSelectionRect = null;
		};
		_adjustWeaponCoverageBtn.Deselected += delegate
		{
			selectPartsState._adjustWeaponCoverageActive = false;
			selectPartsState._frSelectionRect = null;
			selectPartsState._coverageEditor.Clear();
		};
		_adjustWeaponCoverageBtn.ConfigureAltClick(Inputs.General.UIAltClick, delegate
		{
			ContextMenu contextMenu = new ContextMenu();
			MenuItem menuItem = contextMenu.AddItem(Strings.KeyString("Hud/ResetCustomCoverages"), null, selectPartsState.OnResetCustomCoveragesClicked);
			menuItem.ToolTips.TextProvider = Strings.KeyString("Hud/ResetCustomCoveragesTip");
			menuItem.ToolTips.InputDisabledTextProvider = Strings.KeyString("Hud/NoCustomCoveragesToReset");
			menuItem.SelfInputActive = WeaponCoverageEditor.HasResettableCustomWeaponCoverage(selectPartsState.Game, selectPartsState.GetSelectedPhysicalParts(includeMirrored: true), isBuildMode: true);
			contextMenu.SelfActivated += delegate
			{
				selectPartsState._adjustWeaponCoverageBtn.ToolTips.SelfActive = false;
			};
			contextMenu.SelfDeactivated += delegate
			{
				selectPartsState._adjustWeaponCoverageBtn.ToolTips.SelfActive = true;
			};
			contextMenu.ShowNear(gameGui, selectPartsState._adjustWeaponCoverageBtn.ScreenRect, Corner.TopLeft, Corner.BottomLeft);
		}, WidgetRules.Instance.RightClickCursor);
		_pasteBtn = new ImageButton(Rules.PastePartsSprite);
		_pasteBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
		_pasteBtn.Size = new Vector2(50f, 50f);
		_pasteBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/PasteTip");
		_pasteBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("BuildBox/NoPartsCopied");
		_pasteBtn.Clicked += OnPasteClicked;
		PartToggleGuiRules[] partToggles = gameGui.Rules.PartToggles;
		foreach (PartToggleGuiRules toggle in partToggles)
		{
			if (toggle.ShowInEditor)
			{
				BasePartBuildToggleButton toggleBtn = BasePartBuildToggleButton.Create(gameGui, toggle);
				toggleBtn.ModeChanged += OnToggleBtnModeChanged;
				_toggleButtons.Add(toggleBtn);
			}
		}
		PartColorGuiRules[] partColors = gameGui.Rules.PartColors;
		foreach (PartColorGuiRules uiColor in partColors)
		{
			if (uiColor.ShowInEditor)
			{
				PartBuildColorPickerButton colorBtn = new PartBuildColorPickerButton(gameGui, uiColor);
				colorBtn.ColorChanged += OnColorBtnColorChanged;
				colorBtn.ColorChangeCommitted += OnColorBtnColorCommitted;
				_colorButtons.Add(colorBtn);
			}
		}
		_multiOverlayRenderer = BlueprintOverlayManager.CreateMultiRenderer(this);
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public override void OnDeselected()
	{
		_adjustWeaponCoverageBtn.IsSelected = false;
		GrabbedState = null;
		_selectedParts.Clear();
		_lastHoverPart = null;
		_frSelectionRect = null;
		p_canDeleteSelected = null;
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
		if (_adjustWeaponCoverageActive)
		{
			_adjustWeaponCoverageBtn.IsSelected = false;
			return true;
		}
		if (GrabbedState != null)
		{
			GrabbedState = null;
			_frSelectionRect = null;
			return true;
		}
		return false;
	}

	/// <summary>
	/// Called in place of Input() while input is disabled.
	/// </summary>
	public override void NoInput()
	{
		if (_adjustWeaponCoverageActive)
		{
			Ship ship = GetSelectedShip();
			if (ship != null)
			{
				bool wasDragging = _coverageEditor.IsDragging;
				UpdateAdjustWeaponCoverage(ship, WeaponCoverageEditor.InteractionMode.Disabled);
				if (wasDragging || _coverageEditor.IsDragging)
				{
					return;
				}
			}
		}
		HandleHotkeys();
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
		Ship ship = GetSelectedShip();
		CullSelectedParts();
		UpdateToggleButtons();
		btns.AddRange(_toggleButtons.Where((BasePartBuildToggleButton tb) => tb.SelfActive));
		UpdateColorButtons();
		btns.AddRange(_colorButtons.Where((PartBuildColorPickerButton cb) => cb.SelfActive));
		bool hasEditableWeaponCoverage = GetSelectedPhysicalParts().Any((Part part) => Weapon.GetAllOnPart(part).Any((Weapon weapon) => weapon.Rules.CanEditCustomCoverage));
		_adjustWeaponCoverageBtn.SelfActive = hasEditableWeaponCoverage;
		_adjustWeaponCoverageBtn.SelfInputActive = GetSelectedPhysicalParts().Any((Part part) => Weapon.GetAllOnPart(part).Any((Weapon weapon) => weapon.CanPlayerEditCustomCoverage(Game.LocalPlayerIndex, isBuildMode: true)));
		if (hasEditableWeaponCoverage)
		{
			btns.Add(_adjustWeaponCoverageBtn);
		}
		btns.Add(_copyBtn);
		btns.Add(_cutBtn);
		btns.Add(_deleteBtn);
		if (_selectedParts.Count > 0)
		{
			_copyBtn.SelfInputActive = true;
			bool canDelete = CanDeleteSelected;
			_deleteBtn.SelfInputActive = canDelete;
			_cutBtn.SelfInputActive = canDelete;
			if (!canDelete)
			{
				_deleteBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("BuildBox/CantRemoveSelected");
				_cutBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("BuildBox/CantRemoveSelected");
			}
		}
		else
		{
			_copyBtn.SelfInputActive = false;
			_deleteBtn.SelfInputActive = false;
			_cutBtn.SelfInputActive = false;
			_deleteBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("BuildBox/NoPartsSelected");
			_cutBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("BuildBox/NoPartsSelected");
		}
		btns.Add(_pasteBtn);
		_pasteBtn.SelfInputActive = ship.Rules == s_copiedShipRules && (s_copiedParts.Count > 0 || s_copiedDoors.Count > 0);
		_copyBtn.ImageSprite.Shader = (_copyBtn.SelfInputActive ? null : WidgetRules.Instance.DisabledIconShader);
		_cutBtn.ImageSprite.Shader = (_cutBtn.SelfInputActive ? null : WidgetRules.Instance.DisabledIconShader);
		_deleteBtn.ImageSprite.Shader = (_deleteBtn.SelfInputActive ? null : WidgetRules.Instance.DisabledIconShader);
		_pasteBtn.ImageSprite.Shader = (_pasteBtn.SelfInputActive ? null : WidgetRules.Instance.DisabledIconShader);
	}

	/// <summary>
	/// Selects all parts on the currently-selected ship.
	/// </summary>
	public void SelectAll()
	{
		Ship ship = GetSelectedShip();
		if (ship != null)
		{
			foreach (BlueprintPart part in ship.BlueprintParts)
			{
				_selectedParts.Add(part);
			}
		}
		GrabbedState = null;
		p_canDeleteSelected = null;
	}

	/// <summary>
	/// Copies the specified parts.
	/// </summary>
	public void CopyParts(HashSet<BlueprintPart> parts, ShipRules shipRules, bool crewAssignments = true, bool resourceAssignments = true)
	{
		if (parts == null)
		{
			throw new ArgumentNullException("parts");
		}
		if (shipRules == null)
		{
			throw new ArgumentNullException("shipRules");
		}
		s_copiedParts.Clear();
		s_copiedDoors.Clear();
		foreach (BlueprintPart part in parts)
		{
			if (part.Rules.ShipRules != shipRules)
			{
				throw new InvalidOperationException("Copying part with non-matching ship rules.");
			}
			s_copiedParts.Add((part, new PartMetadata(part.Ship, part, parts.Contains, IsEditingBlueprints, crewAssignments, resourceAssignments)));
			foreach (BlueprintDoor door in part.GetBlueprintDoors())
			{
				if (!s_copiedDoors.Contains(door))
				{
					s_copiedDoors.Add(door);
				}
			}
		}
		s_copiedShipRules = shipRules;
	}

	/// <summary>
	/// Saves the selected parts as a ship.
	/// </summary>
	public void SaveSelectedParts()
	{
		Ship ship = GetSelectedShip();
		if (ship == null)
		{
			return;
		}
		using Ship newShip = new Ship(ship.Rules, "", 0);
		foreach (BlueprintPart part in _selectedParts)
		{
			newShip.BlueprintParts.CreateBlueprintPart(part.Rules, part.Location, part.Rotation, part.FlipX);
			foreach (BlueprintDoor door in part.GetBlueprintDoors())
			{
				if (newShip.BlueprintDoors.CanAddDoorAt(door.Location))
				{
					newShip.BlueprintDoors.CreateBlueprintDoor(door.Rules, door.Location);
				}
			}
		}
		if (newShip.UpdateBlueprintValidity())
		{
			newShip.MatchPhysicalToBlueprints(adjustCrew: true);
		}
		newShip.ShowSaveDialog(renameShip: true);
	}

	/// <summary>
	/// Switches to paste mode, but only if there are parts copied.
	/// </summary>
	/// <returns>Whether we are now in paste mode.</returns>
	public bool SwitchToPasteMode(Vector2 mouseLocOffset = default(Vector2), bool playSound = true)
	{
		if (s_copiedParts.Count > 0 || s_copiedDoors.Count > 0)
		{
			_adjustWeaponCoverageBtn.IsSelected = false;
			GrabbedState = new PastePartsState(Game, _buildModeProvider, s_copiedShipRules, s_copiedParts, s_copiedDoors, mouseLocOffset);
			_selectedParts.Clear();
			_frSelectionRect = null;
			p_canDeleteSelected = null;
			if (playSound)
			{
				App.Audio.Play(Game.Gui.Rules.PasteSound, AudioGroups.Interface);
			}
			return true;
		}
		return false;
	}

	int IBlueprintOverlaySettingsProvider.GetToggleMode(Ship ship, PartInfo part, ID<PartToggleGuiRules> id)
	{
		return GetToggleMode(ship, part, id);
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
			_lastHoverPart = null;
			GrabbedState.DrawOverlay();
			return;
		}
		CullSelectedParts();
		Ship ship = GetSelectedShip();
		if (ship == null)
		{
			_lastHoverPart = null;
			return;
		}
		_overlayRendererData.Clear();
		int overlayPartsHash = 0;
		if (_selectedParts.Count > 0 && (!Inputs.Game.Selection || (bool)Inputs.Game.AppendSelection || Game.Gui.Reacted))
		{
			using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
			{
				foreach (BlueprintPart part in _selectedParts)
				{
					if (_nineSliceOverlays == null)
					{
						_nineSliceOverlays = new BatchedNineSliceRenderer<BlueprintPart>(Rules.SelectedPartNineSlice);
					}
					_nineSliceOverlays.QueueNineSlice(part, part.Rect);
					_AddOverlayPart(part);
					foreach (BlueprintPart mirrored in BaseBuildState.GetMirroredParts(part))
					{
						if (!_selectedParts.Contains(mirrored))
						{
							_AddOverlayPart(mirrored);
							if (_mirroredNineSliceOverlays == null)
							{
								_mirroredNineSliceOverlays = new BatchedNineSliceRenderer<BlueprintPart>(Rules.SelectedMirroredPartNineSlice);
							}
							_mirroredNineSliceOverlays.QueueNineSlice(mirrored, mirrored.Rect);
						}
					}
				}
			}
		}
		DrawAdjustWeaponCoverage();
		if (Game.Gui.Reacted)
		{
			using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
			{
				_nineSliceOverlays?.Draw(Sim);
				_mirroredNineSliceOverlays?.Draw(Sim);
				return;
			}
		}
		ShipCost totalCost = ShipCost.Alloc();
		TempHashSet<BlueprintPart> tentativeParts;
		BlueprintPart hoverPart;
		try
		{
			tentativeParts = _AddTentativePartOverlays(out hoverPart);
			try
			{
				if (overlayPartsHash != _overlayRendererPartsHash)
				{
					_overlayRendererPartsHash = overlayPartsHash;
					_multiOverlayRenderer.RefreshData(ship, _overlayRendererData, BlueprintOverlayFlags.NoPlacementInfo);
				}
				using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
				{
					if (!_adjustWeaponCoverageActive)
					{
						_multiOverlayRenderer.DrawEarly(ship);
						_multiOverlayRenderer.Draw(ship);
					}
					_DrawAllQueuedNineSlices();
					if (!_adjustWeaponCoverageActive)
					{
						_multiOverlayRenderer.DrawLate(ship);
					}
					_HandleHoverPartOverlays();
				}
				ref RotRect? frSelectionRect = ref _frSelectionRect;
				if (frSelectionRect.HasValue && frSelectionRect.GetValueOrDefault().Size.Length >= 0.01f)
				{
					RotRect worldSelectionRect = Sim.Camera.ViewController.TransformFrameShapeToWorld(_frSelectionRect.Value.Regularize());
					App.Graphics.SetToMaterial(Rules.PartSelectionFillSprite);
					App.Graphics.Draw<Quad>(new Quad(worldSelectionRect, Rules.PartSelectionFillSprite));
					App.Graphics.SetToMaterial(Rules.PartSelectionOutlineSprite);
					App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Edge1, Rules.PartSelectionOutlineSprite.VertexColor, Rules.PartSelectionOutlineSprite.UVRect.LeftEdge));
					App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Edge2, Rules.PartSelectionOutlineSprite.VertexColor, Rules.PartSelectionOutlineSprite.UVRect.TopEdge));
					App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Edge3, Rules.PartSelectionOutlineSprite.VertexColor, Rules.PartSelectionOutlineSprite.UVRect.RightEdge));
					App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Edge4, Rules.PartSelectionOutlineSprite.VertexColor, Rules.PartSelectionOutlineSprite.UVRect.BottomEdge));
				}
				else if (!_adjustWeaponCoverageActive || !_coverageEditor.IsOverHandle)
				{
					Part physicalPartUnderCursor = ship.Parts.GetPartUnderWorldPoint(Sim.WorldMouseLoc);
					if (physicalPartUnderCursor != null && physicalPartUnderCursor.Damage > 0)
					{
						Sim.Overlays.DrawStatusBarsFor(physicalPartUnderCursor, drawControlGroups: false, drawProgressBars: false);
					}
				}
				if (!totalCost.IsEmpty)
				{
					DrawCostTextUnderCursor(totalCost, ship, showInsufficientCredits: false, showInsufficientResources: false, (_extraCursorText.Length > 0) ? _extraCursorText.ToString() : null);
				}
			}
			finally
			{
				if (tentativeParts != null)
				{
					((IDisposable)tentativeParts).Dispose();
				}
			}
		}
		finally
		{
			if (totalCost != null)
			{
				((IDisposable)totalCost).Dispose();
			}
		}
		void _AddOverlayPart(BlueprintPart blueprintPart)
		{
			_overlayRendererData.Add(new PartOverlayRenderData(blueprintPart, blueprintPart));
			overlayPartsHash = HashCode.Combine(overlayPartsHash, blueprintPart);
		}
		TempHashSet<BlueprintPart>? _AddTentativePartOverlays(out BlueprintPart? hoveredPart)
		{
			hoveredPart = null;
			if (!_frSelectionRect.HasValue)
			{
				return null;
			}
			if (_adjustWeaponCoverageActive && _coverageEditor.IsOverHandle)
			{
				return null;
			}
			TempHashSet<BlueprintPart> parts = TempHashSet<BlueprintPart>.Alloc();
			GetPartsToSelect(ship, parts);
			foreach (BlueprintPart part2 in parts)
			{
				_AddOverlayPart(part2);
				if (_frSelectionRect.Value.Size.Length < 0.01f)
				{
					hoveredPart = part2;
				}
				if (_tentativeNineSliceOverlays == null)
				{
					_tentativeNineSliceOverlays = new BatchedNineSliceRenderer<BlueprintPart>(Rules.TentativeSelectedPartNineSlice);
				}
				_tentativeNineSliceOverlays.QueueNineSlice(part2, part2.Rect);
				foreach (BlueprintPart mirrored2 in BaseBuildState.GetMirroredParts(part2))
				{
					if (!parts.Contains(mirrored2))
					{
						_AddOverlayPart(mirrored2);
						if (_tentativeMirroredNineSliceOverlays == null)
						{
							_tentativeMirroredNineSliceOverlays = new BatchedNineSliceRenderer<BlueprintPart>(Rules.TentativeSelectedMirroredPartNineSlice);
						}
						_tentativeMirroredNineSliceOverlays.QueueNineSlice(mirrored2, mirrored2.Rect);
					}
				}
			}
			return parts;
		}
		void _DrawAllQueuedNineSlices()
		{
			_nineSliceOverlays?.Draw(Sim);
			_mirroredNineSliceOverlays?.Draw(Sim);
			_tentativeNineSliceOverlays?.Draw(Sim);
			_tentativeMirroredNineSliceOverlays?.Draw(Sim);
		}
		void _HandleHoverPartOverlays()
		{
			if (tentativeParts != null)
			{
				if (hoverPart == null)
				{
					_crewPaths.Clear();
					_extraCursorText.Clear();
					_lastHoverPart = null;
					if (tentativeParts.Count > 0)
					{
						AddValueForParts(ship, tentativeParts, totalCost);
					}
				}
				else
				{
					if (hoverPart != _lastHoverPart)
					{
						_crewPaths.Clear();
						_extraCursorText.Clear();
						GetCrewPathInfo(ship, hoverPart, _crewPaths, _extraCursorText, (PartInfo part2, ID<PartToggleGuiRules> id) => GetToggleMode(ship, part2, id));
					}
					DrawCrewPaths(_crewPaths);
					_lastHoverPart = hoverPart;
					if (_selectedParts.Contains(hoverPart))
					{
						AddValueForParts(ship, _selectedParts, totalCost, -1);
					}
					else if (tentativeParts.Count > 0)
					{
						AddValueForParts(ship, tentativeParts, totalCost);
					}
				}
			}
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
		CullSelectedParts();
		if (!_canSelect)
		{
			_canSelect = !Inputs.Game.Selection;
		}
		Ship ship = GetSelectedShip();
		if (ship == null)
		{
			return;
		}
		BlueprintPart partUnderCursor = ship.BlueprintParts.GetPartUnderWorldPoint(Sim.WorldMouseLoc);
		int num;
		if (!_adjustWeaponCoverageActive && partUnderCursor != null && !Inputs.Game.AppendSelection)
		{
			ref RotRect? frSelectionRect = ref _frSelectionRect;
			if (frSelectionRect.HasValue && frSelectionRect.GetValueOrDefault().Size.Length < 0.01f)
			{
				num = (_selectedParts.Contains(partUnderCursor) ? 1 : 0);
				goto IL_00b6;
			}
		}
		num = 0;
		goto IL_00b6;
		IL_00b6:
		bool useGrabMode = (byte)num != 0;
		if (useGrabMode)
		{
			Game.Cursor = Rules.GrabPartCursor;
		}
		else
		{
			Game.Cursor = Rules.SelectPartsCursor;
		}
		if (Settings.PartToolTips && partUnderCursor != null)
		{
			Game.Gui.SetGameObjectForToolTip(partUnderCursor);
		}
		if (_adjustWeaponCoverageActive)
		{
			bool wasDragging = _coverageEditor.IsDragging;
			WeaponCoverageEditor.InteractionMode interactionMode = ((!Game.Gui.Reacted) ? ((partUnderCursor != null) ? WeaponCoverageEditor.InteractionMode.PartObstructed : WeaponCoverageEditor.InteractionMode.Full) : WeaponCoverageEditor.InteractionMode.Disabled);
			UpdateAdjustWeaponCoverage(ship, interactionMode);
			if (wasDragging || _coverageEditor.IsDragging)
			{
				return;
			}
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
			TempHashSet<BlueprintPart> tentativeParts = TempHashSet<BlueprintPart>.Alloc();
			try
			{
				GetPartsToSelect(ship, tentativeParts);
				if (useGrabMode)
				{
					Vector2 shipMouseLoc = ship.TransformPointFromWorld(Sim.WorldMouseLoc);
					Vector2 mouseLocOffset = ((Rect)GetBounds()).Center - shipMouseLoc;
					CopySelectedParts();
					if ((bool)Inputs.Game.AppendSelection)
					{
						SwitchToPasteMode(mouseLocOffset, playSound: false);
						grabbed = true;
					}
					else if (DeleteSelectedParts())
					{
						SwitchToPasteMode(mouseLocOffset, playSound: false);
						grabbed = true;
					}
				}
				else
				{
					if ((bool)Inputs.Game.AppendSelection)
					{
						if (tentativeParts.All((BlueprintPart p) => _selectedParts.Contains(p)))
						{
							_selectedParts.RemoveAll((BlueprintPart p) => tentativeParts.Contains(p));
						}
						else
						{
							_selectedParts.AddRange(tentativeParts);
						}
					}
					else if (!_adjustWeaponCoverageActive || tentativeParts.Count > 0)
					{
						_selectedParts.Clear();
						_selectedParts.AddRange(tentativeParts);
					}
					p_canDeleteSelected = null;
				}
			}
			finally
			{
				if (tentativeParts != null)
				{
					((IDisposable)tentativeParts).Dispose();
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
		HandleHotkeys();
	}

	/// <summary>
	/// Updates active coverage editing and marks the design dirty after an effective submission.
	/// </summary>
	private void UpdateAdjustWeaponCoverage(Ship ship, WeaponCoverageEditor.InteractionMode interactionMode)
	{
		if (_coverageEditor.Update(GetSelectedPhysicalParts(), interactionMode, MirrorClass.Build))
		{
			ship.Metadata.HasUnsavedChanges = true;
		}
	}

	/// <summary>
	/// Draws active coverage and its cursor readout above the selected-part overlays.
	/// </summary>
	private void DrawAdjustWeaponCoverage()
	{
		if (_adjustWeaponCoverageActive)
		{
			_coverageEditor.Draw();
			if (_coverageEditor.ReadoutText != null)
			{
				BaseSelectionState.DrawTextUnderCursor(_coverageEditor.ReadoutText);
			}
		}
	}

	/// <summary>
	/// Gets the non-destroyed physical parts matching the current blueprint selection, optionally including build-mirrored parts.
	/// </summary>
	private IEnumerable<Part> GetSelectedPhysicalParts(bool includeMirrored = false)
	{
		foreach (BlueprintPart blueprintPart in _selectedParts)
		{
			Part physicalPart = blueprintPart.MatchingPhysicalPart;
			if (physicalPart == null || physicalPart.IsDestroyed)
			{
				continue;
			}
			yield return physicalPart;
			if (!includeMirrored)
			{
				continue;
			}
			foreach (Part mirroredPart in BaseBuildState.GetMirroredParts(physicalPart))
			{
				if (!mirroredPart.IsDestroyed)
				{
					yield return mirroredPart;
				}
			}
		}
	}

	/// <summary>
	/// Handles any hotkey presses.
	/// </summary>
	private void HandleHotkeys()
	{
		Ship ship = GetSelectedShip();
		if (ship == null || !Inputs.Design.DeleteDoors.WasPressed)
		{
			return;
		}
		using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(ship);
		foreach (BlueprintPart part in _selectedParts)
		{
			foreach (BlueprintDoor door in part.GetBlueprintDoors())
			{
				sui.RemoveBlueprintDoor(door, !IsEditingBlueprints);
			}
			foreach (BlueprintPart mirrored in BaseBuildState.GetMirroredParts(part))
			{
				if (_selectedParts.Contains(mirrored))
				{
					continue;
				}
				foreach (BlueprintDoor door2 in mirrored.GetBlueprintDoors())
				{
					sui.RemoveBlueprintDoor(door2, !IsEditingBlueprints);
				}
			}
		}
		TryApplyUpdate(sui, GetSelectedPartsCenter(ship));
	}

	/// <summary>
	/// Updates the part toggle buttons.
	/// </summary>
	private void UpdateToggleButtons()
	{
		_updatingToggleButtons = true;
		foreach (BasePartBuildToggleButton toggleBtn in _toggleButtons)
		{
			using TempHashSet<int> selectedModes = TempHashSet<int>.Alloc();
			using TempHashSet<int> availableModes = TempHashSet<int>.Alloc();
			using TempHashSet<int> selectedOrAvailableModes = TempHashSet<int>.Alloc();
			foreach (BlueprintPart part in _selectedParts)
			{
				if (part.Rules.UIToggleComponentsByID.TryGetValue(toggleBtn.Rules.ToggleID, out PartUIToggleRules toggleRules) && _IsVisible(part, toggleRules))
				{
					(PartSaveData, ID<PartToggleGuiRules>) key = (new PartSaveData(part), toggleBtn.Rules.ToggleID);
					int mode = part.Ship.Metadata.PartUIToggleStates.Get(key, IsEditingBlueprints) ?? toggleRules.Default;
					selectedModes.Add(mode);
					selectedOrAvailableModes.Add(mode);
					IEnumerable<int> availableChoices = toggleRules.AvailableChoices;
					IEnumerable<int> choices = (availableChoices ?? toggleBtn.Rules.Choices.Select((PartToggleChoice c) => c.ModeNum)).Where((int c) => !Game.Mode.IsToggleChoiceLocked(part.Rules, toggleRules.ToggleID, c, part.Ship));
					availableModes.AddRange(choices);
					selectedOrAvailableModes.AddRange(choices);
				}
			}
			if (selectedModes.Count > 0)
			{
				toggleBtn.SelfActive = true;
				toggleBtn.SetMultipleSelected(selectedModes);
				toggleBtn.SetAvailableChoices(availableModes);
			}
			else
			{
				toggleBtn.SelfActive = false;
			}
			toggleBtn.SelfInputActive = selectedOrAvailableModes.Count > 1;
		}
		_updatingToggleButtons = false;
		bool _IsVisible(BlueprintPart blueprintPart, PartUIToggleRules partUIToggleRules)
		{
			ID<PartComponentRules>? visibilityToggle = partUIToggleRules.VisibilityToggle;
			if (!visibilityToggle.HasValue)
			{
				return true;
			}
			ID<PartComponentRules> visibilityToggleID = visibilityToggle.GetValueOrDefault();
			if (!blueprintPart.Rules.ComponentsByID.TryGetValue(visibilityToggleID, out PartComponentRules baseRules) || !(baseRules is PartUIToggleRules visibilityToggle2))
			{
				return true;
			}
			(PartSaveData, ID<PartToggleGuiRules>) visibilityKey = (new PartSaveData(blueprintPart), visibilityToggle2.ToggleID);
			int mode2 = blueprintPart.Ship.Metadata.PartUIToggleStates.Get(visibilityKey, IsEditingBlueprints) ?? visibilityToggle2.Default;
			return visibilityToggle2.ToggledOnChoices?.Contains(mode2) ?? (mode2 != 0);
		}
	}

	/// <summary>
	/// Updates the part color buttons.
	/// </summary>
	private void UpdateColorButtons()
	{
		_updatingColorButtons = true;
		foreach (PartBuildColorPickerButton colorBtn in _colorButtons)
		{
			Color totalColor = Color.Zero;
			int totalColorCount = 0;
			foreach (BlueprintPart part in _selectedParts)
			{
				if (part.Rules.UIColorComponentsByID.TryGetValue(colorBtn.Rules.ColorID, out PartUIColorRules colorRules))
				{
					(PartSaveData, ID<PartColorGuiRules>) key = (new PartSaveData(part), colorBtn.Rules.ColorID);
					totalColor += part.Ship.Metadata.PartUIColorValues.Get(key, IsEditingBlueprints) ?? colorRules.Default;
					totalColorCount++;
				}
			}
			if (totalColorCount > 0)
			{
				colorBtn.Color = totalColor / (float)totalColorCount;
				colorBtn.SelfActive = true;
			}
			else
			{
				colorBtn.SelfActive = false;
			}
		}
		_updatingColorButtons = false;
	}

	/// <summary>
	/// Called when a part toggle button's mode has changed.
	/// </summary>
	private void OnToggleBtnModeChanged(object? sender, EventArgs e)
	{
		if (_updatingToggleButtons)
		{
			return;
		}
		Ship ship = GetSelectedShip();
		BasePartBuildToggleButton toggleBtn = (BasePartBuildToggleButton)sender;
		using TempList<BlueprintPart> parts = TempList<BlueprintPart>.Alloc();
		parts.AddRange(_selectedParts);
		if (ship != null && ship.Metadata.BuildMirrorEnabled)
		{
			foreach (BlueprintPart part in _selectedParts)
			{
				foreach (BlueprintPart mirrored in BaseBuildState.GetMirroredParts(part))
				{
					if (!_selectedParts.Contains(mirrored))
					{
						parts.Add(mirrored);
					}
				}
			}
		}
		foreach (BlueprintPart part2 in parts)
		{
			if (!part2.Rules.UIToggleComponentsByID.TryGetValue(toggleBtn.Rules.ToggleID, out PartUIToggleRules toggleRules) || (toggleRules.AvailableChoices != null && !toggleRules.AvailableChoices.Contains(toggleBtn.Mode)) || Game.Mode.IsToggleChoiceLocked(part2.Rules, toggleRules.ToggleID, toggleBtn.Mode, part2.Ship))
			{
				continue;
			}
			if (!IsEditingBlueprints)
			{
				Part p = part2.MatchingPhysicalPart;
				if (p != null)
				{
					PartUIToggle uiToggle = PartUIToggle.GetOnPart(p, toggleBtn.Rules.ToggleID);
					if (uiToggle != null)
					{
						MPSetUITogglesInput mpInput = new MPSetUITogglesInput(uiToggle, toggleBtn.Mode);
						mpInput.IsBuildMode = true;
						Game.NetManager.EnqueueInput(mpInput);
					}
					continue;
				}
			}
			MPSetUIToggleMetadataInput mpInput2 = new MPSetUIToggleMetadataInput(part: new PartSaveData(part2), ship: part2.Ship, toggleID: toggleBtn.Rules.ToggleID, mode: toggleBtn.Mode, blueprintMode: IsEditingBlueprints);
			Game.NetManager.EnqueueInput(mpInput2);
		}
	}

	/// <summary>
	/// Called when a part color button's color value has changed.
	/// </summary>
	private void OnColorBtnColorChanged(object? sender, EventArgs e)
	{
		OnColorBtnColorChanging((PartBuildColorPickerButton)sender, commit: false);
	}

	/// <summary>
	/// Called when a part color button's color value has been committed.
	/// </summary>
	private void OnColorBtnColorCommitted(object? sender, EventArgs e)
	{
		OnColorBtnColorChanging((PartBuildColorPickerButton)sender, commit: true);
	}

	/// <summary>
	/// Called when a part color button's color value is being changed and possibly committed.
	/// </summary>
	private void OnColorBtnColorChanging(PartBuildColorPickerButton colorBtn, bool commit)
	{
		if (_updatingColorButtons)
		{
			return;
		}
		Ship ship = GetSelectedShip();
		using TempList<BlueprintPart> parts = TempList<BlueprintPart>.Alloc();
		parts.AddRange(_selectedParts);
		if (ship != null && ship.Metadata.BuildMirrorEnabled)
		{
			foreach (BlueprintPart part in _selectedParts)
			{
				foreach (BlueprintPart mirrored in BaseBuildState.GetMirroredParts(part))
				{
					if (!_selectedParts.Contains(mirrored))
					{
						parts.Add(mirrored);
					}
				}
			}
		}
		foreach (BlueprintPart part2 in parts)
		{
			if (!part2.Rules.UIColorComponentsByID.ContainsKey(colorBtn.Rules.ColorID))
			{
				continue;
			}
			Part p = part2.MatchingPhysicalPart;
			if (p != null)
			{
				PartUIColor uiColor = PartUIColor.GetOnPart(p, colorBtn.Rules.ColorID);
				if (uiColor != null)
				{
					MPSetUIColorsInput mpInput = new MPSetUIColorsInput(uiColor, colorBtn.Color);
					mpInput.IsBuildMode = true;
					Game.NetManager.EnqueueInput(mpInput);
				}
			}
			else
			{
				MPSetUIColorMetadataInput mpInput2 = new MPSetUIColorMetadataInput(part: new PartSaveData(part2), ship: part2.Ship, colorID: colorBtn.Rules.ColorID, color: colorBtn.Color, blueprintMode: IsEditingBlueprints);
				Game.NetManager.EnqueueInput(mpInput2);
			}
		}
	}

	/// <summary>
	/// Fills the specified collection with the parts that should be selected.
	/// </summary>
	private void GetPartsToSelect(Ship ship, HashSet<BlueprintPart> parts)
	{
		RotRect worldSelectionRect = Sim.Camera.ViewController.TransformFrameShapeToWorld(_frSelectionRect.Value.Regularize());
		if (worldSelectionRect.Size.Length < 0.01f && (bool)Inputs.Design.ContiguousSelectionMode)
		{
			Vector2 shipMouseLoc = ship.TransformPointFromWorld(worldSelectionRect.Location);
			IntVector2 rootTile = BaseSelectionState.GetPartLoc(shipMouseLoc, IntVector2.One);
			using TempList<IntVector2> tiles = TempList<IntVector2>.Alloc();
			_fillBrush.GetTiles(rootTile, rootTile, tiles, ship, this);
			for (int i = 0; i < tiles.Count; i++)
			{
				BlueprintPart part = ship.BlueprintParts[tiles[i]];
				if (part != null)
				{
					parts.Add(part);
				}
			}
			return;
		}
		ship.BlueprintParts.FindIntersectsWithWorldShape(worldSelectionRect, parts);
		if (worldSelectionRect.Size.Length < 0.01f && Inputs.Game.SelectSameTypedParts.WasReleased && ((bool)Inputs.Game.AppendSelection || _adjustWeaponCoverageActive) && parts.Count == 1 && _selectedParts.Contains(parts.GetAnyItem()))
		{
			parts.AddRange(ship.BlueprintParts.GetPartsMatchingSelection(parts.First(), Inputs.Game.SelectSameTypedPartsIgnoreRotation.WasReleased, !_adjustWeaponCoverageActive));
		}
	}

	/// <summary>
	/// Deselects any parts that no longer exist on the selected ship.
	/// </summary>
	private void CullSelectedParts()
	{
		Ship ship = GetSelectedShip();
		int count = _selectedParts.Count;
		if (ship != null)
		{
			_selectedParts.RemoveWhere((BlueprintPart p) => p.Ship != ship);
		}
		else
		{
			_selectedParts.Clear();
		}
		if (_selectedParts.Count != count)
		{
			p_canDeleteSelected = null;
		}
	}

	/// <summary>
	/// Returns the total value of the specified parts and all adjacent doors.
	/// </summary>
	private void AddValueForParts(Ship ship, IEnumerable<BlueprintPart> parts, ShipCost totalCost, int factor = 1)
	{
		using TempHashSet<BlueprintDoor> doors = TempHashSet<BlueprintDoor>.Alloc();
		switch (Sim.Mode.GetConstructionMode(ship))
		{
		case ConstructionMode.InstantCredits:
		{
			foreach (BlueprintPart part2 in parts)
			{
				totalCost.Credits += part2.Rules.Cost * factor;
				foreach (BlueprintDoor door2 in part2.GetBlueprintDoors())
				{
					if (doors.Add(door2))
					{
						totalCost.Credits += door2.Rules.Cost * factor;
					}
				}
			}
			break;
		}
		case ConstructionMode.InstantResources:
		case ConstructionMode.CrewResources:
		{
			foreach (BlueprintPart part in parts)
			{
				(ID<ResourceRules>, int)[] resources = part.Rules.Resources;
				for (int i = 0; i < resources.Length; i++)
				{
					var (resourceType, amount) = resources[i];
					totalCost.Resources.AddCount(resourceType, amount * factor);
				}
				foreach (BlueprintDoor door in part.GetBlueprintDoors())
				{
					if (doors.Add(door))
					{
						(ID<ResourceRules>, int)[] resources2 = door.Rules.Resources;
						for (int j = 0; j < resources2.Length; j++)
						{
							var (resourceType2, amount2) = resources2[j];
							totalCost.Resources.AddCount(resourceType2, amount2 * factor);
						}
					}
				}
			}
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		case ConstructionMode.InstantFree:
			break;
		}
	}

	/// <summary>
	/// Returns whether the selected parts can currently be deleted.
	/// </summary>
	private bool CanDeleteSelectedParts()
	{
		Ship ship = GetSelectedShip();
		if (ship == null)
		{
			return false;
		}
		using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(ship);
		using TempList<BlueprintPart> partsToRemove = TempList<BlueprintPart>.Alloc();
		partsToRemove.AddRange(_selectedParts);
		if (ship.Metadata.BuildMirrorEnabled)
		{
			foreach (BlueprintPart part in _selectedParts)
			{
				foreach (BlueprintPart mirrored in BaseBuildState.GetMirroredParts(part))
				{
					if (!_selectedParts.Contains(mirrored))
					{
						partsToRemove.Add(mirrored);
					}
				}
			}
		}
		ship.BlueprintParts.PartsChanged -= OnShipBlueprintsChanged;
		bool result = sui.TryRemoveBlueprintParts(partsToRemove, !IsEditingBlueprints, out var _);
		ship.BlueprintParts.PartsChanged += OnShipBlueprintsChanged;
		return result;
	}

	/// <summary>
	/// Copies the selected parts to the clipboard.
	/// </summary>
	private void CopySelectedParts()
	{
		Ship ship = GetSelectedShip();
		if (ship != null)
		{
			CopyParts(_selectedParts, ship.Rules);
		}
	}

	/// <summary>
	/// Deletes the selected parts from the ship.
	/// </summary>
	private bool DeleteSelectedParts(bool playSound = true)
	{
		Ship ship = GetSelectedShip();
		if (ship == null)
		{
			return false;
		}
		_adjustWeaponCoverageBtn.IsSelected = false;
		using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(ship);
		using TempList<BlueprintPart> partsToRemove = TempList<BlueprintPart>.Alloc();
		partsToRemove.AddRange(_selectedParts);
		if (ship.Metadata.BuildMirrorEnabled)
		{
			foreach (BlueprintPart part in _selectedParts)
			{
				foreach (BlueprintPart mirrored in BaseBuildState.GetMirroredParts(part))
				{
					if (!_selectedParts.Contains(mirrored))
					{
						partsToRemove.Add(mirrored);
					}
				}
			}
		}
		if (sui.TryRemoveBlueprintParts(partsToRemove, !IsEditingBlueprints, out var _))
		{
			if (TryApplyUpdate(sui, GetSelectedPartsCenter(ship), null, playSound))
			{
				_selectedParts.Clear();
				p_canDeleteSelected = null;
				return true;
			}
			PlayErrorSound();
		}
		return false;
	}

	private Ship? GetSelectedShip()
	{
		Ship current = Sim.PlayerInput.GetSingleSelectedShip();
		if (current == _lastShip)
		{
			return current;
		}
		if (_lastShip != null)
		{
			_lastShip.BlueprintParts.PartsChanged -= OnShipBlueprintsChanged;
		}
		if (current != null)
		{
			current.BlueprintParts.PartsChanged += OnShipBlueprintsChanged;
		}
		_lastShip = current;
		return current;
	}

	private void OnShipBlueprintsChanged(object? sender, EventArgs e)
	{
		p_canDeleteSelected = null;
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
		CullSelectedParts();
		CopySelectedParts();
		_frSelectionRect = null;
		App.Audio.Play(Game.Gui.Rules.CopySound, AudioGroups.Interface);
	}

	/// <summary>
	/// Called when the player clicks the delete button.
	/// </summary>
	private void OnCutClicked(object? sender, EventArgs e)
	{
		CullSelectedParts();
		if (_selectedParts.Count > 0 && CanDeleteSelected)
		{
			CopySelectedParts();
			if (DeleteSelectedParts(playSound: false))
			{
				SwitchToPasteMode(default, playSound: false);
				App.Audio.Play(Game.Gui.Rules.CutSound, AudioGroups.Interface);
			}
		}
	}

	/// <summary>
	/// Called when the player clicks the delete button.
	/// </summary>
	private void OnDeleteClicked(object? sender, EventArgs e)
	{
		CullSelectedParts();
		if (_selectedParts.Count > 0 && CanDeleteSelected && DeleteSelectedParts(playSound: false))
		{
			_frSelectionRect = null;
			App.Audio.Play(Game.Gui.Rules.DeletePartInBinSound, AudioGroups.Interface);
		}
	}

	/// <summary>
	/// Resets custom weapon coverage for the selected physical parts.
	/// </summary>
	private void OnResetCustomCoveragesClicked(object? sender, EventArgs e)
	{
		Ship ship = GetSelectedShip();
		if (ship != null && WeaponCoverageEditor.TryResetCustomWeaponCoverages(Game, GetSelectedPhysicalParts(includeMirrored: true), isBuildMode: true))
		{
			ship.Metadata.HasUnsavedChanges = true;
		}
	}

	/// <summary>
	/// Called when the player clicks the paste button.
	/// </summary>
	private void OnPasteClicked(object? sender, EventArgs e)
	{
		SwitchToPasteMode();
	}

	/// <summary>
	/// Returns the center of the currently-selected parts.
	/// </summary>
	private Vector2 GetSelectedPartsCenter(Ship ship)
	{
		Rect? rect = null;
		foreach (BlueprintPart part in _selectedParts)
		{
			rect = (rect.HasValue ? new Rect?(Rect.BoundRects(rect.Value, (Rect)part.Rect)) : new Rect?(part.Rect));
		}
		return ship.TransformPointToWorld(rect?.Center ?? Vector2.Zero);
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
	private IntRect GetBounds()
	{
		IntRect? bounds = null;
		foreach (BlueprintPart selectedPart in _selectedParts)
		{
			IntRect partRect = ((PartInfo)selectedPart).Rect;
			bounds = (bounds.HasValue ? new IntRect?(IntRect.BoundRects(bounds.Value, in partRect)) : new IntRect?(partRect));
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
		return !ship.BlueprintParts.HasPartAt(tile);
	}

	/// <summary>
	/// Returns an object that can be used to represent the "type" of the specified tile.
	/// </summary>
	object? TileBrush.IBrushable.GetTileType(Ship ship, IntVector2 tile)
	{
		return ship.BlueprintParts[tile]?.Rules;
	}
}
