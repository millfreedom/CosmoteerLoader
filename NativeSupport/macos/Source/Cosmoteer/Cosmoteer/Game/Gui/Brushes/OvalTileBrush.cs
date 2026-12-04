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
/// A TileBrush that paints rectangular boxes of tiles.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Oval")]
internal class OvalTileBrush : TileBrush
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
			int width = curTile.X - startTile.X;
			int height = curTile.Y - startTile.Y;
			int absWidth = Mathx.Abs(width);
			int absHeight = Mathx.Abs(height);
			if (absWidth > absHeight)
			{
				int signHeight = ((height >= 0) ? 1 : (-1));
				curTile.Y += (absWidth - absHeight) * signHeight;
			}
			else
			{
				int signWidth = ((width >= 0) ? 1 : (-1));
				curTile.X += (absHeight - absWidth) * signWidth;
			}
		}
		IntRect box = IntRect.BoundPoints(in startTile, in curTile);
		box.Width++;
		box.Height++;
		if (cursorText != null)
		{
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(1, 2, cursorText);
			handler.AppendFormatted(box.Width);
			handler.AppendLiteral("x");
			handler.AppendFormatted(box.Height);
			cursorText.Append(ref handler);
		}
		if (_AddTiles(force: false) == 0)
		{
			_AddTiles(force: true);
		}
		int _AddTiles(bool force)
		{
			int count = 0;
			Vector2 center = ((Rect)box).Center;
			for (int y = box.Top; y < box.Bottom; y++)
			{
				for (int x = box.Left; x < box.Right; x++)
				{
					IntVector2 tile = new IntVector2(x, y);
					Vector2 tileCenter = (Vector2)tile + Vector2.Half;
					float normX = (tileCenter.X - center.X) / (float)box.Width * 2f;
					float normY = (tileCenter.Y - center.Y) / (float)box.Height * 2f;
					float normSqrDist = normX.Squared() + normY.Squared();
					if (normSqrDist <= 1f && (force || !brushable.IsProhibitedTile(ship, tile, out var _)))
					{
						allTiles.Add(tile);
						count++;
					}
				}
			}
			return count;
		}
	}
}
