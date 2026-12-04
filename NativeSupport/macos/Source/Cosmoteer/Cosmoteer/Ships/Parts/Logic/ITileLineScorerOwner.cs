using Halfling.Geometry;

namespace Cosmoteer.Ships.Parts.Logic;

internal interface ITileLineScorerOwner
{
	CommonBasePart? Part { get; }

	PartTileLineScoreValueRules Rules { get; }

	void OnScoreUpdated(float newScore);

	PartInfo? GetPartAt(IntVector2 cell, PartRectType rectType);
}
