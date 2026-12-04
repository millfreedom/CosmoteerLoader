using System;
using Halfling.Geometry;
using Halfling.Random;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Exposes methods that need to be implemented for custom media effect shapes.
/// </summary>
internal interface ICustomEffectShape
{
	/// <summary>
	/// Returns whether this custom effect shape intersects with the specified RotRect.
	/// </summary>
	bool IntersectsWith(RotRect rr);

	/// <summary>
	/// Returns whether this custom effect shape intersects with the specified Circle.
	/// </summary>
	bool IntersectsWith(Circle c);

	/// <summary>
	/// Returns the point on this custom shape that is closest to the specified point.
	/// </summary>
	Vector2 FindClosestPoint(Vector2 point);

	/// <summary>
	/// Returns a random point within this shape.
	/// </summary>
	Vector2 GetRandomPoint(Rand rand);

	/// <summary>
	/// Returns a random point within this shape and an associated value for that point.
	/// </summary>
	(Vector2 Point, float Value) GetRandomPointAndValue(Rand rand)
	{
		return (Point: GetRandomPoint(rand), Value: 1f);
	}

	/// <summary>
	/// Returns the world-relative point at which the shape ends.
	/// </summary>
	Vector2 GetEndPoint()
	{
		throw new NotSupportedException();
	}
}
