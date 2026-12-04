using System;
using System.Collections.Generic;
using System.Text;
using Cosmoteer.Input;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Game.Gui.Brushes;

/// <summary>
/// A TileBrush that paints a single line of tiles.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Line")]
internal class LineTileBrush : TileBrush
{
	/// <summary>
	/// Gets whether the shape of this brush can be modified by clicking and dragging.
	/// If so, the actual modifications should only be made when the click is released.
	/// </summary>
	public override bool UseDragMode => true;

	/// <summary>
	/// Gets whether crew paths should be shown for the places parts.
	/// </summary>
	public override bool ShowCrewPaths => false;

	/// <summary>
	/// Gets whether buffs should be displayed for the placed parts.
	/// </summary>
	public override bool ShowBuffs => false;

	/// <summary>
	/// Fills the specified list with tile locations that are part of the brush area.
	/// </summary>
	/// <param name="startTile">The tile that was selected by the player when the mouse button was pressed.</param>
	/// <param name="curTile">The tile that is currently under the mouse cursor.</param>
	/// <param name="allTiles">Will be filled with all tiles that are part of the brush area, including the root tile.</param>
	/// <param name="ship">The ship being edited.</param>
	/// <param name="brushable">The IBrushable object that provides information to control the brushing.</param>
	/// <param name="cursorText">If not null, should be filled with any text that should be rendered beside the mouse cursor.</param>
	public override void GetTiles(IntVector2 startTile, IntVector2 curTile, List<IntVector2> allTiles, Ship ship, IBrushable brushable, StringBuilder? cursorText = null)
	{
		if (allTiles == null)
		{
			throw new ArgumentNullException("allTiles");
		}
		if (brushable == null)
		{
			throw new ArgumentNullException("brushable");
		}
		if ((bool)Inputs.Design.RestrictShapeMode)
		{
			int deltaX = Mathx.Abs(startTile.X - curTile.X);
			int deltaY = Mathx.Abs(startTile.Y - curTile.Y);
			if (deltaX >= deltaY)
			{
				curTile.Y = startTile.Y;
			}
			else
			{
				curTile.X = startTile.X;
			}
		}
		int tileCount = _AddTiles(force: false);
		if (tileCount == 0)
		{
			tileCount = _AddTiles(force: true);
		}
		cursorText?.Append(tileCount.ToString());
		int _AddTiles(bool force)
		{
			int count = 0;
			foreach (IntVector2 tile in new Segment((Vector2)startTile + Vector2.Half, (Vector2)curTile + Vector2.Half).Raytrace())
			{
				if (force || !brushable.IsProhibitedTile(ship, tile, out var _))
				{
					allTiles.Add(tile);
					count++;
				}
			}
			return count;
		}
	}
}
