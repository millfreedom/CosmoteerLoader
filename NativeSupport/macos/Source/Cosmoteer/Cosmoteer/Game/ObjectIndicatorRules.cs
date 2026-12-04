using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Audio;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Game;

/// <summary>
/// Stores rules for gameplay object indicators.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class ObjectIndicatorRules
{
	[Serialize]
	public float OffScreenDistFromEdge;

	[Serialize]
	public float TextOffset;

	[Serialize]
	public float ArrowDistFromEdge;

	[Serialize]
	public ISprite ArrowSprite;

	[Serialize]
	public ISprite PulseSprite;

	[Serialize]
	public float PulseInterval;

	[Serialize]
	public Range<float> PulseScaleRange;

	[Serialize]
	public Range<float> CustomIconPulseScaleRange;

	[Serialize]
	public Range<float> PulseAlphaRange;

	[Serialize]
	public ISprite PingSprite;

	[Serialize]
	public float PingDuration;

	[Serialize]
	public Range<float> PingScaleRange;

	[Serialize]
	public Range<float> PingAlphaRange;

	[Serialize]
	public ISoundEffect PingSound;

	[Serialize]
	public ISoundEffect EnemyPingSound;

	[Serialize]
	public Shader ShipIconGlowShader;

	[Serialize]
	public float ShipIconGlowShipScale;

	[Serialize]
	public float ShipIconGlowIterations;

	[Serialize]
	public float ShipIconGlowDisplacement;

	[Serialize]
	public ISprite FriendlyShipDotNormalSprite;

	[Serialize]
	public ISprite FriendlyShipDotHighlightedSprite;

	[Serialize]
	public ISprite FriendlyShipDotPressedSprite;

	[Serialize]
	public ISprite NeutralShipDotNormalSprite;

	[Serialize]
	public ISprite NeutralShipDotHighlightedSprite;

	[Serialize]
	public ISprite NeutralShipDotPressedSprite;

	[Serialize]
	public ISprite EnemyShipDotNormalSprite;

	[Serialize]
	public ISprite EnemyShipDotHighlightedSprite;

	[Serialize]
	public ISprite EnemyShipDotPressedSprite;

	[Serialize]
	public ISprite FtlPointNormalSprite;

	[Serialize]
	public ISprite FtlPointHighlightedSprite;

	[Serialize]
	public ISprite FtlPointPressedSprite;

	[Serialize]
	public ISprite FtlGateNormalSprite;

	[Serialize]
	public ISprite FtlGateHighlightedSprite;

	[Serialize]
	public ISprite FtlGatePressedSprite;

	[Serialize]
	public Range<float> ShipSizeThresholdRange;

	[Serialize]
	public Color ShipGhostNormalColorFactor;

	[Serialize]
	public Color ShipGhostHighlightedColorFactor;

	[Serialize]
	public Color ShipGhostPressedColorFactor;

	[Serialize]
	public Color FtlGateColor;

	[Serialize]
	public NineSlice DestinationGateNineSlice;

	[Serialize]
	public float DestinationGateNineSlicePulseInterval;

	[Serialize]
	public float DestinationGateNineSlicePulseScaleBegin;

	[Serialize]
	public float DestinationGateNineSlicePulseScaleEnd;

	[Serialize]
	public Color SpaceStationColor;
}
