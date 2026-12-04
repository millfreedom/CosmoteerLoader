using System;
using System.Numerics;
using Halfling.Physics2D.Common;

namespace Halfling.Physics2D.Collision.Shapes;

/// <summary>
/// A chain shape is a free form sequence of line segments.
/// The chain has two-sided collision, so you can use inside and outside collision.
/// Therefore, you may use any winding order.
/// Connectivity information is used to create smooth collisions.
/// WARNING: The chain will not collide properly if there are self-intersections.
/// </summary>
public class ChainShape : Shape
{
	/// <summary>
	/// The vertices. These are not owned/freed by the chain Shape.
	/// </summary>
	public Vertices Vertices;

	private Vector2 _prevVertex;

	private Vector2 _nextVertex;

	private bool _hasPrevVertex;

	private bool _hasNextVertex;

	private static EdgeShape _edgeShape = new EdgeShape();

	public override int ChildCount => Vertices.Count - 1;

	/// <summary>
	/// Establish connectivity to a vertex that precedes the first vertex.
	/// Don't call this for loops.
	/// </summary>
	public Vector2 PrevVertex
	{
		get
		{
			return _prevVertex;
		}
		set
		{
			_prevVertex = value;
			_hasPrevVertex = true;
		}
	}

	/// <summary>
	/// Establish connectivity to a vertex that follows the last vertex.
	/// Don't call this for loops.
	/// </summary>
	public Vector2 NextVertex
	{
		get
		{
			return _nextVertex;
		}
		set
		{
			_nextVertex = value;
			_hasNextVertex = true;
		}
	}

	/// <summary>
	/// Constructor for ChainShape. By default have 0 in density.
	/// </summary>
	public ChainShape()
		: base(0f)
	{
		ShapeType = ShapeType.Chain;
		_radius = Settings.PolygonRadius;
	}

	/// <summary>
	/// Create a new chainshape from the vertices.
	/// </summary>
	/// <param name="vertices">The vertices to use. Must contain 2 or more vertices.</param>
	/// <param name="createLoop">Set to true to create a closed loop. It connects the first vertice to the last, and automatically adjusts connectivity to create smooth collisions along the chain.</param>
	public ChainShape(Vertices vertices, bool createLoop = false)
		: base(0f)
	{
		ShapeType = ShapeType.Chain;
		_radius = Settings.PolygonRadius;
		for (int i = 1; i < vertices.Count; i++)
		{
			Vector2 v1 = vertices[i - 1];
			Vector2 v2 = vertices[i];
		}
		Vertices = new Vertices(vertices);
		if (createLoop)
		{
			Vertices.Add(vertices[0]);
			PrevVertex = Vertices[Vertices.Count - 2];
			NextVertex = Vertices[1];
		}
	}

	/// <summary>
	/// This method has been optimized to reduce garbage.
	/// </summary>
	/// <param name="edge">The cached edge to set properties on.</param>
	/// <param name="index">The index.</param>
	internal void GetChildEdge(EdgeShape edge, int index)
	{
		edge.ShapeType = ShapeType.Edge;
		edge._radius = _radius;
		edge.Vertex1 = Vertices[index];
		edge.Vertex2 = Vertices[index + 1];
		if (index > 0)
		{
			edge.Vertex0 = Vertices[index - 1];
			edge.HasVertex0 = true;
		}
		else
		{
			edge.Vertex0 = _prevVertex;
			edge.HasVertex0 = _hasPrevVertex;
		}
		if (index < Vertices.Count - 2)
		{
			edge.Vertex3 = Vertices[index + 2];
			edge.HasVertex3 = true;
		}
		else
		{
			edge.Vertex3 = _nextVertex;
			edge.HasVertex3 = _hasNextVertex;
		}
	}

	/// <summary>
	/// Get a child edge.
	/// </summary>
	/// <param name="index">The index.</param>
	public EdgeShape GetChildEdge(int index)
	{
		EdgeShape edgeShape = new EdgeShape();
		GetChildEdge(edgeShape, index);
		return edgeShape;
	}

	public override bool TestPoint(ref Transform transform, ref Vector2 point)
	{
		return false;
	}

	public override bool RayCast(out RayCastOutput output, ref RayCastInput input, ref Transform transform, int childIndex)
	{
		if (input.Radius > 0f)
		{
			throw new NotSupportedException("Raycasts with radius > 0 are not yet supported for edge shapes.");
		}
		int i2 = childIndex + 1;
		if (i2 == Vertices.Count)
		{
			i2 = 0;
		}
		_edgeShape.Vertex1 = Vertices[childIndex];
		_edgeShape.Vertex2 = Vertices[i2];
		return _edgeShape.RayCast(out output, ref input, ref transform, 0);
	}

	public override void ComputeAABB(out AABB aabb, ref Transform transform, int childIndex)
	{
		int i2 = childIndex + 1;
		if (i2 == Vertices.Count)
		{
			i2 = 0;
		}
		Vector2 v1 = Transform.Multiply(Vertices[childIndex], ref transform);
		Vector2 v2 = Transform.Multiply(Vertices[i2], ref transform);
		aabb.LowerBound = Vector2.Min(v1, v2);
		aabb.UpperBound = Vector2.Max(v1, v2);
	}

	protected override void ComputeProperties()
	{
	}

	public override float ComputeSubmergedArea(ref Vector2 normal, float offset, ref Transform xf, out Vector2 sc)
	{
		sc = Vector2.Zero;
		return 0f;
	}

	/// <summary>
	/// Compare the chain to another chain
	/// </summary>
	/// <param name="shape">The other chain</param>
	/// <returns>True if the two chain shapes are the same</returns>
	public bool CompareTo(ChainShape shape)
	{
		if (Vertices.Count != shape.Vertices.Count)
		{
			return false;
		}
		for (int i = 0; i < Vertices.Count; i++)
		{
			if (Vertices[i] != shape.Vertices[i])
			{
				return false;
			}
		}
		if (PrevVertex == shape.PrevVertex)
		{
			return NextVertex == shape.NextVertex;
		}
		return false;
	}

	public override Shape Clone()
	{
		ChainShape clone = new ChainShape();
		clone.ShapeType = ShapeType;
		clone._density = _density;
		clone._radius = _radius;
		clone.PrevVertex = _prevVertex;
		clone.NextVertex = _nextVertex;
		clone._hasNextVertex = _hasNextVertex;
		clone._hasPrevVertex = _hasPrevVertex;
		clone.Vertices = new Vertices(Vertices);
		clone.MassData = MassData;
		return clone;
	}
}
