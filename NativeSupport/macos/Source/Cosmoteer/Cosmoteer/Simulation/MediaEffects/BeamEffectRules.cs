using Halfling;
using Halfling.Geometry;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Stores rules for an effect that displays a straight beam.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Beam")]
internal class BeamEffectRules : BaseQuadEffectRules
{
	[Serialize(Optional = true)]
	public float Z;

	[Serialize(Optional = true)]
	public Range<float> SpeedOverIntensity = 1f;

	[Serialize(Optional = true)]
	public Range<float> LengthOverIntensity = 1f;

	[Serialize(Optional = true)]
	public bool LengthMultipliedByIntensity;

	[Serialize(Optional = true)]
	public float? LengthSmoothSpeed;

	[Serialize(Optional = true)]
	public float? RotationSmoothSpeed;

	[Serialize(Optional = true)]
	public Angle MaxRotationSmoothDelta = Angle.ThreeSixty;

	[Serialize(Optional = true)]
	public bool RotationSmoothSkewMode;

	[Serialize(Optional = true)]
	public Range<Time> RandomTimeOffset;

	[Serialize(Optional = true)]
	public Range<float>? IntensityOverZoom;

	/// <summary>
	/// Creates and adds a MediaEffect component to the specified MultiMediaEffectNode.
	/// </summary>
	public override MediaEffect CreateEffect(MultiMediaEffectNode node, MediaEffectParams parameters)
	{
		BeamEffect effect = new BeamEffect(this, parameters);
		effect.Node = node;
		return effect;
	}
}
