namespace Halfling.Geometry;

/// <summary>
/// Contains methods for comparing a shape to another shape of a generic type.
/// </summary>
public interface IShapeMethods<T>
{
	/// <summary>
	/// Returns whether this shape contains the specified shape.
	/// </summary>
	bool Contains(in T s);

	/// <summary>
	/// Returns whether this shape is contained by the specified shape.
	/// </summary>
	bool ContainedBy(in T s);

	/// <summary>
	/// Returns whether this shape intersects with the specified shape.
	/// </summary>
	bool IntersectsWith(in T s);

	/// <summary>
	/// Returns the intersection between this shape and the specified shape, or null if none was found.
	/// </summary>
	/// <returns>Null if there is no intersection.</returns>
	IShape? FindIntersection(in T s);

	/// <summary>
	/// Returns the distance from this shape to the specified shape.
	/// </summary>
	float DistanceTo(in T s);

	/// <summary>
	/// Returns the distance squared from this shape to the specified shape.
	/// This can sometimes be faster than finding the regular distance to a shape.
	/// </summary>
	float DistanceSquaredTo(in T s);
}
