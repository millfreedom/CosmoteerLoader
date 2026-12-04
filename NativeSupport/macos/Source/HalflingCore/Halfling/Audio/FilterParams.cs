using System;
using Halfling.Developer.Editing;
using Halfling.Serialization;

namespace Halfling.Audio;

/// <summary>
/// Contains parameters that specify how a sound instance or audio group should be filtered.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public struct FilterParams : IEquatable<FilterParams>
{
	/// <summary>
	/// Specifies whether and how frequencies of audio will be filtered.
	/// </summary>
	[Serialize]
	public FilterType FilterType;

	/// <summary>
	/// Specifies the cutoff frequency used by the filter.
	/// </summary>
	[Ranged(0.0, 7350.0, HasSlider = true, SliderInterval = 1.0)]
	[Serialize]
	public int Frequency;

	/// <summary>
	/// Specifies the Q factor used by the filter.
	/// This value controls how rapidly the audio will be reduced.
	/// It is not used by the LowPass or HighPass filters.
	/// </summary>
	[Ranged(0.0, 100.0, HasSlider = true)]
	[Serialize(Optional = true)]
	public float QFactor;

	/// <summary>
	/// Initializes a new FilterParams struct with the specified parameters.
	/// </summary>
	/// <param name="filterType">Whether and how frequencies of audio will be filtered.</param>
	/// <param name="frequency">The cutoff frequency used by the filter.</param>
	/// <param name="qFactor">The Q factor used by the filter.</param>
	public FilterParams(FilterType filterType, int frequency, float qFactor)
	{
		FilterType = filterType;
		Frequency = frequency;
		QFactor = qFactor;
	}

	/// <summary>
	/// Returns a FilterParams that will reduce audio above the specified frequency.
	/// </summary>
	public static FilterParams LowPass(int frequency)
	{
		return new FilterParams(FilterType.LowPass, frequency, 0f);
	}

	/// <summary>
	/// Returns a FilterParams that will reduce audio above the specified frequency and amplify audio near the frequency.
	/// </summary>
	public static FilterParams LowPassAmplify(int frequency, float qFactor)
	{
		return new FilterParams(FilterType.LowPassAmplify, frequency, qFactor);
	}

	/// <summary>
	/// Returns a FilterParams that will reduce audio below the specified frequency.
	/// </summary>
	public static FilterParams HighPass(int frequency)
	{
		return new FilterParams(FilterType.HighPass, frequency, 0f);
	}

	/// <summary>
	/// Returns a FilterParams that will reduce audio below the specified frequency and amplify audio near the frequency.
	/// </summary>
	public static FilterParams HighPassAmplify(int frequency, float qFactor)
	{
		return new FilterParams(FilterType.HighPassAmplify, frequency, qFactor);
	}

	/// <summary>
	/// Returns a FilterParams that will reduce audio far from the specified frequency and amplify audio near the frequency.
	/// </summary>
	public static FilterParams BandPassAmplify(int frequency, float qFactor)
	{
		return new FilterParams(FilterType.BandPassAmplify, frequency, qFactor);
	}

	/// <summary>
	/// Returns a FilterParams that will reduce audio near the specified frequency.
	/// </summary>
	public static FilterParams Notch(int frequency, float qFactor)
	{
		return new FilterParams(FilterType.Notch, frequency, qFactor);
	}

	/// <summary>
	/// Returns whether this FilterParams is equal to the specified FilterParams.
	/// </summary>
	public readonly bool Equals(FilterParams other)
	{
		if (FilterType == other.FilterType && Frequency.Equals(other.Frequency))
		{
			return QFactor.Equals(other.QFactor);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this FilterParams is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is FilterParams fp)
		{
			return Equals(fp);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this FilterParams.
	/// </summary>
	public override readonly int GetHashCode()
	{
		int hashCode = (int)FilterType;
		hashCode = (hashCode * 397) ^ Frequency.GetHashCode();
		return (hashCode * 397) ^ QFactor.GetHashCode();
	}

	/// <summary>
	/// Returns whether the specified FilterParams structs are equal.
	/// </summary>
	public static bool operator ==(FilterParams fp1, FilterParams fp2)
	{
		return fp1.Equals(fp2);
	}

	/// <summary>
	/// Returns whether the specified FilterParams structs are not equal.
	/// </summary>
	public static bool operator !=(FilterParams fp1, FilterParams fp2)
	{
		return !fp1.Equals(fp2);
	}
}
