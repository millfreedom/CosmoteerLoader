using System;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Applies a different set of hit effects depending on a randomly-weighted chance.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Random")]
[ReflectivePortableHashing(Explicit = true)]
internal class RandomHitEffectRules : HitEffectRules
{
	/// <summary>
	/// A specific effect that can be picked at random.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class RandomEffect
	{
		[Serialize(Optional = true)]
		[PortableHash]
		public float RandomWeight = 1f;

		[Serialize]
		[PortableHash]
		public MultiHitEffectRules HitEffects;

		/// <summary>
		/// Applies this random effect to the game simulation.
		/// </summary>
		public void DoEffect(HitEffectParams effectParams)
		{
			if (effectParams == null)
			{
				throw new ArgumentNullException("effectParams");
			}
			HitEffects.DoEffect(effectParams);
		}
	}

	[Serialize]
	[PortableHash]
	public RandomEffect[] RandomOptions;

	private readonly FloatRouletteWheel<RandomEffect> _randomOptions;

	[GenericConstructor]
	private RandomHitEffectRules(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		_randomOptions = new FloatRouletteWheel<RandomEffect>();
		RandomEffect[] randomOptions = RandomOptions;
		foreach (RandomEffect effect in randomOptions)
		{
			_randomOptions.Add(effect, effect.RandomWeight);
		}
	}

	/// <summary>
	/// Applies this hit effect to the game simulation.
	/// </summary>
	public override void DoEffect(HitEffectParams effectParams)
	{
		_randomOptions.PickRandom(effectParams.Sim.Rand).Object.DoEffect(effectParams);
	}
}
