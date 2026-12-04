using Halfling.Serialization;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Base class for the serialized data of a <see cref="T:Cosmoteer.Simulation.HitEffects.ResumableHitEffectRules`1" />.
/// </summary>
[SerialBaseType(Explicit = true, TypeFieldName = "Type", ValueFieldName = "")]
internal class EffectResumeData(HitEffectParams effectParams)
{
	public HitEffectParams EffectParams = effectParams;
}
