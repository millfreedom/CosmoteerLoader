using Cosmoteer.Simulation.Overlays;
using Halfling.Audio;
using Halfling.Graphics;
using Halfling.Serialization;
using Halfling.Windows;

namespace Cosmoteer.Game;

/// <summary>
/// Stores shared presentation rules for Adjust Range &amp; Arc editors.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AdjustWeaponCoverageGuiRules
{
	[Serialize]
	public float CoverageHitTolerance;

	[Serialize]
	public float CoveragePartObstructedHitTolerance;

	[Serialize]
	public float CoverageMinimumRange;

	[Serialize]
	public float CoverageInfiniteRangeFallback;

	[Serialize]
	public float CoverageRangeSnapIncrement;

	[Serialize]
	public float CoverageFineRangeSnapIncrement;

	[Serialize]
	public float CoverageAngleSnapIncrement;

	[Serialize]
	public float CoverageFineAngleSnapIncrement;

	[Serialize]
	public ISprite CoverageIcon;

	[Serialize]
	public Cursor CoverageCursor;

	[Serialize]
	public ISoundEffect CoverageResetSound;

	[Serialize]
	public float CoverageThicknessScale;

	[Serialize]
	public float CoverageHandleThickness;

	[Serialize]
	public float CoveragePhysicalLimitThicknessScale;

	[Serialize]
	public float CoverageThicknessScaleExponent;

	[Serialize]
	public Color CoverageColor;

	[Serialize]
	public Color CoverageHandleColor;

	[Serialize]
	public Color CoverageMirroredColor;

	[Serialize]
	public Color CoveragePhysicalLimitColor;

	[Serialize]
	public CircleRenderer CoverageRim;

	[Serialize]
	public CircleRenderer CoverageHandleRim;

	[Serialize]
	public CappedLine CoverageLine;

	[Serialize]
	public CappedLine CoverageRestLine;

	[Serialize]
	public float CoverageRestLineLength;

	[Serialize]
	public float CoverageRestLineDotLengthPerThickness;

	[Serialize]
	public CircleRenderer CoverageArcFill;

	[Serialize]
	public int CoverageArcFillMaxOverlap;

	[Serialize]
	public float CoverageUnaffectedAlphaMultiplier;

	[Serialize]
	public CircleRenderer CoveragePhysicalLimitRim;

	[Serialize]
	public CappedLine CoveragePhysicalLimitLine;

	[Serialize]
	public float CoveragePhysicalLimitDashLengthPerThickness;
}
