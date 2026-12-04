using System.Collections.Generic;
using System.Text;
using Cosmoteer.Ships;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Game.Gui.Brushes;

/// <summary>
/// A TileBrush that flood-fills a contiguous area of empty or same-typed tiles.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Fill")]
internal class FillTileBrush : TileBrush
{
	/// <summary>
	/// Gets whether using this tool should always overwrite existing parts.
	/// </summary>
	public override bool AlwaysAllowOverwrite => true;

	/// <summary>
	/// Gets whether this brush should add parts only on initial press and not as the button is held down.
	/// </summary>
	public override bool ExecuteOnPressOnly => true;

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
		object startCellRules = brushable.GetTileType(ship, curTile);
		Queue<IntVector2> cellsToProcess = new Queue<IntVector2>();
		HashSet<IntVector2> markedCells = new HashSet<IntVector2>();
		if (!brushable.IsProhibitedTile(ship, curTile, out var _))
		{
			cellsToProcess.Enqueue(curTile);
			markedCells.Add(curTile);
			allTiles.Add(curTile);
		}
		while (cellsToProcess.Count > 0)
		{
			foreach (IntVector2 adjTile in new IntRect(cellsToProcess.Dequeue(), in IntVector2.One).GetAdjacentCells())
			{
				if (!object.Equals(brushable.GetTileType(ship, adjTile), startCellRules) || !markedCells.Add(adjTile))
				{
					continue;
				}
				if (brushable.IsProhibitedTile(ship, adjTile, out var inBounds2))
				{
					if (!inBounds2)
					{
						allTiles.Clear();
						return;
					}
				}
				else
				{
					allTiles.Add(adjTile);
					cellsToProcess.Enqueue(adjTile);
				}
			}
		}
	}
}
