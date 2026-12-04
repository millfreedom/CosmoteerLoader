using System;
using System.Collections.Generic;
using System.Text;
using Cosmoteer.Ships;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Game.Gui.Brushes;

/// <summary>
/// A TileBrush that paints a square of tiles.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Block")]
internal class BlockTileBrush : TileBrush
{
	/// <summary>
	/// Gets or sets the size of the brush rectangle.
	/// </summary>
	[Serialize]
	public IntVector2 Size { get; set; }

	/// <summary>
	/// Gets the offset to add to the mouse cursor position when calculating the root tile.
	/// </summary>
	public override Vector2 CursorOffset => new Vector2((float)(-(Size.X - 1)) / 2f, (float)(-(Size.Y - 1)) / 2f);

	/// <summary>
	/// Gets whether crew paths should be shown for the places parts.
	/// </summary>
	public override bool ShowCrewPaths => Size == IntVector2.One;

	/// <summary>
	/// Gets whether buffs should be displayed for the placed parts.
	/// </summary>
	public override bool ShowBuffs => Size == IntVector2.One;

	/// <summary>
	/// Creates a new BlockTileBrush of the specified size.
	/// </summary>
	public BlockTileBrush(IntVector2 size)
	{
		Size = size;
	}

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
		if (_AddTiles(force: false) == 0)
		{
			_AddTiles(force: true);
		}
		int _AddTiles(bool force)
		{
			int count = 0;
			for (int y = 0; y < Size.Y; y++)
			{
				for (int x = 0; x < Size.X; x++)
				{
					IntVector2 tile = new IntVector2(curTile.X + x, curTile.Y + y);
					if (force || !brushable.IsProhibitedTile(ship, tile, out var _))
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
