using System.Collections.Generic;
using System.Text;
using Cosmoteer.Ships;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Game.Gui.Brushes;

/// <summary>
/// The base class for ship designer brushes.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, ValueFieldName = "")]
internal abstract class TileBrush
{
	/// <summary>
	/// Provides information about the object being brushed.
	/// </summary>
	public interface IBrushable
	{
		/// <summary>
		/// Returns whether the specified tile is prohibited.
		/// </summary>
		/// <param name="inBounds">True if the tile is within the ship bounds, otherwise false.</param>
		bool IsProhibitedTile(Ship ship, IntVector2 tile, out bool inBounds);

		/// <summary>
		/// Returns an object that can be used to represent the "type" of the specified tile.
		/// </summary>
		object? GetTileType(Ship ship, IntVector2 tile);
	}

	/// <summary>
	/// Gets the offset to add to the mouse cursor position when calculating the start and current tiles.
	/// </summary>
	public virtual Vector2 CursorOffset => Vector2.Zero;

	/// <summary>
	/// Gets whether the shape of this brush can be modified by clicking and dragging.
	/// If so, the actual modifications should only be made when the click is released.
	/// </summary>
	public virtual bool UseDragMode => false;

	/// <summary>
	/// Gets whether this brush should add parts only on initial press and not as the button is held down.
	/// </summary>
	public virtual bool ExecuteOnPressOnly => false;

	/// <summary>
	/// Gets whether using this tool should always overwrite existing parts.
	/// </summary>
	public virtual bool AlwaysAllowOverwrite => false;

	/// <summary>
	/// Gets whether expensive part-placement algorithms should be suppressed due to the possible number of tiles added by this brush.
	/// </summary>
	public virtual bool SuppressExpensiveAlgorithms => false;

	/// <summary>
	/// Gets whether crew paths should be shown for the places parts.
	/// </summary>
	public virtual bool ShowCrewPaths => true;

	/// <summary>
	/// Gets whether buffs should be displayed for the placed parts.
	/// </summary>
	public virtual bool ShowBuffs => true;

	/// <summary>
	/// Fills the specified list with tile locations that are part of the brush area.
	/// </summary>
	/// <param name="startTile">The tile that was selected by the player when the mouse button was pressed.</param>
	/// <param name="curTile">The tile that is currently under the mouse cursor.</param>
	/// <param name="allTiles">Will be filled with all tiles that are part of the brush area, including the root tile.</param>
	/// <param name="ship">The ship being edited.</param>
	/// <param name="brushable">The IBrushable object that provides information to control the brushing.</param>
	/// <param name="cursorText">If not null, should be filled with any text that should be rendered beside the mouse cursor.</param>
	public abstract void GetTiles(IntVector2 startTile, IntVector2 curTile, List<IntVector2> allTiles, Ship ship, IBrushable brushable, StringBuilder? cursorText = null);
}
