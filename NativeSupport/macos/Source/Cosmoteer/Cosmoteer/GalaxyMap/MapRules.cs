using Cosmoteer.Backgrounds;
using Cosmoteer.Data;
using Cosmoteer.Simulation.Cameras;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.GalaxyMap;

/// <summary>
/// Stores rules for the galaxy map.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class MapRules
{
	[Serialize]
	public ID<BackgroundStyleRules> BackgroundStyleID;

	[Serialize]
	public CameraRules Camera;

	[Serialize]
	public float TargetNodeFocusSpeed;

	[Serialize]
	public ISprite NodeSprite;

	[Serialize]
	public ISprite NodeUnvisitedSprite;

	[Serialize]
	public Angle NodeSpriteRotSpeed;

	[Serialize]
	public int NodeNameFontSize;

	[Serialize]
	public Range<float> NodeNameFadeRange;

	[Serialize]
	public Vector2 NodeNameWorldOffset;

	[Serialize]
	public Vector2 NodeNamePixelOffset;

	[Serialize]
	public Time NodeNameMouseOverLerpTime;

	[Serialize]
	public float NodeClickRadius;

	[Serialize]
	public ISprite NodeFtlPulseSprite;

	[Serialize]
	public float NodeFtlPulseInterval;

	[Serialize]
	public Range<float> NodeFtlPulseScaleRange;

	[Serialize]
	public Range<float> NodeFtlPulseAlphaRange;

	[Serialize]
	public CappedLine ConnectionLine;

	[Serialize]
	public float ConnectionLinePulseSpeed;

	[Serialize]
	public float ConnectionClickDistance;

	[Serialize]
	public CappedLine CourseLine;

	[Serialize]
	public float CourseLinePulseSpeed;

	[Serialize]
	public ISprite CurNodeSprite;

	[Serialize]
	public Vector2 UnscaledCurNodeWorldSize;

	[Serialize]
	public Time CurNodePulseInterval;

	[Serialize]
	public float CurNodeBeginScale;

	[Serialize]
	public float CurNodeEndScale;

	[Serialize]
	public Color CurNodeBeginColor;

	[Serialize]
	public Color CurNodeEndColor;

	[Serialize]
	public ISprite DestNodeSprite;

	[Serialize]
	public Vector2 UnscaledDestNodeWorldSize;

	[Serialize]
	public Time DestNodePulseInterval;

	[Serialize]
	public float DestNodeBeginScale;

	[Serialize]
	public float DestNodeEndScale;

	[Serialize]
	public Color DestNodeBeginColor;

	[Serialize]
	public Color DestNodeEndColor;

	[Serialize]
	public Time DestNodeFromTime;

	[Serialize]
	public Color DestNodeFromColor;

	[Serialize]
	public float DestNodeFromScale;

	[Serialize]
	public Angle DestNodeFromRot;

	[Serialize]
	public ISprite FtlShip;

	[Serialize]
	public float FtlShipSpeed;

	[Serialize]
	public ISprite FactionBorderSprite;

	[Serialize]
	public float FactionBorderRadius;

	[Serialize]
	public float FactionBorderImaginaryNodeDistance;

	[Serialize]
	public Angle FactionMaxMissingBorderAngle;

	[Serialize]
	public float FactionBorderPointUnifyTolerance;

	[Serialize]
	public float FactionCurveSegmentsPerDistance;
}
