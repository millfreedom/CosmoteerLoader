using System;
using System.Numerics;
using Complex = Halfling.Physics2D.Common.Maths.Complex;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Common.Maths;

namespace Halfling.Physics2D.Collision.Shapes;

/// <summary>
/// A line segment (edge) shape. These can be connected in chains or loops
/// to other edge shapes.
/// The connectivity information is used to ensure correct contact normals.
/// </summary>
public class EdgeShape : Shape
{
	/// <summary>
	/// Edge start vertex
	/// </summary>
	internal Vector2 _vertex1;

	/// <summary>
	/// Edge end vertex
	/// </summary>
	internal Vector2 _vertex2;

	public override int ChildCount => 1;

	/// <summary>
	/// Is true if the edge is connected to an adjacent vertex before vertex 1.
	/// </summary>
	public bool HasVertex0 { get; set; }

	/// <summary>
	/// Is true if the edge is connected to an adjacent vertex after vertex2.
	/// </summary>
	public bool HasVertex3 { get; set; }

	/// <summary>
	/// Optional adjacent vertices. These are used for smooth collision.
	/// </summary>
	public Vector2 Vertex0 { get; set; }

	/// <summary>
	/// Optional adjacent vertices. These are used for smooth collision.
	/// </summary>
	public Vector2 Vertex3 { get; set; }

	/// <summary>
	/// These are the edge vertices
	/// </summary>
	public Vector2 Vertex1
	{
		get
		{
			return _vertex1;
		}
		set
		{
			_vertex1 = value;
			ComputeProperties();
		}
	}

	/// <summary>
	/// These are the edge vertices
	/// </summary>
	public Vector2 Vertex2
	{
		get
		{
			return _vertex2;
		}
		set
		{
			_vertex2 = value;
			ComputeProperties();
		}
	}

	internal EdgeShape()
		: base(0f)
	{
		ShapeType = ShapeType.Edge;
		_radius = Settings.PolygonRadius;
	}

	/// <summary>
	/// Create a new EdgeShape with the specified start and end.
	/// </summary>
	/// <param name="start">The start of the edge.</param>
	/// <param name="end">The end of the edge.</param>
	public EdgeShape(Vector2 start, Vector2 end)
		: base(0f)
	{
		ShapeType = ShapeType.Edge;
		_radius = Settings.PolygonRadius;
		Set(start, end);
	}

	/// <summary>
	/// Set this as an isolated edge.
	/// </summary>
	/// <param name="start">The start.</param>
	/// <param name="end">The end.</param>
	public void Set(Vector2 start, Vector2 end)
	{
		_vertex1 = start;
		_vertex2 = end;
		HasVertex0 = false;
		HasVertex3 = false;
		ComputeProperties();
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
		output = default;
		Vector2 p1 = Complex.Divide(input.Point1 - transform.p, ref transform.q);
		Vector2 p2 = Complex.Divide(input.Point2 - transform.p, ref transform.q);
		Vector2 d = p2 - p1;
		Vector2 v1 = _vertex1;
		Vector2 v2 = _vertex2;
		Vector2 e = v2 - v1;
		Vector2 normal = new Vector2(e.Y, 0f - e.X);
		normal = Vector2.Normalize(normal);
		float numerator = Vector2.Dot(normal, v1 - p1);
		float denominator = Vector2.Dot(normal, d);
		if (denominator == 0f)
		{
			return false;
		}
		float t = numerator / denominator;
		if (t < 0f || input.MaxFraction < t)
		{
			return false;
		}
		Vector2 q = p1 + t * d;
		Vector2 r = v2 - v1;
		float rr = Vector2.Dot(r, r);
		if (rr == 0f)
		{
			return false;
		}
		float s = Vector2.Dot(q - v1, r) / rr;
		if (s < 0f || 1f < s)
		{
			return false;
		}
		output.Fraction = t;
		if (numerator > 0f)
		{
			output.Normal = -normal;
		}
		else
		{
			output.Normal = normal;
		}
		return true;
	}

	public override void ComputeAABB(out AABB aabb, ref Transform transform, int childIndex)
	{
		float v1X = _vertex1.X * transform.q.Real - _vertex1.Y * transform.q.Imaginary + transform.p.X;
		float v1Y = _vertex1.Y * transform.q.Real + _vertex1.X * transform.q.Imaginary + transform.p.Y;
		float v2X = _vertex2.X * transform.q.Real - _vertex2.Y * transform.q.Imaginary + transform.p.X;
		float v2Y = _vertex2.Y * transform.q.Real + _vertex2.X * transform.q.Imaginary + transform.p.Y;
		if (v1X < v2X)
		{
			aabb.LowerBound.X = v1X;
			aabb.UpperBound.X = v2X;
		}
		else
		{
			aabb.LowerBound.X = v2X;
			aabb.UpperBound.X = v1X;
		}
		if (v1Y < v2Y)
		{
			aabb.LowerBound.Y = v1Y;
			aabb.UpperBound.Y = v2Y;
		}
		else
		{
			aabb.LowerBound.Y = v2Y;
			aabb.UpperBound.Y = v1Y;
		}
		aabb.LowerBound.X -= Radius;
		aabb.LowerBound.Y -= Radius;
		aabb.UpperBound.X += Radius;
		aabb.UpperBound.Y += Radius;
	}

	protected override void ComputeProperties()
	{
		MassData.Centroid = 0.5f * (_vertex1 + _vertex2);
	}

	public override float ComputeSubmergedArea(ref Vector2 normal, float offset, ref Transform xf, out Vector2 sc)
	{
		sc = Vector2.Zero;
		return 0f;
	}

	public bool CompareTo(EdgeShape shape)
	{
		if (HasVertex0 == shape.HasVertex0 && HasVertex3 == shape.HasVertex3 && Vertex0 == shape.Vertex0 && Vertex1 == shape.Vertex1 && Vertex2 == shape.Vertex2)
		{
			return Vertex3 == shape.Vertex3;
		}
		return false;
	}

	public override Shape Clone()
	{
		EdgeShape clone = new EdgeShape();
		clone.ShapeType = ShapeType;
		clone._radius = _radius;
		clone._density = _density;
		clone.HasVertex0 = HasVertex0;
		clone.HasVertex3 = HasVertex3;
		clone.Vertex0 = Vertex0;
		clone._vertex1 = _vertex1;
		clone._vertex2 = _vertex2;
		clone.Vertex3 = Vertex3;
		clone.MassData = MassData;
		return clone;
	}
}
