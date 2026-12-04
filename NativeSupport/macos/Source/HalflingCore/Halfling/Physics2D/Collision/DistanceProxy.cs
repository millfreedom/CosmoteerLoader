using System.Numerics;
using Halfling.Physics2D.Collision.Shapes;
using Halfling.Physics2D.Common;

namespace Halfling.Physics2D.Collision;

/// <summary>
/// A distance proxy is used by the GJK algorithm.
/// It encapsulates any shape.
/// </summary>
public struct DistanceProxy
{
	internal float Radius;

	internal Vertices Vertices;

	/// <summary>
	/// Initialize the proxy using the given shape. The shape
	/// must remain in scope while the proxy is in use.
	/// </summary>
	/// <param name="shape">The shape.</param>
	/// <param name="index">The index.</param>
	public void Reset(Shape shape, int index)
	{
		if (Vertices == null)
		{
			Vertices = new Vertices();
		}
		Vertices.Clear();
		switch (shape.ShapeType)
		{
		case ShapeType.Circle:
		{
			CircleShape circle = (CircleShape)shape;
			Vertices.Add(circle.Position);
			Radius = circle.Radius;
			break;
		}
		case ShapeType.Polygon:
		{
			PolygonShape polygon = (PolygonShape)shape;
			for (int i = 0; i < polygon.Vertices.Count; i++)
			{
				Vertices.Add(polygon.Vertices[i]);
			}
			Radius = polygon.Radius;
			break;
		}
		case ShapeType.Chain:
		{
			ChainShape chain = (ChainShape)shape;
			Vertices.Add(chain.Vertices[index]);
			Vertices.Add((index + 1 < chain.Vertices.Count) ? chain.Vertices[index + 1] : chain.Vertices[0]);
			Radius = chain.Radius;
			break;
		}
		case ShapeType.Edge:
		{
			EdgeShape edge = (EdgeShape)shape;
			Vertices.Add(edge.Vertex1);
			Vertices.Add(edge.Vertex2);
			Radius = edge.Radius;
			break;
		}
		default:
			Radius = 0f;
			break;
		}
	}

	/// <summary>
	/// Get the supporting vertex index in the given direction.
	/// </summary>
	/// <param name="direction">The direction.</param>
	/// <returns></returns>
	public int GetSupport(Vector2 direction)
	{
		int bestIndex = 0;
		float bestValue = Vector2.Dot(Vertices[0], direction);
		for (int i = 1; i < Vertices.Count; i++)
		{
			float value = Vector2.Dot(Vertices[i], direction);
			if (value > bestValue)
			{
				bestIndex = i;
				bestValue = value;
			}
		}
		return bestIndex;
	}

	/// <summary>
	/// Get the supporting vertex in the given direction.
	/// </summary>
	/// <param name="direction">The direction.</param>
	/// <returns></returns>
	public Vector2 GetSupportVertex(Vector2 direction)
	{
		int bestIndex = 0;
		float bestValue = Vector2.Dot(Vertices[0], direction);
		for (int i = 1; i < Vertices.Count; i++)
		{
			float value = Vector2.Dot(Vertices[i], direction);
			if (value > bestValue)
			{
				bestIndex = i;
				bestValue = value;
			}
		}
		return Vertices[bestIndex];
	}
}
