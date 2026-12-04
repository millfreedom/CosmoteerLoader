using System.Collections.Generic;
using System.Numerics;
using Halfling;
using Halfling.Geometry;
using Halfling.Geometry.Containers;

/// <summary>
/// Contains geometric container extension methods.
/// </summary>
public static class Extensions
{
	/// <summary>
	/// Restricts enumeration to only the objects of the specified Geo enumeration.
	/// </summary>
	public static IEnumerable<TObj> GetObjects<TObj, TPos>(this IEnumerable<Geo<TObj, TPos>> geos) where TPos : IShape
	{
		foreach (Geo<TObj, TPos> geo2 in geos)
		{
			yield return geo2.Object;
		}
	}

	/// <summary>
	/// Restricts enumeration to only the positions of the specified Geo enumeration.
	/// </summary>
	public static IEnumerable<TPos> GetPositions<TObj, TPos>(this IEnumerable<Geo<TObj, TPos>> geos) where TPos : IShape
	{
		foreach (Geo<TObj, TPos> geo2 in geos)
		{
			yield return geo2.Position;
		}
	}

	/// <summary>
	/// Returns the result of clamping the specified value to within this range.
	/// </summary>
	public static T Clamp<T>(this Range<T> range, T value) where T : INumber<T>
	{
		return T.Clamp(value, range.Min, range.Max);
	}

	/// <summary>
	/// Returns whether a value is within the range.
	/// </summary>
	public static bool Contains<T>(this Range<T> range, T value) where T : INumber<T>
	{
		if (range.Min <= value)
		{
			return value <= range.Max;
		}
		return false;
	}
}
