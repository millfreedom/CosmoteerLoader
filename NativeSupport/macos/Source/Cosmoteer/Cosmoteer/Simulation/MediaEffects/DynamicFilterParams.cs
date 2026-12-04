using Halfling;
using Halfling.Audio;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Stores the rules for a dynamically-computed audio filter.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class DynamicFilterParams
{
	[Serialize]
	public FilterType FilterType;

	[Serialize]
	public int FromFrequency;

	[Serialize]
	public int ToFrequency;

	[Serialize(Optional = true)]
	public float FrequencyFactorExponent;

	[Serialize(Optional = true)]
	public float QFactor;

	/// <summary>
	/// Converts this DynamicFilterParams to a regular FilterParams using the specified filter factor.
	/// </summary>
	public FilterParams? ToFilterParams(float factor)
	{
		if (factor <= 0f)
		{
			return null;
		}
		FilterParams ret = default;
		ret.FilterType = FilterType;
		ret.Frequency = FromFrequency + (int)((float)(ToFrequency - FromFrequency) * Mathx.Pow(factor, FrequencyFactorExponent));
		ret.QFactor = QFactor * factor;
		return ret;
	}
}
