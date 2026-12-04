using Halfling.Graphics;

namespace Cosmoteer.Ships.Blueprints.Graphics;

/// <summary>
/// Contains a method that draws any custom blueprint graphics.
/// </summary>
internal interface ICustomBlueprintRenderer
{
	/// <summary>
	/// Draws the custom blueprints.
	/// </summary>
	void DrawCustomBlueprint(Color colorScale);
}
