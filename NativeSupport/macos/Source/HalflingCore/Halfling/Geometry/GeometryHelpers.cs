using System;
using System.Runtime.CompilerServices;

namespace Halfling.Geometry;

/// <summary>
/// Contains various helper methods for implementing geometry types.
/// </summary>
public static class GeometryHelpers
{
	/// <summary>
	/// Returns whether 'thisShape' contains shape 's'.
	/// This is performed without any boxing of 'thisShape'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool Contains<T>(T thisShape, IShape s) where T : I2DShape
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		if (!(s is Vector2 point))
		{
			if (!(s is Rect rect))
			{
				if (!(s is RotRect rotRect))
				{
					if (!(s is Circle circle))
					{
						if (!(s is Line line))
						{
							if (!(s is Ray ray))
							{
								if (!(s is Segment segment))
								{
									if (s is Sector sector)
									{
										return thisShape.Contains(in sector);
									}
									throw new NotSupportedException();
								}
								return thisShape.Contains(in segment);
							}
							return thisShape.Contains(in ray);
						}
						return thisShape.Contains(in line);
					}
					return thisShape.Contains(in circle);
				}
				return thisShape.Contains(in rotRect);
			}
			return thisShape.Contains(in rect);
		}
		return thisShape.Contains(in point);
	}

	/// <summary>
	/// Returns whether 'thisShape' is contained by shape 's'.
	/// This is performed without any boxing of 'thisShape'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool ContainedBy<T>(T thisShape, IShape s) where T : I2DShape
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		if (!(s is Vector2 point))
		{
			if (!(s is Rect rect))
			{
				if (!(s is RotRect rotRect))
				{
					if (!(s is Circle circle))
					{
						if (!(s is Line line))
						{
							if (!(s is Ray ray))
							{
								if (!(s is Segment segment))
								{
									if (s is Sector sector)
									{
										return thisShape.ContainedBy(in sector);
									}
									throw new NotSupportedException();
								}
								return thisShape.ContainedBy(in segment);
							}
							return thisShape.ContainedBy(in ray);
						}
						return thisShape.ContainedBy(in line);
					}
					return thisShape.ContainedBy(in circle);
				}
				return thisShape.ContainedBy(in rotRect);
			}
			return thisShape.ContainedBy(in rect);
		}
		return thisShape.ContainedBy(in point);
	}

	/// <summary>
	/// Returns whether 'thisShape' intersects with shape 's'.
	/// This is performed without any boxing of 'thisShape'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool IntersectsWith<T>(T thisShape, IShape s) where T : I2DShape
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		if (!(s is Vector2 point))
		{
			if (!(s is Rect rect))
			{
				if (!(s is RotRect rotRect))
				{
					if (!(s is Circle circle))
					{
						if (!(s is Line line))
						{
							if (!(s is Ray ray))
							{
								if (!(s is Segment segment))
								{
									if (s is Sector sector)
									{
										return thisShape.IntersectsWith(in sector);
									}
									throw new NotSupportedException();
								}
								return thisShape.IntersectsWith(in segment);
							}
							return thisShape.IntersectsWith(in ray);
						}
						return thisShape.IntersectsWith(in line);
					}
					return thisShape.IntersectsWith(in circle);
				}
				return thisShape.IntersectsWith(in rotRect);
			}
			return thisShape.IntersectsWith(in rect);
		}
		return thisShape.IntersectsWith(in point);
	}

	/// <summary>
	/// Returns the shape resulting from the intersection between 'thisShape' and shape 's',
	/// or null if none was found.
	/// This is performed without any boxing of 'thisShape'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IShape? FindIntersection<T>(T thisShape, IShape s) where T : I2DShape
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		if (!(s is Vector2 point))
		{
			if (!(s is Rect rect))
			{
				if (!(s is RotRect rotRect))
				{
					if (!(s is Circle circle))
					{
						if (!(s is Line line))
						{
							if (!(s is Ray ray))
							{
								if (!(s is Segment segment))
								{
									if (s is Sector sector)
									{
										return thisShape.FindIntersection(in sector);
									}
									throw new NotSupportedException();
								}
								return thisShape.FindIntersection(in segment);
							}
							return thisShape.FindIntersection(in ray);
						}
						return thisShape.FindIntersection(in line);
					}
					return thisShape.FindIntersection(in circle);
				}
				return thisShape.FindIntersection(in rotRect);
			}
			return thisShape.FindIntersection(in rect);
		}
		return thisShape.FindIntersection(in point);
	}

	/// <summary>
	/// Returns the distance from 'thisShape' to shape 's'.
	/// This is performed without any boxing of 'thisShape'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float DistanceTo<T>(T thisShape, IShape s) where T : I2DShape
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		if (!(s is Vector2 point))
		{
			if (!(s is Rect rect))
			{
				if (!(s is RotRect rotRect))
				{
					if (!(s is Circle circle))
					{
						if (!(s is Line line))
						{
							if (!(s is Ray ray))
							{
								if (!(s is Segment segment))
								{
									if (s is Sector sector)
									{
										return thisShape.DistanceTo(in sector);
									}
									throw new NotSupportedException();
								}
								return thisShape.DistanceTo(in segment);
							}
							return thisShape.DistanceTo(in ray);
						}
						return thisShape.DistanceTo(in line);
					}
					return thisShape.DistanceTo(in circle);
				}
				return thisShape.DistanceTo(in rotRect);
			}
			return thisShape.DistanceTo(in rect);
		}
		return thisShape.DistanceTo(in point);
	}

	/// <summary>
	/// Returns the distance squared from 'thisShape' to shape 's'.
	/// This is performed without any boxing of 'thisShape'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float DistanceSquaredTo<T>(T thisShape, IShape s) where T : I2DShape
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		if (!(s is Vector2 point))
		{
			if (!(s is Rect rect))
			{
				if (!(s is RotRect rotRect))
				{
					if (!(s is Circle circle))
					{
						if (!(s is Line line))
						{
							if (!(s is Ray ray))
							{
								if (!(s is Segment segment))
								{
									if (s is Sector sector)
									{
										return thisShape.DistanceSquaredTo(in sector);
									}
									throw new NotSupportedException();
								}
								return thisShape.DistanceSquaredTo(in segment);
							}
							return thisShape.DistanceSquaredTo(in ray);
						}
						return thisShape.DistanceSquaredTo(in line);
					}
					return thisShape.DistanceSquaredTo(in circle);
				}
				return thisShape.DistanceSquaredTo(in rotRect);
			}
			return thisShape.DistanceSquaredTo(in rect);
		}
		return thisShape.DistanceSquaredTo(in point);
	}

	/// <summary>
	/// Returns whether 'value' is strictly greater than (if 'exclusive' is true) or at least
	/// (if 'exclusive' is false) the 'target'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool GreaterThan(float value, float target, bool exclusive)
	{
		if (exclusive)
		{
			return value > target;
		}
		return value >= target;
	}

	/// <summary>
	/// Returns whether 'value' is strictly less than (if 'exclusive' is true) or at most
	/// (if 'exclusive' is false) the 'target'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool LessThan(float value, float target, bool exclusive)
	{
		if (exclusive)
		{
			return value < target;
		}
		return value <= target;
	}

	/// <summary>
	/// Returns whether two lines defined by point coordinates intersect with each other.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool LinesIntersect(in Vector2 line1Point1, in Vector2 line1Point2, in Vector2 line2Point1, in Vector2 line2Point2)
	{
		float denom = (line2Point2.Y - line2Point1.Y) * (line1Point2.X - line1Point1.X) - (line2Point2.X - line2Point1.X) * (line1Point2.Y - line1Point1.Y);
		return denom != 0f;
	}

	/// <summary>
	/// Calculates the intersection between two lines defined by point coordinates.
	/// </summary>
	/// <param name="line1T">The point of intersection on line 1 as a T lerp value between line1Point1 and line1Point2.</param>
	/// <returns>False if there is no intersection.</returns>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool TryGetLineIntersectionT(in Vector2 line1Point1, in Vector2 line1Point2, in Vector2 line2Point1, in Vector2 line2Point2, out float line1T)
	{
		float line2YDelta = line2Point2.Y - line2Point1.Y;
		float line1XDelta = line1Point2.X - line1Point1.X;
		float line2XDelta = line2Point2.X - line2Point1.X;
		float line1YDelta = line1Point2.Y - line1Point1.Y;
		float denom = line2YDelta * line1XDelta - line2XDelta * line1YDelta;
		if (denom == 0f)
		{
			Unsafe.SkipInit<float>(out line1T);
			return false;
		}
		float line12YDelta = line1Point1.Y - line2Point1.Y;
		float line12XDelta = line1Point1.X - line2Point1.X;
		float line1Numer = line2XDelta * line12YDelta - line2YDelta * line12XDelta;
		line1T = line1Numer / denom;
		return true;
	}

	/// <summary>
	/// Calculates the intersection between two lines defined by point coordinates.
	/// </summary>
	/// <param name="line1T">The point of intersection on line 1 as a T lerp value between line1Point1 and line1Point2.</param>
	/// <param name="line2T">The point of intersection on line 2 as a T lerp value between line2Point1 and line2Point2.</param>
	/// <returns>False if there is no intersection.</returns>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool TryGetLineIntersectionT(in Vector2 line1Point1, in Vector2 line1Point2, in Vector2 line2Point1, in Vector2 line2Point2, out float line1T, out float line2T)
	{
		float line2YDelta = line2Point2.Y - line2Point1.Y;
		float line1XDelta = line1Point2.X - line1Point1.X;
		float line2XDelta = line2Point2.X - line2Point1.X;
		float line1YDelta = line1Point2.Y - line1Point1.Y;
		float denom = line2YDelta * line1XDelta - line2XDelta * line1YDelta;
		if (denom == 0f)
		{
			Unsafe.SkipInit<float>(out line1T);
			Unsafe.SkipInit<float>(out line2T);
			return false;
		}
		float line12YDelta = line1Point1.Y - line2Point1.Y;
		float line12XDelta = line1Point1.X - line2Point1.X;
		float line1Numerator = line2XDelta * line12YDelta - line2YDelta * line12XDelta;
		float line2Numerator = line1XDelta * line12YDelta - line1YDelta * line12XDelta;
		line1T = line1Numerator / denom;
		line2T = line2Numerator / denom;
		return true;
	}

	/// <summary>
	/// Calculates the point on a line defined by point coordinates that is closest to a third point.
	/// </summary>
	/// <returns>The point on the line closest to 'point' as a T lerp value between linePoint1 and linePoint2.</returns>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float GetClosestLinePointT(in Vector2 linePoint1, in Vector2 linePoint2, Vector2 point)
	{
		float numer = (point.X - linePoint1.X) * (linePoint2.X - linePoint1.X) + (point.Y - linePoint1.Y) * (linePoint2.Y - linePoint1.Y);
		float denom = (linePoint2 - linePoint1).LengthSquared;
		return numer / denom;
	}
}
