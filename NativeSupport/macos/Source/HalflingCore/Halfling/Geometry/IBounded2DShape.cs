namespace Halfling.Geometry;

/// <summary>
/// Exposes methods that allow 2-dimensional shapes to be compared to each other and exposes properties to retrieve boundaries of a shape.
/// </summary>
public interface IBounded2DShape : I2DShape, IShape, IShapeMethods<IShape>, IShapeMethods<I2DShape>, IShapeMethods<Circle>, IShapeMethods<Line>, IShapeMethods<Ray>, IShapeMethods<Rect>, IShapeMethods<RotRect>, IShapeMethods<Sector>, IShapeMethods<Segment>, IShapeMethods<Vector2>, IShapeCardinalMethods, IBounded2D, IShapeMethods<IBounded2DShape>
{
}
