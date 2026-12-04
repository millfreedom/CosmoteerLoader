using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Simulation.Doodads;

/// <summary>
/// Lets a doodad render itself in the minimap.
/// </summary>
internal interface IMinimapDoodad
{
	/// <summary>
	/// Renders this object into the minimap in world space.
	/// </summary>
	void DrawOnMinimap(float pixelScale, Color colorScale, RotRect minimapWorldBounds);
}
