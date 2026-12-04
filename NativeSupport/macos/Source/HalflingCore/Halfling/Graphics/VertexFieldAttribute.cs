using System;

namespace Halfling.Graphics;

/// <summary>
/// Must be applied to the fields of a custom vertex structure to define the input semantics of the fields.
/// </summary>
[AttributeUsage(AttributeTargets.Field)]
public class VertexFieldAttribute : Attribute
{
	/// <summary>
	/// Gets the general class of input semantic of the vertex field.
	/// </summary>
	public Semantic Semantic { get; }

	/// <summary>
	/// Gets the index within the semantic class of the vertex field.
	/// </summary>
	public byte SemanticIndex { get; }

	/// <summary>
	/// Creates a VertexFieldAttribute.
	/// </summary>
	public VertexFieldAttribute(Semantic semantic, byte semanticIndex = 0)
	{
		Semantic = semantic;
		SemanticIndex = semanticIndex;
	}
}
