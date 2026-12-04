using Cosmoteer.Ships;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// The base class for in-simulation special effect rules.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, ValueFieldName = "")]
internal abstract class MediaEffectRules
{
	[Serialize(Optional = true)]
	public ModifiableTime Delay = 0f;

	[Serialize(Optional = true)]
	public bool IgnoreIntensity;

	/// <summary>
	/// Creates and adds a MediaEffect component to the specified MultiMediaEffectNode.
	/// </summary>
	public abstract MediaEffect CreateEffect(MultiMediaEffectNode node, MediaEffectParams parameters);
}
