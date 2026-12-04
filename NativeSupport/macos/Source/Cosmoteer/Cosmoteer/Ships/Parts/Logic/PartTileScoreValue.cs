using System.ComponentModel;
using System.Runtime.CompilerServices;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part component that calculates a value based on the contents of the tiles in a region.
/// </summary>
internal class PartTileScoreValue : BaseTileScoreValue
{
	public new PartTileScoreValueRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartTileScoreValueRules>(base.Rules);
		}
	}

	public PartTileScoreValue(PartTileScoreValueRules rules)
		: base(rules)
	{
	}

	protected override void OnPartAddedOrRemoved(Part part)
	{
		if (Rules.Region.IsInRegion(Part, part.GetRect(Rules.PartRectType)))
		{
			RecalculateScore();
		}
	}

	protected override void RecalculateScore()
	{
		using (TempList<IntVector2> cells = TempList<IntVector2>.Alloc())
		{
			Rules.Region.GetExactArea(Part, cells);
			IntRect selfRect = Rules.PartRectType switch
			{
				PartRectType.Normal => Part.Rect, 
				PartRectType.Physical => Part.PhysicalRect, 
				_ => throw new InvalidEnumArgumentException("PartRectType"), 
			};
			float totalScore = 0f;
			foreach (IntVector2 item in cells)
			{
				IntVector2 cell = item;
				if (Rules.IncludeSelf || !selfRect.Contains(in cell))
				{
					totalScore += _ApplyFalloff(GetScore(cell), cell);
				}
			}
			Value = totalScore;
		}
		float _ApplyFalloff(float value, IntVector2 cell2)
		{
			if (Rules.Falloff.Equals(0f))
			{
				return value;
			}
			float distanceFactor = 1f - Rules.Region.GetDistanceFactor(Part, cell2);
			return value * Mathx.Pow(distanceFactor, Rules.Falloff);
		}
	}
}
