using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships;

/// <summary>
/// Stores the rules for the FTL jump effect.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class ShipFtlEffectRules
{
	[Serialize]
	public readonly Time TotalDuration;

	[Serialize]
	public readonly Range<Time> CropTime;

	[Serialize]
	public readonly ISprite CropSprite;

	[Serialize]
	public readonly Vector2 CropSizeFactor;

	[Serialize]
	public readonly float CropPulseInterval;

	[Serialize]
	public readonly float CropAlphaPulse;

	[Serialize]
	public readonly float CropWidthPulse;

	[Serialize]
	public readonly float CropHeightPulse;

	[Serialize]
	public readonly float CropZeroAlphaSize;

	[Serialize]
	public readonly float CropFullAlphaSize;

	[Serialize]
	public readonly Range<Time> WarpEffectIn;

	[Serialize]
	public readonly Range<Time> WarpEffectOut;

	[Serialize]
	public readonly Shader WarpEffectShader;

	[Serialize]
	public readonly Texture WarpEffectTexture;

	[Serialize]
	public readonly Shader LightSpeedEffectShader;

	[Serialize]
	public readonly Color LightSpeedEffectColor;

	[Serialize]
	public readonly TargetBlendMode LightSpeedEffectBlendMode;

	[Serialize]
	public readonly MultiMediaEffectRules JumpOutMediaEffects;

	[Serialize]
	public readonly Range<Time> JumpOutDelay;

	[Serialize]
	public readonly MultiMediaEffectRules JumpInMediaEffects;

	[Serialize]
	public readonly Range<Time> JumpInDelay;
}
