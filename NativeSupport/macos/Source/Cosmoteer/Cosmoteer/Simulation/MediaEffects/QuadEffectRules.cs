using Halfling;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Rules for an effect that displays a quad.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Quad")]
internal class QuadEffectRules : BaseQuadEffectRules
{
	[Serialize(Optional = true)]
	public float Z;

	[Serialize(Optional = true)]
	public float IntensityScaleFactor;

	[Serialize(Optional = true)]
	public float IntensityScaleExponent = 1f;

	[Serialize(Optional = true)]
	public Range<Time> RandomTimeOffset = (Min: 0f, Max: 1f);

	public override MediaEffect CreateEffect(MultiMediaEffectNode node, MediaEffectParams parameters)
	{
		QuadEffect effect = new QuadEffect(this, parameters);
		effect.Node = node;
		return effect;
	}
}
