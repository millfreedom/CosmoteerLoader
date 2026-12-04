using System;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// A <see cref="T:Cosmoteer.Simulation.HitEffects.HitEffectRules" /> that supports serialisation of ongoing effect instances and later resumption by a <see cref="T:Cosmoteer.Simulation.HitEffects.SimResumableEffectsManager" />.
/// </summary>
/// <typeparam name="TResumeData">The <see cref="T:Cosmoteer.Simulation.HitEffects.EffectResumeData" /> derived type containing relevant serializable resume data.</typeparam>
internal abstract class ResumableHitEffectRules<TResumeData> : HitEffectRules, IResumableHitEffectRules where TResumeData : EffectResumeData
{
	/// <summary>
	/// Resume a previously saved running instance of this hit effect using the specified <paramref name="data" />.
	/// </summary>
	public abstract void ResumeEffect(TResumeData data);

	/// <summary>
	/// Resume a previously saved running instance of this hit effect using the specified <paramref name="baseData" />, if it matches <typeparamref name="TResumeData" />.
	/// </summary>
	/// <exception cref="T:System.ArgumentException">The type of <paramref name="baseData" /> does not match <typeparamref name="TResumeData" />.</exception>
	void IResumableHitEffectRules.ResumeEffect(EffectResumeData baseData)
	{
		if (!(baseData is TResumeData data))
		{
			throw new ArgumentException($"Expected type {typeof(TResumeData)}, got type {baseData.GetType()}");
		}
		ResumeEffect(data);
	}
}
