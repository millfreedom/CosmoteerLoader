using Halfling;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Parts.Logic;

internal class TileLineScorer
{
	public struct LineData(int scoredTiles, float score)
	{
		public int ScoredTiles = scoredTiles;

		public float Score = score;
	}

	public LineData Line;

	public ITileLineScorerOwner Owner { get; }

	public PartTileLineScoreValueRules Rules => Owner.Rules;

	public TileLineScorer(ITileLineScorerOwner owner)
	{
		Owner = owner;
	}

	public void OnPartAddedOrRemoved(CommonBasePart part)
	{
		IntRect partRect = part.GetRect(Rules.PartRectType);
		if (IntersectsLine(partRect))
		{
			Line = CalculateLineData(in Rules.Line);
			Owner.OnScoreUpdated(Line.Score);
		}
	}

	public void RecalculateScore()
	{
		Line = CalculateLineData(in Rules.Line);
		Owner.OnScoreUpdated(Line.Score);
	}

	/// <summary>
	/// Returns whether a <paramref name="rect" /> intersects the update area of the <see cref="T:Cosmoteer.Ships.Parts.Logic.TileLineScorer.LineData" />.
	/// </summary>
	public bool IntersectsLine(IntRect rect)
	{
		LineData line = Line;
		PartTileLineScoreValueRules.TileLine lineRules = Rules.Line;
		return rect.IntersectsWith(GetLineUpdateArea(in lineRules, in line));
	}

	/// <summary>
	/// Returns the ship relative area where changes should result in the update/recalculation of a line's values.
	/// </summary>
	public IntRect GetLineUpdateArea(in PartTileLineScoreValueRules.TileLine lineRules, in LineData data)
	{
		int length = Mathx.Min(data.ScoredTiles + 1, lineRules.MaxTiles);
		return PartTileLineScoreValueRules.GetLineArea(in lineRules, length, Owner.Part);
	}

	public IntRect GetLineExactArea(in PartTileLineScoreValueRules.TileLine lineRules, in LineData data)
	{
		return PartTileLineScoreValueRules.GetLineArea(in lineRules, data.ScoredTiles, Owner.Part);
	}

	protected virtual LineData CalculateLineData(in PartTileLineScoreValueRules.TileLine lineRules)
	{
		(int, float) result = Rules.CalculateLineData(in lineRules, Owner.Part.Rules, Owner.Part.Location, Owner.Part.Rotation, Owner.Part.FlipX, Owner.GetPartAt, out var _);
		return new LineData(result.Item1, result.Item2);
	}
}
