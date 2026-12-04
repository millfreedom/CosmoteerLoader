using System.Numerics;
using Cosmoteer.Simulation.HitEffects;
using Halfling;
using Halfling.Random;

namespace Cosmoteer.Ships;

internal static class Extensions
{
	public static T Evaluate<TModifiable, T>(this Range<TModifiable> range, HitEffectParams effectParams, Rand r) where TModifiable : ModifiableValue<T> where T : struct, IMinMaxValue<T>, IAdditionOperators<T, T, T>, ISubtractionOperators<T, T, T>, IMultiplyOperators<T, float, T>
	{
		if (!range.IsRanged)
		{
			return range.Min.GetValue(effectParams);
		}
		T min = range.Min.GetValue(effectParams);
		T max = range.Max.GetValue(effectParams);
		return Mathx.Lerp(min, max, r.Single());
	}

	public static int Evaluate(this Range<ModifiableInt> range, HitEffectParams effectParams, Rand r)
	{
		if (!range.IsRanged)
		{
			return range.Min.GetValue(effectParams);
		}
		int min = range.Min.GetValue(effectParams);
		int max = range.Max.GetValue(effectParams);
		return Mathx.Lerp(min, max, r.Single());
	}
}
