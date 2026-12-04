using Halfling.Serialization;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Provides the required interface for a <see cref="T:Cosmoteer.Simulation.HitEffects.HitEffectRules" /> to be resumed by a <see cref="T:Cosmoteer.Simulation.HitEffects.SimResumableEffectsManager" />.
/// </summary>
[SerialBaseType(Explicit = true, TypeFieldName = "Type", ValueFieldName = "")]
internal interface IResumableHitEffectRules
{
	int ID { get; }

	void ResumeEffect(EffectResumeData data);
}
