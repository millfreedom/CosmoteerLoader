using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Stores rules for an effect that displays a quad over a part.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "PartQuad")]
internal class PartQuadEffectRules : BaseQuadEffectRules
{
	[Serialize(Optional = true)]
	public PartRectType RectType;

	[Serialize(Optional = true)]
	public float Inflate;

	[Serialize(Optional = true)]
	public float Z;

	[Serialize(Optional = true)]
	public Range<Color> ColorOverIntensity = Color.White;

	[Serialize(Optional = true)]
	public Range<Color> ColorOverFade = new Range<Color>(Color.TransparentWhite, Color.White);

	/// <summary>
	/// Creates and adds a MediaEffect component to the specified MultiMediaEffectNode.
	/// </summary>
	public override MediaEffect CreateEffect(MultiMediaEffectNode node, MediaEffectParams parameters)
	{
		PartQuadEffect effect = new PartQuadEffect(this, parameters);
		effect.Node = node;
		return effect;
	}
}
