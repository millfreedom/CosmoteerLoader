using System.Collections.Generic;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Source.Ships.Parts.Regions;

/// <summary>
/// Defines a ship-local region relative to a part.
/// </summary>
[SerialBaseType(Explicit = true, ValueFieldName = "")]
internal interface IPartRelativeRegion
{
	/// <summary>
	/// Returns an <see cref="T:Halfling.Geometry.IntRect" /> representing an approximation of the region.
	/// </summary>
	IntRect GetApproximateArea(PartInfo origin);

	/// <summary>
	/// Fills the collection <paramref name="cells" /> with all cells in the region.
	/// </summary>
	void GetExactArea(PartInfo origin, ICollection<IntVector2> cells);

	/// <summary>
	/// Enumerates all cells and their distance factors within the region
	/// </summary>
	IEnumerable<(IntVector2 Cell, float Factor)> GetExactAreaAndFactors(PartInfo origin);

	/// <summary>
	/// Returns whether <paramref name="rect" /> is within the region centered on <paramref name="origin" />.
	/// </summary>
	bool IsInRegion(PartInfo origin, IntRect rect);

	/// <summary>
	/// Returns whether <paramref name="cell" /> is within the region centered on <paramref name="origin" />.
	/// </summary>
	bool IsInRegion(PartInfo origin, IntVector2 cell);

	/// <summary>
	/// Returns a cell's distance as a fraction of the region's maximum distance or 1 if not applicable.
	/// </summary>
	float GetDistanceFactor(PartInfo origin, IntVector2 cell);

	/// <summary>
	/// Draws the region as a blueprint overlay.
	/// </summary>
	void DrawBlueprintArea(in PartComponentRules.DrawBlueprintData data);
}
