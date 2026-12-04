using System.Numerics;
using Complex = Halfling.Physics2D.Common.Maths.Complex;
using System.Runtime.CompilerServices;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Common.ConvexHull;
using Halfling.Physics2D.Common.Maths;

namespace Halfling.Physics2D.Collision.Shapes;

/// <summary>
/// Represents a simple non-selfintersecting convex polygon.
/// Create a convex hull from the given array of points.
/// </summary>
public class PolygonShape : Shape
{
	private Vertices _vertices;

	private Vertices _normals;

	/// <summary>
	/// Create a convex hull from the given array of local points.
	/// The number of vertices must be in the range [3, Settings.MaxPolygonVertices].
	/// Warning: the points may be re-ordered, even if they form a convex polygon
	/// Warning: collinear points are handled but not removed. Collinear points may lead to poor stacking behavior.
	/// </summary>
	public Vertices Vertices
	{
		get
		{
			return _vertices;
		}
		set
		{
			_vertices = new Vertices(value);
			if (Settings.UseConvexHullPolygons)
			{
				if (_vertices.Count <= 3)
				{
					_vertices.ForceCounterClockWise();
				}
				else
				{
					_vertices = GiftWrap.GetConvexHull(_vertices);
				}
			}
			_normals = new Vertices(_vertices.Count);
			for (int i = 0; i < _vertices.Count; i++)
			{
				int next = ((i + 1 < _vertices.Count) ? (i + 1) : 0);
				Vector2 edge = _vertices[next] - _vertices[i];
				Vector2 temp = new Vector2(edge.Y, 0f - edge.X);
				temp = Vector2.Normalize(temp);
				_normals.Add(temp);
			}
			ComputeProperties();
		}
	}

	public Vertices Normals => _normals;

	public override int ChildCount => 1;

	/// <summary>
	/// Initializes a new instance of the <see cref="T:Halfling.Physics2D.Collision.Shapes.PolygonShape" /> class.
	/// </summary>
	/// <param name="vertices">The vertices.</param>
	/// <param name="density">The density.</param>
	public PolygonShape(Vertices vertices, float density)
		: base(density)
	{
		ShapeType = ShapeType.Polygon;
		_radius = Settings.PolygonRadius;
		Vertices = vertices;
	}

	/// <summary>
	/// Create a new PolygonShape with the specified density.
	/// </summary>
	/// <param name="density">The density.</param>
	public PolygonShape(float density)
		: base(density)
	{
		ShapeType = ShapeType.Polygon;
		_radius = Settings.PolygonRadius;
		_vertices = new Vertices(8);
		_normals = new Vertices(8);
	}

	internal PolygonShape()
		: base(0f)
	{
		ShapeType = ShapeType.Polygon;
		_radius = Settings.PolygonRadius;
		_vertices = new Vertices(8);
		_normals = new Vertices(8);
	}

	protected override void ComputeProperties()
	{
		if (!(_density <= 0f))
		{
			Vector2 center = Vector2.Zero;
			float area = 0f;
			float I = 0f;
			Vector2 s = Vector2.Zero;
			for (int i = 0; i < Vertices.Count; i++)
			{
				s += Vertices[i];
			}
			s *= 1f / (float)Vertices.Count;
			for (int j = 0; j < Vertices.Count; j++)
			{
				Vector2 e1 = Vertices[j] - s;
				Vector2 e2 = ((j + 1 < Vertices.Count) ? (Vertices[j + 1] - s) : (Vertices[0] - s));
				float D = MathUtils.Cross(ref e1, ref e2);
				float triangleArea = 0.5f * D;
				area += triangleArea;
				center += triangleArea * (1f / 3f) * (e1 + e2);
				float ex1 = e1.X;
				float ey1 = e1.Y;
				float ex2 = e2.X;
				float ey2 = e2.Y;
				float intx2 = ex1 * ex1 + ex2 * ex1 + ex2 * ex2;
				float inty2 = ey1 * ey1 + ey2 * ey1 + ey2 * ey2;
				I += 1f / 12f * D * (intx2 + inty2);
			}
			MassData.Area = area;
			MassData.Mass = _density * area;
			center *= 1f / area;
			MassData.Centroid = center + s;
			MassData.Inertia = _density * I;
			MassData.Inertia += MassData.Mass * (Vector2.Dot(MassData.Centroid, MassData.Centroid) - Vector2.Dot(center, center));
		}
	}

	public override bool TestPoint(ref Transform transform, ref Vector2 point)
	{
		Vector2 pLocal = Complex.Divide(point - transform.p, ref transform.q);
		for (int i = 0; i < Vertices.Count; i++)
		{
			float dot = Vector2.Dot(Normals[i], pLocal - Vertices[i]);
			if (dot > 0f)
			{
				return false;
			}
		}
		return true;
	}

	public override bool RayCast(out RayCastOutput output, ref RayCastInput input, ref Transform transform, int childIndex)
	{
		if (input.Radius > 0f)
		{
			return RayCastWithRadius(out output, ref input, ref transform, childIndex);
		}
		output = default;
		Vector2 p1 = Complex.Divide(input.Point1 - transform.p, ref transform.q);
		Vector2 p2 = Complex.Divide(input.Point2 - transform.p, ref transform.q);
		Vector2 d = p2 - p1;
		float lower = 0f;
		float upper = input.MaxFraction;
		int index = -1;
		for (int i = 0; i < Vertices.Count; i++)
		{
			Vector2 n = Normals[i];
			float numerator = Vector2.Dot(n, Vertices[i] - p1);
			float denominator = Vector2.Dot(n, d);
			if (denominator == 0f)
			{
				if (numerator < 0f)
				{
					return false;
				}
			}
			else if (denominator < 0f && numerator < lower * denominator)
			{
				lower = numerator / denominator;
				index = i;
			}
			else if (denominator > 0f && numerator < upper * denominator)
			{
				upper = numerator / denominator;
			}
			if (upper < lower)
			{
				return false;
			}
		}
		if (index >= 0)
		{
			output.Fraction = lower;
			output.Normal = Complex.Multiply(Normals[index], ref transform.q);
			return true;
		}
		return false;
	}

	private bool RayCastWithRadius(out RayCastOutput output, ref RayCastInput input, ref Transform transform, int childIndex)
	{
		float r = input.Radius;
		output = default;
		Vector2 p1 = Complex.Divide(input.Point1 - transform.p, ref transform.q);
		Vector2 p2 = Complex.Divide(input.Point2 - transform.p, ref transform.q);
		Vector2 d = p2 - p1;
		float lower = 0f;
		float lower2 = float.NegativeInfinity;
		float upper = input.MaxFraction;
		int index = -1;
		int index2 = -1;
		for (int i = 0; i < Vertices.Count; i++)
		{
			Vector2 n = Normals[i];
			float numerator = Vector2.Dot(n, Vertices[i] + n * r - p1);
			float denominator = Vector2.Dot(n, d);
			if (denominator == 0f)
			{
				if (numerator < 0f)
				{
					return false;
				}
			}
			else if (denominator < 0f)
			{
				if (numerator < lower * denominator)
				{
					lower = numerator / denominator;
					index = i;
				}
				if (numerator < lower2 * denominator)
				{
					lower2 = numerator / denominator;
					index2 = i;
				}
			}
			else if (denominator > 0f && numerator < upper * denominator)
			{
				upper = numerator / denominator;
			}
			if (upper < lower)
			{
				return false;
			}
		}
		if (index >= 0)
		{
			Vector2 v1 = Vertices[index];
			Vector2 v2 = Vertices[(index + 1) % Vertices.Count];
			Vector2 offset = Normals[index] * r;
			float t = GetLineIntersectionT(v1 + offset, v2 + offset, in p1, in p2);
			if (t < 0f)
			{
				return RayCastCircle(ref output, p1, d, v1, r.Squared(), input.MaxFraction);
			}
			if (t > 1f)
			{
				return RayCastCircle(ref output, p1, d, v2, r.Squared(), input.MaxFraction);
			}
			output.Fraction = lower;
			output.Normal = Complex.Multiply(Normals[index], ref transform.q);
			return true;
		}
		if (index2 >= 0)
		{
			Vector2 v3 = Vertices[index2];
			Vector2 v4 = Vertices[(index2 + 1) % Vertices.Count];
			Vector2 offset2 = Normals[index2] * r;
			float t2 = GetLineIntersectionT(v3 + offset2, v4 + offset2, in p1, in p2);
			if (t2 < 0f)
			{
				return RayCastCircle(ref output, p1, d, v3, r.Squared(), input.MaxFraction);
			}
			if (t2 > 1f)
			{
				return RayCastCircle(ref output, p1, d, v4, r.Squared(), input.MaxFraction);
			}
		}
		return false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float GetLineIntersectionT(in Vector2 line1Point1, in Vector2 line1Point2, in Vector2 line2Point1, in Vector2 line2Point2)
	{
		float line2YDelta = line2Point2.Y - line2Point1.Y;
		float line1XDelta = line1Point2.X - line1Point1.X;
		float line2XDelta = line2Point2.X - line2Point1.X;
		float line1YDelta = line1Point2.Y - line1Point1.Y;
		float denom = line2YDelta * line1XDelta - line2XDelta * line1YDelta;
		float line12YDelta = line1Point1.Y - line2Point1.Y;
		float line12XDelta = line1Point1.X - line2Point1.X;
		float line1Numer = line2XDelta * line12YDelta - line2YDelta * line12XDelta;
		return line1Numer / denom;
	}

	private static bool RayCastCircle(ref RayCastOutput output, Vector2 p1, Vector2 d, Vector2 center, float radiusSquared, float maxFraction)
	{
		Vector2 s = p1 - center;
		float b = Vector2.Dot(s, s) - radiusSquared;
		float c = Vector2.Dot(s, d);
		float dd = Vector2.Dot(d, d);
		float sigma = c * c - dd * b;
		if (sigma < 0f || dd < 1.1920929E-07f)
		{
			return false;
		}
		float a = 0f - (c + Mathx.Sqrt(sigma));
		if (0f <= a && a <= maxFraction * dd)
		{
			output.Normal = s + (output.Fraction = a / dd) * d;
			output.Normal = Vector2.Normalize(output.Normal);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Given a transform, compute the associated axis aligned bounding box for a child shape.
	/// </summary>
	/// <param name="aabb">The aabb results.</param>
	/// <param name="transform">The world transform of the shape.</param>
	/// <param name="childIndex">The child shape index.</param>
	public override void ComputeAABB(out AABB aabb, ref Transform transform, int childIndex)
	{
		Vector2 vert = Vertices[0];
		aabb.LowerBound.X = vert.X * transform.q.Real - vert.Y * transform.q.Imaginary + transform.p.X;
		aabb.LowerBound.Y = vert.Y * transform.q.Real + vert.X * transform.q.Imaginary + transform.p.Y;
		aabb.UpperBound = aabb.LowerBound;
		for (int i = 1; i < Vertices.Count; i++)
		{
			vert = Vertices[i];
			float vX = vert.X * transform.q.Real - vert.Y * transform.q.Imaginary + transform.p.X;
			float vY = vert.Y * transform.q.Real + vert.X * transform.q.Imaginary + transform.p.Y;
			if (vX < aabb.LowerBound.X)
			{
				aabb.LowerBound.X = vX;
			}
			else if (vX > aabb.UpperBound.X)
			{
				aabb.UpperBound.X = vX;
			}
			if (vY < aabb.LowerBound.Y)
			{
				aabb.LowerBound.Y = vY;
			}
			else if (vY > aabb.UpperBound.Y)
			{
				aabb.UpperBound.Y = vY;
			}
		}
		aabb.LowerBound.X -= Radius;
		aabb.LowerBound.Y -= Radius;
		aabb.UpperBound.X += Radius;
		aabb.UpperBound.Y += Radius;
	}

	public override float ComputeSubmergedArea(ref Vector2 normal, float offset, ref Transform xf, out Vector2 sc)
	{
		sc = Vector2.Zero;
		Vector2 normalL = Complex.Divide(ref normal, ref xf.q);
		float offsetL = offset - Vector2.Dot(normal, xf.p);
		float[] depths = new float[8];
		int diveCount = 0;
		int intoIndex = -1;
		int outoIndex = -1;
		bool lastSubmerged = false;
		int i;
		for (i = 0; i < Vertices.Count; i++)
		{
			depths[i] = Vector2.Dot(normalL, Vertices[i]) - offsetL;
			bool isSubmerged = depths[i] < -1.1920929E-07f;
			if (i > 0)
			{
				if (isSubmerged)
				{
					if (!lastSubmerged)
					{
						intoIndex = i - 1;
						diveCount++;
					}
				}
				else if (lastSubmerged)
				{
					outoIndex = i - 1;
					diveCount++;
				}
			}
			lastSubmerged = isSubmerged;
		}
		switch (diveCount)
		{
		case 0:
			if (lastSubmerged)
			{
				sc = Transform.Multiply(MassData.Centroid, ref xf);
				return MassData.Mass / Density;
			}
			return 0f;
		case 1:
			if (intoIndex == -1)
			{
				intoIndex = Vertices.Count - 1;
			}
			else
			{
				outoIndex = Vertices.Count - 1;
			}
			break;
		}
		int intoIndex2 = (intoIndex + 1) % Vertices.Count;
		int outoIndex2 = (outoIndex + 1) % Vertices.Count;
		float intoLambda = (0f - depths[intoIndex]) / (depths[intoIndex2] - depths[intoIndex]);
		float outoLambda = (0f - depths[outoIndex]) / (depths[outoIndex2] - depths[outoIndex]);
		Vector2 intoVec = new Vector2(Vertices[intoIndex].X * (1f - intoLambda) + Vertices[intoIndex2].X * intoLambda, Vertices[intoIndex].Y * (1f - intoLambda) + Vertices[intoIndex2].Y * intoLambda);
		Vector2 outoVec = new Vector2(Vertices[outoIndex].X * (1f - outoLambda) + Vertices[outoIndex2].X * outoLambda, Vertices[outoIndex].Y * (1f - outoLambda) + Vertices[outoIndex2].Y * outoLambda);
		float area = 0f;
		Vector2 center = new Vector2(0f, 0f);
		Vector2 p2 = Vertices[intoIndex2];
		i = intoIndex2;
		while (i != outoIndex2)
		{
			i = (i + 1) % Vertices.Count;
			Vector2 p3 = ((i != outoIndex2) ? Vertices[i] : outoVec);
			Vector2 e1 = p2 - intoVec;
			Vector2 e2 = p3 - intoVec;
			float D = MathUtils.Cross(ref e1, ref e2);
			float triangleArea = 0.5f * D;
			area += triangleArea;
			center += triangleArea * (1f / 3f) * (intoVec + p2 + p3);
			p2 = p3;
		}
		center *= 1f / area;
		sc = Transform.Multiply(ref center, ref xf);
		return area;
	}

	public bool CompareTo(PolygonShape shape)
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
		if (Radius == shape.Radius)
		{
			return MassData == shape.MassData;
		}
		return false;
	}

	public override Shape Clone()
	{
		PolygonShape clone = new PolygonShape();
		clone.ShapeType = ShapeType;
		clone._radius = _radius;
		clone._density = _density;
		clone._vertices = new Vertices(_vertices);
		clone._normals = new Vertices(_normals);
		clone.MassData = MassData;
		return clone;
	}
}
