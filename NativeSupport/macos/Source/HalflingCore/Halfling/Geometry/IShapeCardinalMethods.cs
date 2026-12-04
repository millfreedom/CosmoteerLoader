namespace Halfling.Geometry;

/// <summary>
/// Exposes methods that allow a shape to indicate whether it is to the left, right, above, or below specific axes.
/// </summary>
public interface IShapeCardinalMethods
{
	/// <summary>
	/// Returns whether this shape is entirely to the left of the specified x coordinate.
	/// </summary>
	bool IsLeftOf(float x);

	/// <summary>
	/// Returns whether this shape is entirely to the right of the specified x coordinate.
	/// </summary>
	bool IsRightOf(float x);

	/// <summary>
	/// Returns whether this shape is entirely above the specified y coordinate.
	/// </summary>
	bool IsAbove(float y);

	/// <summary>
	/// Returns whether this shape is entirely below the specified y coordinate.
	/// </summary>
	bool IsBelow(float y);
}
