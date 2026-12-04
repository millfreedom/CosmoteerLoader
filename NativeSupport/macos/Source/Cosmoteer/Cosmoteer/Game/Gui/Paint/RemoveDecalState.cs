using System;
using System.Collections.Generic;
using System.Text;
using Cosmoteer.Game.Gui.Brushes;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Input;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Paint;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Paint;

/// <summary>
/// The state active when the erase decal button is selected.
/// </summary>
internal class RemoveDecalState : BaseDecalState, TileBrush.IBrushable
{
	private bool _isPressed;

	private IntVector2 _startLoc;

	private IntVector2? _appendStartLoc;

	/// <summary>
	/// Gets whether this tool is compatible with custom brushes.
	/// </summary>
	public override bool IsBrushCompatible => true;

	/// <summary>
	/// Creates a new RemoveDecalState.
	/// </summary>
	/// <param name="getLayer">A function that will be called to get the layer that this BaseDecalState should modify.</param>
	public RemoveDecalState(GameRoot game, IPaintModeProvider paintModeProvider, Func<int> getLayer)
		: base(game, paintModeProvider, getLayer)
	{
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	protected override void DrawOverlayImpl()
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
		using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
		{
			using TempHashSet<Decal> decalsToRemove = TempHashSet<Decal>.Alloc();
			StringBuilder sb;
			using (TempStringBuilder.Alloc(out sb))
			{
				GetDecalsToRemove(ship, decalsToRemove, sb);
				if (decalsToRemove.Count > 0)
				{
					using PaintUpdateInfo pui = PaintUpdateInfo.Alloc(ship);
					foreach (Decal decal in decalsToRemove)
					{
						if (pui.TryRemoveDecal(_getLayer(), decal))
						{
							IntRect r = decal.GetRect(ship.Rules);
							Rules.RemoveDecalNineSlice.Draw(r, Direction.Zero, Color.White);
							DrawRemoveDecalXRect(r);
						}
					}
				}
				if (sb.Length > 0)
				{
					BaseSelectionState.DrawTextUnderCursor(sb.ToString());
				}
			}
		}
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	protected override void InputImpl()
	{
		Game.Cursor = Rules.RemoveDecalCursor;
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		bool execOnRelease = _paintModeProvider.Brush.UseDragMode;
		if (Inputs.Game.UseTool.WasPressed || (_isPressed && ((bool)Inputs.Game.UseTool || (execOnRelease && Inputs.Game.UseTool.WasReleased))))
		{
			using (PaintUpdateInfo pui = PaintUpdateInfo.Alloc(ship))
			{
				using TempHashSet<Decal> decalsToRemove = TempHashSet<Decal>.Alloc();
				GetDecalsToRemove(ship, decalsToRemove, null);
				if (decalsToRemove.Count > 0 && (!execOnRelease || Inputs.Game.UseTool.WasReleased))
				{
					int layer = _getLayer();
					foreach (Decal decal in decalsToRemove)
					{
						pui.TryRemoveDecal(layer, decal);
					}
					ApplyUpdate(pui);
				}
				_isPressed = Inputs.Game.UseTool;
				return;
			}
		}
		_isPressed = false;
	}

	/// <summary>
	/// Fills the specified collection with the decals that should be removed.
	/// </summary>
	private void GetDecalsToRemove(Ship ship, HashSet<Decal> decals, StringBuilder? cursorText)
	{
		TileBrush brush = _paintModeProvider.Brush;
		IntVector2 decalLoc = BaseSelectionState.GetPartLoc(ship.TransformPointFromWorld(Sim.WorldMouseLoc) + brush.CursorOffset, IntVector2.One);
		if (Inputs.Game.UseTool.WasPressed || (!Inputs.Game.UseTool && !Inputs.Game.UseTool.WasReleased))
		{
			_startLoc = decalLoc;
		}
		IntVector2 startDecalLoc = ((!_appendStartLoc.HasValue || !Inputs.Design.AppendShapeMode) ? _startLoc : _appendStartLoc.Value);
		if (Inputs.Game.UseTool.WasReleased)
		{
			_appendStartLoc = decalLoc;
		}
		using TempList<IntVector2> tiles = TempList<IntVector2>.Alloc();
		brush.GetTiles(startDecalLoc, decalLoc, tiles, ship, this, cursorText);
		DecalsManager layer = ship.DecalLayers[_getLayer()];
		foreach (IntVector2 tile in tiles)
		{
			Decal? decal = layer[tile];
			if (!decal.HasValue)
			{
				continue;
			}
			decals.Add(decal.Value);
			foreach (Decal mirroredDecal in GetMirroredDecals(ship, decal.Value))
			{
				decals.Add(mirroredDecal);
			}
		}
	}

	/// <summary>
	/// Returns whether the specified tile is prohibited.
	/// </summary>
	/// <param name="inBounds">True if the tile is within the ship bounds, otherwise false.</param>
	bool TileBrush.IBrushable.IsProhibitedTile(Ship ship, IntVector2 tile, out bool inBounds)
	{
		inBounds = ship.Rules.MaxBorders.Inflate(1).Contains(in tile);
		if (!inBounds)
		{
			return !ship.DecalLayers[_getLayer()].HasDecalAt(tile);
		}
		return false;
	}

	/// <summary>
	/// Returns an object that can be used to represent the "type" of the specified tile.
	/// </summary>
	object? TileBrush.IBrushable.GetTileType(Ship ship, IntVector2 tile)
	{
		return ship.DecalLayers[_getLayer()][tile]?.ID;
	}
}
