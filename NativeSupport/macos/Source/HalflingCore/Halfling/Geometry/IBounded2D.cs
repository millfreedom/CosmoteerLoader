namespace Halfling.Geometry;

/// <summary>
/// Exposes properties that allow the bounds of a 2-dimensional shape to be retrieved.
/// </summary>
public interface IBounded2D
{
	/// <summary>
	/// Returns the smallest possible Rect that contains this shape.
	/// </summary>
	Rect BoundingRect { get; }
}
