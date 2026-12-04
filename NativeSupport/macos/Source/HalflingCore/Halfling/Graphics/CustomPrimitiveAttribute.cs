using System;

namespace Halfling.Graphics;

/// <summary>
/// Must be applied to a custom primitive struct to describe how it should be rendered.
/// </summary>
[AttributeUsage(AttributeTargets.Struct)]
public class CustomPrimitiveAttribute : Attribute
{
	/// <summary>
	/// Gets the underlying graphics primitives used to render the primitive.
	/// </summary>
	public UnderlyingPrimitiveType UnderlyingType { get; }

	/// <summary>
	/// Gets the number of underlying graphics primitives used to render the primitive.
	/// </summary>
	public int UnderlyingCount { get; }

	/// <summary>
	/// Gets the type of object used for each vertex.
	/// </summary>
	public Type VertexType { get; }

	/// <summary>
	/// Gets the 0-based indexes mapping vertexes to vertex data.
	/// </summary>
	public ushort[] IndexPattern { get; }

	/// <summary>
	/// Creates a CustomPrimitiveAttribute.
	/// </summary>
	public CustomPrimitiveAttribute(UnderlyingPrimitiveType underlyingType, int underlyingCount, Type vertexType, ushort[] indexPattern)
	{
		if (indexPattern == null)
		{
			throw new ArgumentNullException("indexPattern");
		}
		UnderlyingType = underlyingType;
		UnderlyingCount = underlyingCount;
		VertexType = vertexType;
		IndexPattern = indexPattern;
	}
}
