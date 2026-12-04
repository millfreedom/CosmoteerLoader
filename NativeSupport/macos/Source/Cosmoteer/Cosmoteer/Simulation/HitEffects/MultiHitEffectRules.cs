using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Stores rules for an in-game hit effect that may contain multiple sub-effects of different types.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[TrackMultipleReferences]
internal class MultiHitEffectRules
{
	[Serialize(Alias = "")]
	[PortableHash]
	public HitEffectRules[] Effects;

	/// <summary>
	/// Applies this hit effect to the game simulation.
	/// </summary>
	public void DoEffect(HitEffectParams effectParams)
	{
		HitEffectRules[] effects = Effects;
		foreach (HitEffectRules hitEffect in effects)
		{
			hitEffect.DoEffect(effectParams);
		}
	}
}
