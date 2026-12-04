using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Applies a different set of media effects depending on a randomly-weighted chance.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Random")]
internal class RandomMediaEffectRules : MediaEffectRules
{
	/// <summary>
	/// A specific effect that can be picked at random.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	public class EffectSet
	{
		[Serialize(Optional = true)]
		public float RandomWeight = 1f;

		[Serialize]
		public MultiMediaEffectRules MediaEffects;
	}

	[Serialize]
	public EffectSet[] RandomOptions;

	[Serialize(Optional = true)]
	public bool Deterministic;

	/// <summary>
	/// Creates and adds a MediaEffect component to the specified MultiMediaEffectNode.
	/// </summary>
	public override MediaEffect CreateEffect(MultiMediaEffectNode node, MediaEffectParams parameters)
	{
		RandomMediaEffect effect = new RandomMediaEffect(this, node, parameters);
		effect.Node = node;
		return effect;
	}
}
