using System;
using System.Numerics;
using Complex = Halfling.Physics2D.Common.Maths.Complex;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Common.Maths;

namespace Halfling.Physics2D.Collision.Shapes;

/// <summary>
/// A circle shape.
/// </summary>
public class CircleShape : Shape
{
	internal Vector2 _position;

	public override int ChildCount => 1;

	/// <summary>
	/// Get or set the position of the circle
	/// </summary>
	public Vector2 Position
	{
		get
		{
			return _position;
		}
		set
		{
			_position = value;
			ComputeProperties();
		}
	}

	/// <summary>
	/// Create a new circle with the desired radius and density.
	/// </summary>
	/// <param name="radius">The radius of the circle.</param>
	/// <param name="density">The density of the circle.</param>
	public CircleShape(float radius, float density)
		: base(density)
	{
		ShapeType = ShapeType.Circle;
		_position = Vector2.Zero;
		Radius = radius;
	}

	internal CircleShape()
		: base(0f)
	{
		ShapeType = ShapeType.Circle;
		_radius = 0f;
		_position = Vector2.Zero;
	}

	public override bool TestPoint(ref Transform transform, ref Vector2 point)
	{
		Vector2 center = transform.p + Complex.Multiply(ref _position, ref transform.q);
		Vector2 d = point - center;
		return Vector2.Dot(d, d) <= _2radius;
	}

	public override bool RayCast(out RayCastOutput output, ref RayCastInput input, ref Transform transform, int childIndex)
	{
		output = default;
		Vector2 position = transform.p + Complex.Multiply(ref _position, ref transform.q);
		Vector2 s = input.Point1 - position;
		float b = Vector2.Dot(s, s) - (Radius + input.Radius).Squared();
		Vector2 r = input.Point2 - input.Point1;
		float c = Vector2.Dot(s, r);
		float rr = Vector2.Dot(r, r);
		float sigma = c * c - rr * b;
		if (sigma < 0f || rr < 1.1920929E-07f)
		{
			return false;
		}
		float a = 0f - (c + Mathx.Sqrt(sigma));
		if (0f <= a && a <= input.MaxFraction * rr)
		{
			output.Normal = s + (output.Fraction = a / rr) * r;
			output.Normal = Vector2.Normalize(output.Normal);
			return true;
		}
		return false;
	}

	public override void ComputeAABB(out AABB aabb, ref Transform transform, int childIndex)
	{
		float pX = _position.X * transform.q.Real - _position.Y * transform.q.Imaginary + transform.p.X;
		float pY = _position.Y * transform.q.Real + _position.X * transform.q.Imaginary + transform.p.Y;
		aabb.LowerBound.X = pX - Radius;
		aabb.LowerBound.Y = pY - Radius;
		aabb.UpperBound.X = pX + Radius;
		aabb.UpperBound.Y = pY + Radius;
	}

	protected sealed override void ComputeProperties()
	{
		float area = (float)Math.PI * _2radius;
		MassData.Area = area;
		MassData.Mass = Density * area;
		MassData.Centroid = Position;
		MassData.Inertia = MassData.Mass * (0.5f * _2radius + Vector2.Dot(Position, Position));
	}

	public override float ComputeSubmergedArea(ref Vector2 normal, float offset, ref Transform xf, out Vector2 sc)
	{
		sc = Vector2.Zero;
		Vector2 p = Transform.Multiply(ref _position, ref xf);
		float l = 0f - (Vector2.Dot(normal, p) - offset);
		if (l < 0f - Radius + 1.1920929E-07f)
		{
			return 0f;
		}
		if (l > Radius)
		{
			sc = p;
			return (float)Math.PI * _2radius;
		}
		float l2 = l * l;
		float area = _2radius * (Mathx.Asin(l / Radius) + (float)Math.PI / 2f + l * Mathx.Sqrt(_2radius - l2));
		float com = -2f / 3f * Mathx.Pow(_2radius - l2, 1.5f) / area;
		sc.X = p.X + normal.X * com;
		sc.Y = p.Y + normal.Y * com;
		return area;
	}

	/// <summary>
	/// Compare the circle to another circle
	/// </summary>
	/// <param name="shape">The other circle</param>
	/// <returns>True if the two circles are the same size and have the same position</returns>
	public bool CompareTo(CircleShape shape)
	{
		if (Radius == shape.Radius)
		{
			return Position == shape.Position;
		}
		return false;
	}

	public override Shape Clone()
	{
		CircleShape clone = new CircleShape();
		clone.ShapeType = ShapeType;
		clone._radius = Radius;
		clone._2radius = _2radius;
		clone._density = _density;
		clone._position = _position;
		clone.MassData = MassData;
		return clone;
	}
}
