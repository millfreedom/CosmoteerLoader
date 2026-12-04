using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using Cosmoteer.Data;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Blueprints.Graphics;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Ftl;
using Cosmoteer.Ships.Repairs;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Build;

/// <summary>
/// The base class for states that add parts to ships.
/// </summary>
internal abstract class BaseAddPartsState : BaseBuildState, IBlueprintOverlaySettingsProvider
{
	/// <summary>
	/// Stores buttons shared by all PartBrushState objects within a single game instance.
	/// </summary>
	protected class SharedContextButtons
	{
		public ImageButton RotateLeftBtn { get; }

		public ImageButton RotateRightBtn { get; }

		public ImageButton FlipXBtn { get; }

		public ImageButton FlipYBtn { get; }

		/// <summary>
		/// Gets the rules for this ship design state.
		/// </summary>
		public static BuildGuiRules Rules => GameApp.Rules.Game.GameGui.Build;

		public SharedContextButtons()
		{
			RotateLeftBtn = new ImageButton(Rules.RotateLeftSprite);
			RotateLeftBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
			RotateLeftBtn.Size = new IntVector2(50, 50);
			RotateLeftBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/RotateLeftTip");
			RotateLeftBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("BuildBox/CantRotateTip");
			RotateLeftBtn.Hotkey = Inputs.Design.RotateLeft;
			RotateRightBtn = new ImageButton(Rules.RotateRightSprite);
			RotateRightBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
			RotateRightBtn.Size = new IntVector2(50, 50);
			RotateRightBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/RotateRightTip");
			RotateRightBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("BuildBox/CantRotateTip");
			RotateRightBtn.Hotkey = Inputs.Design.RotateRight;
			FlipXBtn = new ImageButton(Rules.FlipHorizontalSprite);
			FlipXBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
			FlipXBtn.Size = new IntVector2(50, 50);
			FlipXBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/FlipXTip");
			FlipXBtn.Hotkey = Inputs.Design.FlipX;
			FlipYBtn = new ImageButton(Rules.FlipVerticalSprite);
			FlipYBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
			FlipYBtn.Size = new IntVector2(50, 50);
			FlipYBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/FlipYTip");
			FlipYBtn.Hotkey = Inputs.Design.FlipY;
		}
	}

	private static readonly ConditionalWeakTable<GameRoot, SharedContextButtons> s_sharedButtons = new ConditionalWeakTable<GameRoot, SharedContextButtons>();

	private TempHashSet<(PartInfo Part, PartMetadata? Metadata)>? _unmirroredParts;

	private TempHashSet<DoorInfo>? _unmirroredDoors;

	private TempDictionary<PartInfo, PartMetadata?>? _parts;

	private TempHashSet<DoorInfo>? _doors;

	private ShipUpdateInfo? _sui;

	private TempDictionary<IntVector2, PartInfo>? _suiPartsByCell;

	private TempList<IntRect>? _bounds;

	private Dictionary<PartInfo, List<(List<IntVector2>, CappedLine)>>? _crewPaths;

	private StringBuilder? _extraCursorText;

	private bool _valid;

	private InvalidReasons _invalidReasons;

	private bool _forceRefresh;

	private MirrorAxis _prevMirror;

	private bool _prevNoAutoDoors;

	private TempHashSet<IntRect>? _partsAddedThisClick;

	private TempList<PendingFtlDrive>? _pendingFtlDrives;

	protected bool _isPressed;

	private readonly MultiBlueprintOverlayRenderer _multiOverlayRenderer;

	/// <summary>
	/// Gets information for any FTL drives being added, or null if no FTL drive is being added.
	/// </summary>
	public override List<PendingFtlDrive>? PendingFtlDrives => _pendingFtlDrives;

	bool IBlueprintOverlaySettingsProvider.IsValid => _valid;

	bool IBlueprintOverlaySettingsProvider.ShowBuffs => ShowBuffs();

	/// <summary>
	/// Initializes a new BaseAddPartsState.
	/// </summary>
	protected BaseAddPartsState(GameRoot game, IBuildModeProvider buildModeProvider)
		: base(game, buildModeProvider)
	{
		_multiOverlayRenderer = BlueprintOverlayManager.CreateMultiRenderer(this);
	}

	/// <summary>
	/// Will be called when this selection state is selected.
	/// </summary>
	public sealed override void OnSelected()
	{
		_forceRefresh = true;
		OnSelected2();
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public sealed override void OnDeselected()
	{
		_unmirroredParts?.Dispose();
		_unmirroredParts = null;
		_unmirroredDoors?.Dispose();
		_unmirroredDoors = null;
		_parts?.Dispose();
		_parts = null;
		_doors?.Dispose();
		_doors = null;
		_sui?.Release();
		_sui = null;
		_suiPartsByCell?.Dispose();
		_suiPartsByCell = null;
		_bounds?.Dispose();
		_bounds = null;
		_partsAddedThisClick?.Dispose();
		_partsAddedThisClick = null;
		_pendingFtlDrives?.Dispose();
		_pendingFtlDrives = null;
		_isPressed = false;
		OnDeselected2();
	}

	/// <summary>
	/// Will be called when this selection state is selected.
	/// </summary>
	protected virtual void OnSelected2()
	{
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	protected virtual void OnDeselected2()
	{
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	protected override void DrawOverlayImpl()
	{
		if (!Refresh(out Ship ship, forceValidityRefresh: false, out string cursorText))
		{
			return;
		}
		using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
		{
			if (Game.Gui.Reacted && !Game.Gui.ShipGui.BuildToolbox.IsMouseOverContextButtons)
			{
				_multiOverlayRenderer.DrawLimited(ship);
				return;
			}
			foreach (PartInfo pi in _parts.Keys)
			{
				DrawProhibitedZones(pi.Rules, pi.Location, pi.Rotation, pi.FlipX);
			}
			_multiOverlayRenderer.DrawEarly(ship);
			foreach (PartInfo item in _sui.BlueprintPartsToAdd)
			{
				PartInfo pi2 = item;
				if (!_parts.ContainsKey(pi2))
				{
					float partDirection = (float)pi2.Rotation * ((float)Math.PI / 2f);
					pi2.Rules.DrawBlueprint(pi2.Location, partDirection, pi2.Rotation, pi2.FlipX, _valid, isAtCursor: true, (IntVector2 loc, PartRectType prt) => GetCurrentPartAtCell(ship, loc + pi2.Location, prt), (ID<PartToggleGuiRules> id) => GetToggleMode(ship, pi2, id), ship);
				}
			}
			if (Settings.ShowAutoRemovedParts)
			{
				foreach (PartInfo item2 in _sui.BlueprintPartsToRemove)
				{
					DrawRemovePartXRect(item2.Rect);
				}
				foreach (DoorInfo di in _sui.BlueprintDoorsToRemove)
				{
					Rect r = Rect.CenteredOn(di.Location.Center, di.Rules.GetDoorSize(di.Location.Orientation));
					DrawRemovePartXRect(r);
				}
			}
			foreach (PartInfo key in _parts.Keys)
			{
				PartInfo pi3 = key;
				float partDirection2 = (float)pi3.Rotation * ((float)Math.PI / 2f);
				pi3.Rules.DrawBlueprint(pi3.Location, partDirection2, pi3.Rotation, pi3.FlipX, _valid, isAtCursor: true, (IntVector2 loc, PartRectType prt) => GetCurrentPartAtCell(ship, loc + pi3.Location, prt), (ID<PartToggleGuiRules> id) => GetToggleMode(ship, pi3, id), ship);
			}
			_multiOverlayRenderer.Draw(ship);
			foreach (DoorInfo di2 in _doors)
			{
				di2.Rules.DrawBlueprint(di2.Location.Center, 0f, di2.Location.Orientation, Color.White, _valid);
			}
			if (_valid)
			{
				foreach (DoorInfo di3 in _sui.BlueprintDoorsToAdd)
				{
					if (!_doors.Contains(di3))
					{
						di3.Rules.DrawBlueprint(di3.Location.Center, 0f, di3.Location.Orientation, Color.White, valid: true);
					}
				}
			}
			if (ship.Rules.DefaultDoor != null && !SuppressExpensiveAlgorithms())
			{
				using TempHashSet<DoorLocation> doorsRendered = TempHashSet<DoorLocation>.Alloc();
				foreach (PartInfo pi4 in _parts.Keys)
				{
					if (!pi4.Rules.IsWalled)
					{
						continue;
					}
					foreach (DoorLocation doorLoc in from dl in _sui.GetHypotheticalBlueprintDoorLocations(pi4.Rules, pi4.Location, pi4.Rotation, pi4.FlipX, valid: true, autoOnly: false, !IsEditingBlueprints)
						where _sui.BlueprintDoorsToAdd.All((DoorInfo doorInfo) => doorInfo.Location != dl)
						select dl)
					{
						if (doorsRendered.Add(doorLoc))
						{
							Color color;
							if (_valid)
							{
								color = (ship.BlueprintDoors.HasDoorAt(doorLoc) ? Color.White : Rules.AutoDoorValidColor);
							}
							else
							{
								color = Rules.AutoDoorInvalidCursorColor;
							}
							ship.Rules.DefaultDoor.DrawBlueprint(doorLoc.Center, 0f, doorLoc.Orientation, color, valid: true);
						}
					}
					foreach (DoorLocation doorLoc2 in from dl in _sui.GetHypotheticalBlueprintDoorLocations(pi4.Rules, pi4.Location, pi4.Rotation, pi4.FlipX, valid: false, autoOnly: false, !IsEditingBlueprints)
						where _sui.BlueprintDoorsToAdd.All((DoorInfo doorInfo) => doorInfo.Location != dl)
						select dl)
					{
						if (doorsRendered.Add(doorLoc2))
						{
							Color color2 = (_valid ? Rules.AutoDoorInvalidColor : Rules.AutoDoorInvalidCursorColor);
							ship.Rules.DefaultDoor.DrawBlueprint(doorLoc2.Center, 0f, doorLoc2.Orientation, color2, valid: true);
						}
					}
				}
			}
			if (_valid && ShowCrewPaths() && _crewPaths != null)
			{
				foreach (List<(List<IntVector2>, CappedLine)> paths in _crewPaths.Values)
				{
					DrawCrewPaths(paths);
				}
			}
			_multiOverlayRenderer.DrawLate(ship);
			if (_valid)
			{
				using (GetCost(_sui))
				{
					DrawCostTextUnderCursor(_sui, cursorText);
					return;
				}
			}
			if (BaseSelectionState.TryGetInvalidReasonText(_invalidReasons, out string invalidReasonText))
			{
				if (!string.IsNullOrEmpty(cursorText))
				{
					invalidReasonText = invalidReasonText + "\n" + cursorText;
				}
				BaseSelectionState.DrawTextUnderCursor(invalidReasonText);
				return;
			}
			using ShipCost cost = GetCost(ship, _parts.Keys, _doors);
			DrawCostTextUnderCursor(cost, ship, cursorText);
		}
	}

	int IBlueprintOverlaySettingsProvider.GetToggleMode(Ship ship, PartInfo part, ID<PartToggleGuiRules> id)
	{
		return GetToggleMode(ship, part, id);
	}

	/// <summary>
	/// Returns the mode of a toggle for the specified part.
	/// </summary>
	private new int GetToggleMode(Ship ship, PartInfo part, ID<PartToggleGuiRules> id)
	{
		if (_parts.TryGetValue(part, out PartMetadata metadata))
		{
			if (metadata?.UIToggles != null && metadata.UIToggles.TryGetValue(id, out var mode))
			{
				return mode;
			}
			return part.Rules.UIToggleComponentsByID[id].Default;
		}
		return base.GetToggleMode(ship, part, id);
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	protected override void InputImpl()
	{
		TempHashSet<IntRect> partsAddedThisClick = _partsAddedThisClick;
		if (partsAddedThisClick != null && partsAddedThisClick.Count > 0 && !Inputs.Game.UseTool)
		{
			_partsAddedThisClick.Clear();
		}
		bool execOnRelease = ExecuteOnRelease();
		if (Inputs.Game.UseTool.WasPressed || (_isPressed && ((bool)Inputs.Game.UseTool || (execOnRelease && Inputs.Game.UseTool.WasReleased))))
		{
			if (!Refresh(out Ship ship, forceValidityRefresh: true, out string _))
			{
				return;
			}
			if ((!execOnRelease || Inputs.Game.UseTool.WasReleased) && (!ExecuteOnPressOnly() || Inputs.Game.UseTool.WasPressed))
			{
				if (_partsAddedThisClick == null)
				{
					_partsAddedThisClick = TempHashSet<IntRect>.Alloc();
				}
				if (_valid && (!PreventSameClickOverwrite() || !_partsAddedThisClick.Any((IntRect r) => _bounds.Any((IntRect ir) => r.IntersectsWith(in ir)))))
				{
					if (TryApplyUpdate(_sui, ship.TransformPointToWorld(((Rect)_bounds[0]).Center), GetPartMetadata()))
					{
						if (_partsAddedThisClick != null)
						{
							_partsAddedThisClick.AddRange(_bounds);
						}
						_forceRefresh = true;
					}
				}
				else if (_partsAddedThisClick.Count == 0)
				{
					PlayErrorSound();
					foreach (PartInfo pi in _parts.Keys)
					{
						FlashProhibitingParts(ship, pi);
					}
				}
			}
			_isPressed = Inputs.Game.UseTool;
		}
		else
		{
			_isPressed = false;
		}
	}

	/// <summary>
	/// Returns a dictionary containing the metadata for each relevant part, or null if there is no metadata for any parts.
	/// </summary>
	private Dictionary<PartSaveData, PartMetadata>? GetPartMetadata()
	{
		Dictionary<PartSaveData, PartMetadata> ret = null;
		foreach (var (part, metadata) in _parts)
		{
			if (metadata != null)
			{
				if (ret == null)
				{
					ret = new Dictionary<PartSaveData, PartMetadata>();
				}
				PartSaveData psd = new PartSaveData(part);
				ret.Add(psd, metadata);
			}
		}
		return ret;
	}

	/// <summary>
	/// Flashes any parts that are prohibiting the specified part from being added.
	/// </summary>
	private void FlashProhibitingParts(Ship ship, PartInfo pi)
	{
		IntRect physicalRect = pi.PhysicalRect;
		foreach (ID<ProhibitCategory> cat in pi.Rules.ProhibitedBy)
		{
			foreach (IntVector2 cell in physicalRect)
			{
				foreach (BlueprintPart prohibitingPart in ship.BlueprintParts.GetPartsCausingProhibition(cat, cell))
				{
					Game.Gui.FlashProhibitingPart(prohibitingPart, flashProhibitedZone: true, IsEditingBlueprints);
				}
			}
		}
		foreach (var prohibitedCell in pi.Rules.GetProhibitedCells(pi.Location, pi.Rotation, pi.FlipX))
		{
			ID<ProhibitCategory> cat2 = prohibitedCell.Category;
			IntVector2 cell2 = prohibitedCell.Cell;
			BlueprintPart existing = ship.BlueprintParts[cell2, PartRectType.Physical];
			if (existing != null && existing.Rules.ProhibitedBy.Contains(cat2))
			{
				Game.Gui.FlashProhibitingPart(existing, flashProhibitedZone: false, IsEditingBlueprints);
			}
		}
		foreach (IntVector2 cell3 in pi.Rules.GetRect(pi.Location, pi.Rotation))
		{
			BlueprintPart existing2 = ship.BlueprintParts[cell3];
			if (existing2 != null && (!Settings.BuildAllowOverwrite || !existing2.PhysicalRect.IntersectsWith(in physicalRect)))
			{
				Game.Gui.FlashProhibitingPart(existing2, !existing2.PhysicalRect.IntersectsWith(in physicalRect), IsEditingBlueprints);
			}
		}
	}

	/// <summary>
	/// Refreshes the state of this BaseAddPartsState.
	/// </summary>
	/// <param name="ship">The ship being edited.</param>
	/// <returns>Whether we can edit the outputted ship.</returns>
	[MemberNotNullWhen(true, "_unmirroredParts")]
	[MemberNotNullWhen(true, "_unmirroredDoors")]
	[MemberNotNullWhen(true, "_parts")]
	[MemberNotNullWhen(true, "_doors")]
	[MemberNotNullWhen(true, "_suiPartsByCell")]
	[MemberNotNullWhen(true, "_bounds")]
	[MemberNotNullWhen(true, "_sui")]
	private bool Refresh([MaybeNullWhen(false)] out Ship ship, bool forceValidityRefresh, out string? cursorText)
	{
		ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null || !CanEdit(ship))
		{
			cursorText = null;
			return false;
		}
		Vector2 shipMouseLoc = ship.TransformPointFromWorld(Sim.WorldMouseLoc);
		if (_unmirroredParts == null)
		{
			_unmirroredParts = TempHashSet<(PartInfo, PartMetadata)>.Alloc();
		}
		if (_unmirroredDoors == null)
		{
			_unmirroredDoors = TempHashSet<DoorInfo>.Alloc();
		}
		if (_parts == null)
		{
			_parts = TempDictionary<PartInfo, PartMetadata>.Alloc();
		}
		if (_doors == null)
		{
			_doors = TempHashSet<DoorInfo>.Alloc();
		}
		if (_suiPartsByCell == null)
		{
			_suiPartsByCell = TempDictionary<IntVector2, PartInfo>.Alloc();
		}
		if (_bounds == null)
		{
			_bounds = TempList<IntRect>.Alloc();
		}
		if (_sui == null || _sui.Ship != ship)
		{
			_sui?.Release();
			_sui = ShipUpdateInfo.Alloc(ship);
			_forceRefresh = true;
		}
		if (_forceRefresh)
		{
			_unmirroredParts.Clear();
			_unmirroredDoors.Clear();
		}
		bool updated = UpdateAddedParts(ship, shipMouseLoc, _unmirroredParts, _unmirroredDoors, _forceRefresh, out cursorText);
		MirrorAxis mirror = (ship.Metadata.BuildMirrorEnabled ? ship.Metadata.BuildMirrorAxis : ((MirrorAxis)0));
		if (((updated || _forceRefresh) | forceValidityRefresh) || mirror != _prevMirror || (bool)Inputs.Design.NoAutoDoors != _prevNoAutoDoors)
		{
			_sui.Clear();
			_parts.Clear();
			_doors.Clear();
			_bounds.Clear();
			IntRect unmirroredBounds = IntRect.Zero;
			foreach (var (pi, metadata) in _unmirroredParts)
			{
				_parts.Add(pi, metadata);
				IntRect r = pi.Rect;
				unmirroredBounds = ((!(unmirroredBounds == IntRect.Zero)) ? IntRect.BoundRects(in unmirroredBounds, in r) : r);
			}
			_bounds.Add(unmirroredBounds);
			_doors.AddRange(_unmirroredDoors);
			MirrorParts(ship, _unmirroredParts, _unmirroredDoors, unmirroredBounds, _parts, _doors, _bounds, mirror);
			using TempList<PartInfo> partsToAdd = TempList<PartInfo>.Alloc();
			using TempList<DoorInfo> doorsToAdd = TempList<DoorInfo>.Alloc();
			partsToAdd.AddRange(_parts.Keys);
			doorsToAdd.AddRange(_doors);
			bool autoDoors = Settings.BuildAutoDoors != (bool)Inputs.Design.NoAutoDoors && !SuppressExpensiveAlgorithms();
			_valid = _sui.TryAddBlueprintParts(partsToAdd, !IsEditingBlueprints, Settings.BuildAllowOverwrite || ForceAllowOverwrite(), autoDoors, Sim.Mode.AllowAddCrew(ship, automatic: true), out _invalidReasons, doorsToAdd);
			if (!IsEditingBlueprints)
			{
				using TempList<DestroyedPart> partsToRebuild = TempList<DestroyedPart>.Alloc();
				foreach (PartInfo pi2 in partsToAdd)
				{
					DestroyedPart dp = ship.DestroyedParts.GetExactPart(pi2.Rules, pi2.Location, pi2.Rotation, pi2.FlipX);
					if (dp != null)
					{
						partsToRebuild.Add(dp);
					}
				}
				bool tryAgain = true;
				InvalidReasons reasons;
				while (tryAgain && partsToRebuild.Count > 0)
				{
					tryAgain = false;
					for (int i = partsToRebuild.Count - 1; i >= 0; i--)
					{
						DestroyedPart dp2 = partsToRebuild[i];
						if (_sui.TryRebuildPart(dp2, Settings.RepairAutoDoors, Sim.Mode.AllowAddCrew(ship, automatic: true), out reasons))
						{
							tryAgain = true;
							partsToRebuild.RemoveAt(i);
						}
					}
				}
				foreach (DoorInfo di in doorsToAdd)
				{
					DestroyedDoor dd = ship.DestroyedDoors.GetExactDoor(di.Rules, di.Location);
					if (dd != null)
					{
						_sui.TryRebuildDoor(dd, out reasons);
					}
				}
			}
			_suiPartsByCell.Clear();
			ICollection<PartInfo> collection;
			if (!_valid)
			{
				ICollection<PartInfo> keys = _parts.Keys;
				collection = keys;
			}
			else
			{
				ICollection<PartInfo> keys = _sui.BlueprintPartsToAdd;
				collection = keys;
			}
			foreach (PartInfo pi3 in collection)
			{
				IntRect r2 = pi3.Rect;
				for (int x = r2.Left; x < r2.Right; x++)
				{
					for (int y = r2.Top; y < r2.Bottom; y++)
					{
						_suiPartsByCell.Add(new IntVector2(x, y), pi3);
					}
				}
			}
			_pendingFtlDrives?.Clear();
			if (!SuppressExpensiveAlgorithms())
			{
				foreach (PartInfo pi4 in _parts.Keys)
				{
					FtlDriveRules ftl = pi4.Rules.Components.OfType<FtlDriveRules>().FirstOrDefault();
					if (ftl != null)
					{
						if (_pendingFtlDrives == null)
						{
							_pendingFtlDrives = TempList<PendingFtlDrive>.Alloc();
						}
						PendingFtlDrive pfd = new PendingFtlDrive
						{
							Rules = ftl,
							Location = pi4.Rules.GetShipRelativePoint(ftl.GetTotalLocation(pi4.Rules), pi4.Location, pi4.Rotation, pi4.FlipX),
							PartRect = pi4.Rect
						};
						_pendingFtlDrives.Add(pfd);
					}
				}
			}
			if (_valid)
			{
				using TempDictionary<PartInfo, BlueprintPart> blueprintPartCache = TempDictionary<PartInfo, BlueprintPart>.Alloc();
				using TempDictionary<DoorInfo, BlueprintDoor> blueprintDoorCache = TempDictionary<DoorInfo, BlueprintDoor>.Alloc();
				using (ship.BlueprintParts.StartTempValidityCheckUpdate(GetToggleMode))
				{
					_sui.ApplyBlueprints(blueprintPartCache, blueprintDoorCache);
					using TempList<PartOverlayRenderData> overlayData = TempList<PartOverlayRenderData>.Alloc();
					foreach (PartInfo pi5 in _parts.Keys)
					{
						overlayData.Add(new PartOverlayRenderData(pi5, ship.BlueprintParts[pi5.Location]));
					}
					_multiOverlayRenderer.RefreshData(ship, overlayData);
					using ShipUpdateInfo rsui = _sui.Reverse();
					rsui.ApplyBlueprints(blueprintPartCache, blueprintDoorCache);
				}
			}
			else
			{
				using TempList<PartOverlayRenderData> overlayData2 = TempList<PartOverlayRenderData>.Alloc();
				foreach (PartInfo pi6 in _parts.Keys)
				{
					overlayData2.Add(new PartOverlayRenderData(pi6, null));
				}
				_multiOverlayRenderer.RefreshData(ship, overlayData2);
			}
			if ((_valid && ShowCrewPaths()) & autoDoors)
			{
				_crewPaths?.Clear();
				_extraCursorText?.Clear();
				foreach (PartInfo part in _parts.Keys)
				{
					if (_crewPaths == null)
					{
						_crewPaths = new Dictionary<PartInfo, List<(List<IntVector2>, CappedLine)>>();
					}
					List<(List<IntVector2>, CappedLine)> paths = new List<(List<IntVector2>, CappedLine)>();
					_crewPaths.Add(part, paths);
					if (_extraCursorText == null)
					{
						_extraCursorText = new StringBuilder();
					}
					Ship s = ship;
					GetCrewPathInfo(ship, part, paths, _extraCursorText, (PartInfo p, ID<PartToggleGuiRules> id) => GetToggleMode(s, p, id), _sui);
				}
			}
			else
			{
				_crewPaths?.Clear();
				_extraCursorText?.Clear();
			}
			_forceRefresh = false;
			_prevMirror = mirror;
			_prevNoAutoDoors = Inputs.Design.NoAutoDoors;
		}
		if (_valid && _extraCursorText != null)
		{
			cursorText += _extraCursorText;
		}
		return true;
	}

	/// <summary>
	/// Updates the specified collections of parts that should be added to the ship.
	/// </summary>
	/// <param name="ship">The ship being modified.</param>
	/// <param name="shipMouseLoc">The ship-relative location of the mouse cursor.</param>
	/// <param name="parts">The parts that should be added to the ship.</param>
	/// <param name="doors">The doors that should be added to the ship.</param>
	/// <param name="force">If true, the collections should be updated even if there is no known cause for them to be updated.</param>
	/// <param name="cursorText">Any additional text that should be displayed near the mouse cursor.</param>
	/// <returns>True if either of the collections were updated, otherwise false.</returns>
	protected abstract bool UpdateAddedParts(Ship ship, Vector2 shipMouseLoc, HashSet<(PartInfo Part, PartMetadata? Metadata)> parts, HashSet<DoorInfo> doors, bool force, out string? cursorText);

	/// <summary>
	/// Mirrors the specified parts and doors according to the specified mirror settings.
	/// </summary>
	private void MirrorParts(Ship ship, HashSet<(PartInfo Part, PartMetadata? Metadata)> unmirroredParts, HashSet<DoorInfo> unmirroredDoors, IntRect unmirroredBounds, Dictionary<PartInfo, PartMetadata?> mirroredParts, HashSet<DoorInfo> mirroredDoors, List<IntRect> bounds, MirrorAxis mirror)
	{
		using TempHashSet<IntVector2> usedTiles = TempHashSet<IntVector2>.Alloc();
		foreach (var unmirroredPart in unmirroredParts)
		{
			PartInfo part = unmirroredPart.Part;
			MarkTilesUsed(part, usedTiles);
		}
		if ((mirror & MirrorAxis.Vertical) != 0)
		{
			MirrorPartsX(unmirroredParts, unmirroredDoors, mirroredParts, mirroredDoors, ship, usedTiles);
			IntRect mirroredBoundsX = MirrorBoundsX(unmirroredBounds, ship);
			bounds.Add(mirroredBoundsX);
		}
		if ((mirror & MirrorAxis.Horizontal) != 0)
		{
			MirrorPartsY(unmirroredParts, unmirroredDoors, mirroredParts, mirroredDoors, ship, usedTiles);
			IntRect mirroredBoundsY = MirrorBoundsY(unmirroredBounds, ship);
			bounds.Add(mirroredBoundsY);
		}
		if ((mirror & MirrorAxis.DiagonalNESW) != 0)
		{
			MirrorPartsNESW(unmirroredParts, unmirroredDoors, mirroredParts, mirroredDoors, ship, usedTiles);
			IntRect mirroredBoundsNESW = MirrorBoundsNESW(unmirroredBounds, ship);
			bounds.Add(mirroredBoundsNESW);
		}
		if ((mirror & MirrorAxis.DiagonalNWSE) != 0)
		{
			MirrorPartsNWSE(unmirroredParts, unmirroredDoors, mirroredParts, mirroredDoors, ship, usedTiles);
			IntRect mirroredBoundsNWSE = MirrorBoundsNWSE(unmirroredBounds, ship);
			bounds.Add(mirroredBoundsNWSE);
		}
	}

	/// <summary>
	/// Mirrors the specified bounds to the other side of the ship's vertical centerline.
	/// </summary>
	private static IntRect MirrorBoundsX(IntRect unmirroredBounds, Ship ship)
	{
		Range<int> shipBounds = ship.Metadata.GetBuildCenterlineX();
		return Ship.MirrorRectX(unmirroredBounds, shipBounds);
	}

	/// <summary>
	/// Mirrors the specified bounds to the other side of the ship's horizontal centerline.
	/// </summary>
	private static IntRect MirrorBoundsY(IntRect unmirroredBounds, Ship ship)
	{
		Range<int> shipBounds = ship.Metadata.GetBuildCenterlineY();
		return Ship.MirrorRectY(unmirroredBounds, shipBounds);
	}

	/// <summary>
	/// Mirrors the specified bounds to the other side of the ship's diagonal NE/SW centerline.
	/// </summary>
	private static IntRect MirrorBoundsNESW(IntRect unmirroredBounds, Ship ship)
	{
		Range<int> shipBounds = ship.Metadata.GetBuildCenterlineNESW();
		return Ship.MirrorRectNESW(unmirroredBounds, shipBounds);
	}

	/// <summary>
	/// Mirrors the specified bounds to the other side of the ship's diagonal NW/SE centerline.
	/// </summary>
	private static IntRect MirrorBoundsNWSE(IntRect unmirroredBounds, Ship ship)
	{
		Range<int> shipBounds = ship.Metadata.GetBuildCenterlineNWSE();
		return Ship.MirrorRectNWSE(unmirroredBounds, shipBounds);
	}

	/// <summary>
	/// Mirrors the specified parts to the other side of the ship's vertical centerline.
	/// </summary>
	private void MirrorPartsX(HashSet<(PartInfo Part, PartMetadata? Metadata)> unmirroredParts, HashSet<DoorInfo> unmirroredDoors, Dictionary<PartInfo, PartMetadata?> mirroredParts, HashSet<DoorInfo> mirroredDoors, Ship ship, HashSet<IntVector2> usedTiles)
	{
		Range<int> centerline = ship.Metadata.GetBuildCenterlineX();
		if (!AllowOverlappingMirrors())
		{
			foreach (var unmirroredPart in unmirroredParts)
			{
				PartInfo pi = unmirroredPart.Part;
				PartInfo mirrored = pi.MirrorX(centerline);
				if (CheckTilesUsed(mirrored, usedTiles))
				{
					return;
				}
			}
		}
		using TempList<(PartInfo, PartMetadata)> partsToMirror = TempList<(PartInfo, PartMetadata)>.Alloc();
		partsToMirror.AddRange(unmirroredParts);
		partsToMirror.AddRange(mirroredParts.Select((KeyValuePair<PartInfo, PartMetadata> kvp) => (Key: kvp.Key, Value: kvp.Value)));
		foreach (var item in partsToMirror)
		{
			PartInfo pi2 = item.Item1;
			PartMetadata metadata = item.Item2;
			PartInfo mirrored2 = pi2.MirrorX(centerline);
			if (CheckAndMarkTileUsed(mirrored2, usedTiles))
			{
				PartMetadata mirroredMetadata = metadata?.Clone();
				mirroredMetadata?.FlipX(pi2, mirrored2, ship.Rules, centerline);
				mirroredParts.Add(mirrored2, mirroredMetadata);
			}
		}
		using TempList<DoorInfo> doorsToMirror = TempList<DoorInfo>.Alloc();
		doorsToMirror.AddRange(unmirroredDoors);
		doorsToMirror.AddRange(mirroredDoors);
		foreach (DoorInfo item2 in doorsToMirror)
		{
			mirroredDoors.Add(item2.MirrorX(centerline));
		}
	}

	/// <summary>
	/// Mirrors the specified parts to the other side of the ship's horizontal centerline.
	/// </summary>
	private void MirrorPartsY(HashSet<(PartInfo Part, PartMetadata? Metadata)> unmirroredParts, HashSet<DoorInfo> unmirroredDoors, Dictionary<PartInfo, PartMetadata?> mirroredParts, HashSet<DoorInfo> mirroredDoors, Ship ship, HashSet<IntVector2> usedTiles)
	{
		Range<int> centerline = ship.Metadata.GetBuildCenterlineY();
		if (!AllowOverlappingMirrors())
		{
			foreach (var unmirroredPart in unmirroredParts)
			{
				PartInfo pi = unmirroredPart.Part;
				PartInfo mirrored = pi.MirrorY(centerline);
				if (CheckTilesUsed(mirrored, usedTiles))
				{
					return;
				}
			}
		}
		using TempList<(PartInfo, PartMetadata)> partsToMirror = TempList<(PartInfo, PartMetadata)>.Alloc();
		partsToMirror.AddRange(unmirroredParts);
		partsToMirror.AddRange(mirroredParts.Select((KeyValuePair<PartInfo, PartMetadata> kvp) => (Key: kvp.Key, Value: kvp.Value)));
		foreach (var item in partsToMirror)
		{
			PartInfo pi2 = item.Item1;
			PartMetadata metadata = item.Item2;
			PartInfo mirrored2 = pi2.MirrorY(centerline);
			if (CheckAndMarkTileUsed(mirrored2, usedTiles))
			{
				PartMetadata mirroredMetadata = metadata?.Clone();
				mirroredMetadata?.FlipY(pi2, mirrored2, ship.Rules, centerline);
				mirroredParts.Add(mirrored2, mirroredMetadata);
			}
		}
		using TempList<DoorInfo> doorsToMirror = TempList<DoorInfo>.Alloc();
		doorsToMirror.AddRange(unmirroredDoors);
		doorsToMirror.AddRange(mirroredDoors);
		foreach (DoorInfo item2 in doorsToMirror)
		{
			mirroredDoors.Add(item2.MirrorY(centerline));
		}
	}

	/// <summary>
	/// Mirrors the specified parts to the other side of the ship's diagonal NE/SW centerline.
	/// </summary>
	private void MirrorPartsNESW(HashSet<(PartInfo Part, PartMetadata? Metadata)> unmirroredParts, HashSet<DoorInfo> unmirroredDoors, Dictionary<PartInfo, PartMetadata?> mirroredParts, HashSet<DoorInfo> mirroredDoors, Ship ship, HashSet<IntVector2> usedTiles)
	{
		Range<int> centerline = ship.Metadata.GetBuildCenterlineNESW();
		if (!AllowOverlappingMirrors())
		{
			foreach (var unmirroredPart in unmirroredParts)
			{
				PartInfo pi = unmirroredPart.Part;
				PartInfo mirrored = pi.MirrorNESW(centerline);
				if (CheckTilesUsed(mirrored, usedTiles))
				{
					return;
				}
			}
		}
		using TempList<(PartInfo, PartMetadata)> partsToMirror = TempList<(PartInfo, PartMetadata)>.Alloc();
		partsToMirror.AddRange(unmirroredParts);
		partsToMirror.AddRange(mirroredParts.Select((KeyValuePair<PartInfo, PartMetadata> kvp) => (Key: kvp.Key, Value: kvp.Value)));
		foreach (var item in partsToMirror)
		{
			PartInfo pi2 = item.Item1;
			PartMetadata metadata = item.Item2;
			PartInfo mirrored2 = pi2.MirrorNESW(centerline);
			if (CheckAndMarkTileUsed(mirrored2, usedTiles))
			{
				PartMetadata mirroredMetadata = metadata?.Clone();
				mirroredMetadata?.FlipNESW(pi2, mirrored2, ship.Rules, centerline);
				mirroredParts.Add(mirrored2, mirroredMetadata);
			}
		}
		using TempList<DoorInfo> doorsToMirror = TempList<DoorInfo>.Alloc();
		doorsToMirror.AddRange(unmirroredDoors);
		doorsToMirror.AddRange(mirroredDoors);
		foreach (DoorInfo item2 in doorsToMirror)
		{
			mirroredDoors.Add(item2.MirrorNESW(centerline));
		}
	}

	/// <summary>
	/// Mirrors the specified parts to the other side of the ship's diagonal NW/SE centerline.
	/// </summary>
	private void MirrorPartsNWSE(HashSet<(PartInfo Part, PartMetadata? Metadata)> unmirroredParts, HashSet<DoorInfo> unmirroredDoors, Dictionary<PartInfo, PartMetadata?> mirroredParts, HashSet<DoorInfo> mirroredDoors, Ship ship, HashSet<IntVector2> usedTiles)
	{
		Range<int> centerline = ship.Metadata.GetBuildCenterlineNWSE();
		if (!AllowOverlappingMirrors())
		{
			foreach (var unmirroredPart in unmirroredParts)
			{
				PartInfo pi = unmirroredPart.Part;
				PartInfo mirrored = pi.MirrorNWSE(centerline);
				if (CheckTilesUsed(mirrored, usedTiles))
				{
					return;
				}
			}
		}
		using TempList<(PartInfo, PartMetadata)> partsToMirror = TempList<(PartInfo, PartMetadata)>.Alloc();
		partsToMirror.AddRange(unmirroredParts);
		partsToMirror.AddRange(mirroredParts.Select((KeyValuePair<PartInfo, PartMetadata> kvp) => (Key: kvp.Key, Value: kvp.Value)));
		foreach (var item in partsToMirror)
		{
			PartInfo pi2 = item.Item1;
			PartMetadata metadata = item.Item2;
			PartInfo mirrored2 = pi2.MirrorNWSE(centerline);
			if (CheckAndMarkTileUsed(mirrored2, usedTiles))
			{
				PartMetadata mirroredMetadata = metadata?.Clone();
				mirroredMetadata?.FlipNWSE(pi2, mirrored2, ship.Rules, centerline);
				mirroredParts.Add(mirrored2, mirroredMetadata);
			}
		}
		using TempList<DoorInfo> doorsToMirror = TempList<DoorInfo>.Alloc();
		doorsToMirror.AddRange(unmirroredDoors);
		doorsToMirror.AddRange(mirroredDoors);
		foreach (DoorInfo item2 in doorsToMirror)
		{
			mirroredDoors.Add(item2.MirrorNWSE(centerline));
		}
	}

	/// <summary>
	/// Returns whether the specified part's tiles are being used by other parts.
	/// </summary>
	private static bool CheckTilesUsed(PartInfo part, HashSet<IntVector2> tiles)
	{
		IntRect rect = part.Rect;
		for (int y = rect.Top; y < rect.Bottom; y++)
		{
			for (int x = rect.Left; x < rect.Right; x++)
			{
				if (tiles.Contains(new IntVector2(x, y)))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Marks all of the specified part's tiles as being used.
	/// </summary>
	/// <returns>Whether all of the decal's tiles are not already being used.</returns>
	private static void MarkTilesUsed(PartInfo part, HashSet<IntVector2> tiles)
	{
		IntRect rect = part.Rect;
		for (int y = rect.Top; y < rect.Bottom; y++)
		{
			for (int x = rect.Left; x < rect.Right; x++)
			{
				tiles.Add(new IntVector2(x, y));
			}
		}
	}

	/// <summary>
	/// Checks to make sure the specified part's tiles aren't being used, and if they are not, marks them as being used.
	/// </summary>
	/// <returns>Whether all of the decal's tiles are not already being used.</returns>
	private static bool CheckAndMarkTileUsed(PartInfo part, HashSet<IntVector2> tiles)
	{
		if (CheckTilesUsed(part, tiles))
		{
			return false;
		}
		MarkTilesUsed(part, tiles);
		return true;
	}

	/// <summary>
	/// Returns the part that will be at the specified cell after it is added to the ship.
	/// </summary>
	private PartInfo? GetCurrentPartAtCell(Ship ship, IntVector2 cell, PartRectType rectToCheck)
	{
		BlueprintPart existingPart = ship.BlueprintParts[cell, rectToCheck];
		if (existingPart != null)
		{
			PartInfo pi = existingPart;
			if (!_sui.BlueprintPartsToRemove.Contains(pi))
			{
				return pi;
			}
		}
		if (_suiPartsByCell.TryGetValue(cell, out var ret))
		{
			switch (rectToCheck)
			{
			case PartRectType.Normal:
				if (ret.Rect.Contains(in cell))
				{
					return ret;
				}
				break;
			case PartRectType.Physical:
				if (ret.PhysicalRect.Contains(in cell))
				{
					return ret;
				}
				break;
			default:
				throw new ArgumentOutOfRangeException("rectToCheck", rectToCheck, null);
			}
		}
		return null;
	}

	/// <summary>
	/// Returns whether this state can edit the specified ship.
	/// </summary>
	protected virtual bool CanEdit(Ship ship)
	{
		return true;
	}

	/// <summary>
	/// Returns whether overwrite mode should be forced to on even if disabled in the settings.
	/// </summary>
	protected virtual bool ForceAllowOverwrite()
	{
		return false;
	}

	/// <summary>
	/// Returns whether algorithms that are expensive to run on large numbers of parts should be suppressed.
	/// </summary>
	protected virtual bool SuppressExpensiveAlgorithms()
	{
		return false;
	}

	/// <summary>
	/// Returns whether crew paths should be shown for the parts.
	/// </summary>
	protected virtual bool ShowCrewPaths()
	{
		return true;
	}

	/// <summary>
	/// Returns whether buffs should be shown for the parts.
	/// </summary>
	protected virtual bool ShowBuffs()
	{
		return true;
	}

	/// <summary>
	/// Returns whether the player should be prevented from overwriting parts that were added previously on the same click.
	/// </summary>
	protected virtual bool PreventSameClickOverwrite()
	{
		return true;
	}

	/// <summary>
	/// Returns whether mirrored parts are allowed to overlap each other.
	/// </summary>
	protected virtual bool AllowOverlappingMirrors()
	{
		return false;
	}

	/// <summary>
	/// Returns whether the parts should be added on mouse release instead of mouse press.
	/// </summary>
	protected virtual bool ExecuteOnRelease()
	{
		return false;
	}

	/// <summary>
	/// Returns whether parts should be added only on initial mouse press and not as the mouse is held.
	/// </summary>
	protected virtual bool ExecuteOnPressOnly()
	{
		return false;
	}

	/// <summary>
	/// Gets an object containing the shared context buttons available to all subclass instances.
	/// </summary>
	protected SharedContextButtons GetSharedContextButtons()
	{
		return s_sharedButtons.GetOrCreateValue(Game);
	}
}
