namespace Halfling.Graphics;

/// <summary>
/// Specifies the underlying graphics primitives used to render a custom struct.
/// </summary>
public enum UnderlyingPrimitiveType
{
	/// <summary>
	/// The custom primitive is composed of 1 or more sequential point vertices.
	/// </summary>
	Points,
	/// <summary>
	/// The custom primitive is composed of 1 or more sequential line segments, each composed of 2 vertices.
	/// </summary>
	Lines,
	/// <summary>
	/// The custom primitive is composed of 1 or more sequential triangles, each composed of 3 vertices.
	/// </summary>
	Triangles
}
