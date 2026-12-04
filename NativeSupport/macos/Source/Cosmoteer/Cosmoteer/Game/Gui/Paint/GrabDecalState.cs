using System;
using System.Collections.Generic;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Paint;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;

namespace Cosmoteer.Game.Gui.Paint;

/// <summary>
/// The state active when the grab decal button is selected.
/// </summary>
internal class GrabDecalState : BaseDecalState
{
	private readonly Func<bool> _clearOnEscape;

	private readonly Func<Ship, Color> _getDecalColor;

	private readonly Button _trashcanBtn;

	/// <summary>
	/// Gets or sets whether this selection state should be cleared when the escape key is pressed.
	/// </summary>
	public override bool ClearOnEscape => _clearOnEscape();

	/// <summary>
	/// Gets or sets the selection state that has been "grabbed" by this GrabPartState.
	/// </summary>
	public BaseDecalState? GrabbedState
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

	/// <summary>
	/// Creates a new GrabDecalState.
	/// </summary>
	/// <param name="getDecalColor">A function that will be called to get the appropriate decal color for a particular ship.</param>
	/// <param name="getLayer">A function that will be called to get the layer that this BaseDecalState should modify.</param>
	public GrabDecalState(GameRoot game, IPaintModeProvider paintModeProvider, Func<Ship, Color> getDecalColor, Func<int> getLayer, Func<bool> clearOnEscape)
		: base(game, paintModeProvider, getLayer)
	{
		_getDecalColor = getDecalColor;
		_clearOnEscape = clearOnEscape;
		_trashcanBtn = new ImageButton(Rules.TrashcanSprite);
		_trashcanBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
		_trashcanBtn.Size = new Vector2(50f, 50f);
		_trashcanBtn.ToolTips.TextProvider = Strings.KeyString("PaintBox/DeleteDecalTip");
		_trashcanBtn.Hotkey = Inputs.Design.Delete;
		_trashcanBtn.Clicked += delegate
		{
			if (Game.Gui.GetSelectionState() is GrabDecalState grabDecalState)
			{
				grabDecalState.GrabbedState = null;
				App.Audio.Play(Rules.DeleteDecalSound, AudioGroups.Interface);
			}
		};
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
				return;
			}
			using PaintUpdateInfo pui = PaintUpdateInfo.Alloc(ship);
			IntVector2 cell = Ship.GetCellFromShipLoc(ship.TransformPointFromWorld(Sim.WorldMouseLoc));
			if (!pui.TryRemoveDecal(_getLayer(), cell, out var decal))
			{
				return;
			}
			using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
			{
				Rules.GrabDecalNineSlice.Draw(decal.GetRect(ship.Rules), Direction.Zero, Color.White);
				foreach (Decal mirrored in GetMirroredDecals(ship, decal))
				{
					Rules.GrabDecalNineSlice.Draw(mirrored.GetRect(ship.Rules), Direction.Zero, Color.White);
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
			return;
		}
		Game.Cursor = Rules.GrabDecalCursor;
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		if (Inputs.Game.UseTool.WasPressed)
		{
			using (PaintUpdateInfo pui = PaintUpdateInfo.Alloc(ship))
			{
				IntVector2 cell = Ship.GetCellFromShipLoc(ship.TransformPointFromWorld(Sim.WorldMouseLoc));
				int layer = _getLayer();
				if (pui.TryRemoveDecal(layer, cell, out var decal))
				{
					foreach (Decal mirroredDecal in GetMirroredDecals(ship, decal))
					{
						pui.TryRemoveDecal(layer, mirroredDecal.Location, allowUnrendered: true);
					}
					ApplyUpdate(pui, playSound: false);
					App.Audio.Play(Game.Gui.Rules.CutSound, AudioGroups.Interface);
					IntVector2 size = ship.Rules.Roofs.RoofDecals[decal.ID].GetSize(decal.Rot0Size, decal.Rotation);
					Vector2 center = new Rect((Vector2)decal.Location, (Vector2)size).Center;
					Vector2 shipMouseLoc = ship.TransformPointFromWorld(Sim.WorldMouseLoc);
					Vector2 mouseLocOffset = center - shipMouseLoc;
					IntVector2 grabbedDecalLoc = BaseSelectionState.GetPartLoc(shipMouseLoc + mouseLocOffset, IntVector2.One);
					GrabbedState = new DecalBrushState(Game, ship.Rules, decal.ID, _paintModeProvider, _getDecalColor, _getLayer, decal.Rot0Size, decal.Rotation, decal.FlipX, decal.Invert, mouseLocOffset, allowBrushes: false, grabbedDecalLoc);
				}
				return;
			}
		}
		if (Inputs.General.UIAltClick.WasPressed)
		{
			Decal? decalUnderWorldPoint = ship.DecalLayers[_getLayer()].GetDecalUnderWorldPoint(Sim.WorldMouseLoc);
			if (decalUnderWorldPoint.HasValue)
			{
				Decal decalUnderCursor = decalUnderWorldPoint.GetValueOrDefault();
				Game.Gui.ShipGui.PaintToolbox.SelectDecalType(ship.Rules, decalUnderCursor.ID, decalUnderCursor.Rot0Size, decalUnderCursor.Invert);
				DecalBrushState state = (DecalBrushState)Game.Gui.GetSelectionState(evenWhenTempDisabled: true);
				state.Rot0Size = decalUnderCursor.Rot0Size;
				state.Invert = decalUnderCursor.Invert;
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
