using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Cosmoteer.Data;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Blueprints.Graphics;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Build;

/// <summary>
/// The state active when the grab part button is selected.
/// </summary>
internal class GrabPartState : BaseBuildState, IBlueprintOverlaySettingsProvider
{
	private readonly Func<bool> _clearOnEscape;

	private readonly Button _trashcanBtn;

	private BlueprintPart? _lastHoverPart;

	private readonly List<(List<IntVector2>, CappedLine)> _crewPaths = new List<(List<IntVector2>, CappedLine)>();

	private readonly StringBuilder _extraCursorText = new StringBuilder();

	private readonly MultiBlueprintOverlayRenderer _multiOverlayRenderer;

	/// <summary>
	/// Gets or sets whether this selection state should be cleared when the escape key is pressed.
	/// </summary>
	public override bool ClearOnEscape => _clearOnEscape();

	/// <summary>
	/// Gets the text to display in the heads-up-info area.
	/// </summary>
	public override string? HudInfo => GrabbedState?.HudInfo;

	/// <summary>
	/// Gets information for any FTL drives being added, or null if no FTL drive is being added.
	/// </summary>
	public override List<PendingFtlDrive>? PendingFtlDrives => GrabbedState?.PendingFtlDrives;

	/// <summary>
	/// Gets or sets the selection state that has been "grabbed" by this GrabPartState.
	/// </summary>
	public BaseBuildState? GrabbedState
	{
		get;
		set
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

	bool IBlueprintOverlaySettingsProvider.IsValid => true;

	bool IBlueprintOverlaySettingsProvider.ShowBuffs => true;

	/// <summary>
	/// Creates a new GrabPartState.
	/// </summary>
	public GrabPartState(GameRoot game, IBuildModeProvider buildModeProvider, Func<bool> clearOnEscape)
		: base(game, buildModeProvider)
	{
		if (clearOnEscape == null)
		{
			throw new ArgumentNullException("clearOnEscape");
		}
		_clearOnEscape = clearOnEscape;
		_trashcanBtn = new ImageButton(Rules.TrashcanSprite);
		_trashcanBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
		_trashcanBtn.Size = new Vector2(50f, 50f);
		_trashcanBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/DeletePartTip");
		_trashcanBtn.Hotkey = Inputs.Design.Delete;
		_trashcanBtn.Clicked += delegate
		{
			GrabbedState = null;
			App.Audio.Play(Game.Gui.Rules.DeletePartInBinSound, AudioGroups.Interface);
		};
		_multiOverlayRenderer = BlueprintOverlayManager.CreateMultiRenderer(this);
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
			GrabbedState.GetContextButtons(btns);
			btns.Add(_trashcanBtn);
		}
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public override void OnDeselected()
	{
		GrabbedState = null;
		_lastHoverPart = null;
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
		}
		else
		{
			if (Game.Gui.Reacted)
			{
				return;
			}
			Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
			if (ship == null)
			{
				_lastHoverPart = null;
				return;
			}
			using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
			{
				BlueprintDoor existingDoor = ship.BlueprintDoors.GetDoorUnderWorldPoint(Sim.WorldMouseLoc);
				if (existingDoor != null)
				{
					Rect r = Rect.CenteredOn(existingDoor.Location.Center, existingDoor.Rules.GetDoorSize(existingDoor.Location.Orientation));
					Rules.GrabPartNineSlice.Draw(r, Direction.Zero, Color.White);
					using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(ship);
					sui.RemoveBlueprintDoor(existingDoor, !IsEditingBlueprints);
					foreach (BlueprintDoor mirroredDoor in BaseBuildState.GetMirroredDoors(existingDoor))
					{
						r = Rect.CenteredOn(mirroredDoor.Location.Center, mirroredDoor.Rules.GetDoorSize(mirroredDoor.Location.Orientation));
						Rules.GrabPartNineSlice.Draw(r, Direction.Zero, Color.White);
						sui.RemoveBlueprintDoor(mirroredDoor, !IsEditingBlueprints);
					}
					DrawCostTextUnderCursor(sui);
					_lastHoverPart = null;
				}
				else
				{
					Vector2 shipMouseLoc = ship.TransformPointFromWorld(Sim.WorldMouseLoc);
					IntVector2 partLoc = BaseSelectionState.GetPartLoc(shipMouseLoc, IntVector2.One);
					BlueprintPart existingPart = ship.BlueprintParts[partLoc];
					if (existingPart != null)
					{
						BlueprintPart[] mirroredParts = BaseBuildState.GetMirroredParts(existingPart).ToArray();
						if (existingPart != _lastHoverPart)
						{
							using TempList<PartOverlayRenderData> overlayRenderData = TempList<PartOverlayRenderData>.Alloc();
							overlayRenderData.Add(new PartOverlayRenderData(existingPart, existingPart));
							overlayRenderData.AddRange(mirroredParts.Select((BlueprintPart blueprintPart) => new PartOverlayRenderData(blueprintPart, blueprintPart)));
							_multiOverlayRenderer.RefreshData(ship, overlayRenderData, BlueprintOverlayFlags.NoPlacementInfo);
						}
						_multiOverlayRenderer.DrawEarly(ship);
						_multiOverlayRenderer.Draw(ship);
						Rules.GrabPartNineSlice.Draw(existingPart.Rect, Direction.Zero, Color.White);
						using ShipUpdateInfo sui2 = ShipUpdateInfo.Alloc(ship);
						sui2.TryRemoveBlueprintPart(existingPart, !IsEditingBlueprints, out var reasons, force: true, Settings.GrabLeavesCorridors);
						BlueprintPart[] array = mirroredParts;
						foreach (BlueprintPart mirroredPart in array)
						{
							Rules.GrabPartNineSlice.Draw(mirroredPart.Rect, Direction.Zero, Color.White);
							sui2.TryRemoveBlueprintPart(mirroredPart, !IsEditingBlueprints, out reasons, force: true, Settings.GrabLeavesCorridors);
						}
						_multiOverlayRenderer.DrawLate(ship);
						if (existingPart != _lastHoverPart)
						{
							_crewPaths.Clear();
							_extraCursorText.Clear();
							GetCrewPathInfo(ship, existingPart, _crewPaths, _extraCursorText, (PartInfo part, ID<PartToggleGuiRules> id) => GetToggleMode(ship, part, id));
						}
						DrawCrewPaths(_crewPaths);
						DrawCostTextUnderCursor(sui2, (_extraCursorText.Length > 0) ? _extraCursorText.ToString() : null);
						_lastHoverPart = existingPart;
					}
					else
					{
						_crewPaths.Clear();
						_extraCursorText.Clear();
						_lastHoverPart = null;
					}
				}
			}
			Part physicalPartUnderCursor = ship.Parts.GetPartUnderWorldPoint(Sim.WorldMouseLoc);
			if (physicalPartUnderCursor != null && physicalPartUnderCursor.Damage > 0)
			{
				Sim.Overlays.DrawStatusBarsFor(physicalPartUnderCursor, drawControlGroups: false, drawProgressBars: false);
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
			return;
		}
		Game.Cursor = Rules.GrabPartCursor;
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		Vector2 shipMouseLoc = ship.TransformPointFromWorld(Sim.WorldMouseLoc);
		BlueprintDoor doorUnderCursor = ship.BlueprintDoors.GetDoorUnderShipPoint(shipMouseLoc);
		BlueprintPart partUnderCursor = ((doorUnderCursor == null) ? ship.BlueprintParts.GetPartUnderShipPoint(shipMouseLoc) : null);
		if (Settings.PartToolTips)
		{
			IGameObjectToolTip gameObjectToolTip = doorUnderCursor;
			IGameObjectToolTip tt = gameObjectToolTip ?? partUnderCursor;
			if (tt != null)
			{
				Game.Gui.SetGameObjectForToolTip(tt);
			}
		}
		if (Inputs.Game.UseTool.WasPressed)
		{
			if (doorUnderCursor != null && doorUnderCursor.Rules.IsBuildable)
			{
				bool grabbed = true;
				if (!Inputs.Game.AppendSelection)
				{
					using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(ship);
					sui.RemoveBlueprintDoor(doorUnderCursor, !IsEditingBlueprints);
					foreach (BlueprintDoor mirroredDoor in BaseBuildState.GetMirroredDoors(doorUnderCursor))
					{
						sui.RemoveBlueprintDoor(mirroredDoor, !IsEditingBlueprints);
					}
					grabbed = TryApplyUpdate(sui, doorUnderCursor.WorldCenter);
				}
				if (grabbed)
				{
					Vector2 mouseLocOffset = doorUnderCursor.LocalCenter - shipMouseLoc;
					GrabbedState = new DoorBrushState(Game, _buildModeProvider, doorUnderCursor.Rules, mouseLocOffset, doorUnderCursor.Location);
				}
			}
			else
			{
				if (partUnderCursor == null || !partUnderCursor.Rules.IsBuildable)
				{
					return;
				}
				Vector2 partCenter = ((Rect)partUnderCursor.Rect).Center;
				bool grabbed2 = true;
				if (!Inputs.Game.AppendSelection)
				{
					using TempList<BlueprintPart> toRemove = TempList<BlueprintPart>.Alloc();
					toRemove.Add(partUnderCursor);
					foreach (BlueprintPart mirroredPart in BaseBuildState.GetMirroredParts(partUnderCursor))
					{
						toRemove.Add(mirroredPart);
					}
					using ShipUpdateInfo sui2 = ShipUpdateInfo.Alloc(ship);
					grabbed2 = sui2.TryRemoveBlueprintParts(toRemove, !IsEditingBlueprints, out var reasons, force: false, Settings.GrabLeavesCorridors);
					if (grabbed2)
					{
						grabbed2 = TryApplyUpdate(sui2, partUnderCursor.WorldCenter, null, playSound: false);
						App.Audio.Play(Game.Gui.Rules.CutSound, AudioGroups.Interface);
					}
					else
					{
						using ShipUpdateInfo sui3 = ShipUpdateInfo.Alloc(ship);
						sui3.TryRemoveBlueprintParts(toRemove, mirrorPhysical: false, out reasons, force: true, Settings.GrabLeavesCorridors);
						sui3.TestValidity(!IsEditingBlueprints, out reasons, (BlueprintPart bp) =>
						{
							Game.Gui.FlashProhibitingPart(bp, flashProhibitedZone: false, IsEditingBlueprints);
						});
						PlayErrorSound();
					}
				}
				if (grabbed2)
				{
					Vector2 mouseLocOffset2 = partCenter - shipMouseLoc;
					IntVector2 grabbedPartLoc = BaseSelectionState.GetPartLoc(shipMouseLoc, IntVector2.One);
					PartBrushState newState = (PartBrushState)(GrabbedState = new PartBrushState(Game, Game.Gui, _buildModeProvider, partUnderCursor.Rules, partUnderCursor.Rotation, partUnderCursor.FlipX, mouseLocOffset2, allowBrushes: false, grabbedPartLoc));
					newState.SetPartMetadata(new PartMetadata(ship, partUnderCursor, (BlueprintPart bp) => bp == partUnderCursor, IsEditingBlueprints));
				}
			}
		}
		else
		{
			if (!Inputs.General.UIAltClick.WasPressed)
			{
				return;
			}
			if (doorUnderCursor != null)
			{
				Game.Gui.ShipGui.BuildToolbox.SelectDoorType(doorUnderCursor.Rules);
			}
			else if (partUnderCursor != null && Game.Gui.ShipGui.BuildToolbox.SelectPartType(partUnderCursor.Rules))
			{
				PartBrushState state = (PartBrushState)Game.Gui.GetSelectionState(evenWhenTempDisabled: true);
				state.SetPartMetadata(new PartMetadata(ship, partUnderCursor, (BlueprintPart bp) => bp == partUnderCursor, IsEditingBlueprints));
			}
		}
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
}
