using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Stores rules for an in-game media effect that may contain multiple sub-effects of different types.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[TrackMultipleReferences]
internal class MultiMediaEffectRules
{
	[Serialize(Alias = "")]
	public MediaEffectRules[] Effects;
}
