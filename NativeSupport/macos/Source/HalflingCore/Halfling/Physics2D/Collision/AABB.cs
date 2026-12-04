using System.Numerics;
using System.Runtime.CompilerServices;
using Halfling.Physics2D.Common;

namespace Halfling.Physics2D.Collision;

/// <summary>
/// An axis aligned bounding box.
/// </summary>
public struct AABB
{
	/// <summary>
	/// The lower vertex
	/// </summary>
	public Vector2 LowerBound;

	/// <summary>
	/// The upper vertex
	/// </summary>
	public Vector2 UpperBound;

	public float Width
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return UpperBound.X - LowerBound.X;
		}
	}

	public float Height
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return UpperBound.Y - LowerBound.Y;
		}
	}

	public float Area
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Width * Height;
		}
	}

	/// <summary>
	/// Get the center of the AABB.
	/// </summary>
	public Vector2 Center
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return 0.5f * (LowerBound + UpperBound);
		}
	}

	/// <summary>
	/// Get the extents of the AABB (half-widths).
	/// </summary>
	public Vector2 Extents
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return 0.5f * (UpperBound - LowerBound);
		}
	}

	/// <summary>
	/// Get the perimeter length
	/// </summary>
	public float Perimeter
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			float wx = UpperBound.X - LowerBound.X;
			float wy = UpperBound.Y - LowerBound.Y;
			return 2f * (wx + wy);
		}
	}

	/// <summary>
	/// Gets the vertices of the AABB.
	/// </summary>
	/// <value>The corners of the AABB</value>
	public Vertices Vertices
	{
		get
		{
			Vertices vertices = new Vertices(4);
			vertices.Add(UpperBound);
			vertices.Add(new Vector2(UpperBound.X, LowerBound.Y));
			vertices.Add(LowerBound);
			vertices.Add(new Vector2(LowerBound.X, UpperBound.Y));
			return vertices;
		}
	}

	/// <summary>
	/// First quadrant
	/// </summary>
	public AABB Q1 => new AABB(Center, UpperBound);

	/// <summary>
	/// Second quadrant
	/// </summary>
	public AABB Q2 => new AABB(new Vector2(LowerBound.X, Center.Y), new Vector2(Center.X, UpperBound.Y));

	/// <summary>
	/// Third quadrant
	/// </summary>
	public AABB Q3 => new AABB(LowerBound, Center);

	/// <summary>
	/// Forth quadrant
	/// </summary>
	public AABB Q4 => new AABB(new Vector2(Center.X, LowerBound.Y), new Vector2(UpperBound.X, Center.Y));

	public AABB(Vector2 min, Vector2 max)
		: this(ref min, ref max)
	{
	}

	public AABB(ref Vector2 min, ref Vector2 max)
	{
		LowerBound = min;
		UpperBound = max;
	}

	public AABB(Vector2 center, float width, float height)
	{
		LowerBound = center - new Vector2(width / 2f, height / 2f);
		UpperBound = center + new Vector2(width / 2f, height / 2f);
	}

	/// <summary>
	/// Verify that the bounds are sorted. And the bounds are valid numbers (not NaN).
	/// </summary>
	/// <returns>
	/// 	<c>true</c> if this instance is valid; otherwise, <c>false</c>.
	/// </returns>
	public bool IsValid()
	{
		Vector2 d = UpperBound - LowerBound;
		return d.X >= 0f && d.Y >= 0f && LowerBound.IsValid() && UpperBound.IsValid();
	}

	/// <summary>
	/// Combine an AABB into this one.
	/// </summary>
	/// <param name="aabb">The aabb.</param>
	public void Combine(ref AABB aabb)
	{
		LowerBound = Vector2.Min(LowerBound, aabb.LowerBound);
		UpperBound = Vector2.Max(UpperBound, aabb.UpperBound);
	}

	/// <summary>
	/// Combine two AABBs into this one.
	/// </summary>
	/// <param name="aabb1">The aabb1.</param>
	/// <param name="aabb2">The aabb2.</param>
	public void Combine(ref AABB aabb1, ref AABB aabb2)
	{
		LowerBound = Vector2.Min(aabb1.LowerBound, aabb2.LowerBound);
		UpperBound = Vector2.Max(aabb1.UpperBound, aabb2.UpperBound);
	}

	/// <summary>
	/// Does this aabb contain the provided AABB.
	/// </summary>
	/// <param name="aabb">The aabb.</param>
	/// <returns>
	/// 	<c>true</c> if it contains the specified aabb; otherwise, <c>false</c>.
	/// </returns>
	public bool Contains(ref AABB aabb)
	{
		return true && LowerBound.X <= aabb.LowerBound.X && LowerBound.Y <= aabb.LowerBound.Y && aabb.UpperBound.X <= UpperBound.X && aabb.UpperBound.Y <= UpperBound.Y;
	}

	/// <summary>
	/// Determines whether the AAABB contains the specified point.
	/// </summary>
	/// <param name="point">The point.</param>
	/// <returns>
	/// 	<c>true</c> if it contains the specified point; otherwise, <c>false</c>.
	/// </returns>
	public bool Contains(ref Vector2 point)
	{
		if (point.X > LowerBound.X + 1.1920929E-07f && point.X < UpperBound.X - 1.1920929E-07f)
		{
			if (point.Y > LowerBound.Y + 1.1920929E-07f)
			{
				return point.Y < UpperBound.Y - 1.1920929E-07f;
			}
			return false;
		}
		return false;
	}

	/// <summary>
	/// Test if the two AABBs overlap.
	/// </summary>
	/// <param name="a">The first AABB.</param>
	/// <param name="b">The second AABB.</param>
	/// <returns>True if they are overlapping.</returns>
	public static bool TestOverlap(ref AABB a, ref AABB b)
	{
		if (b.LowerBound.X > a.UpperBound.X || b.LowerBound.Y > a.UpperBound.Y)
		{
			return false;
		}
		if (a.LowerBound.X > b.UpperBound.X || a.LowerBound.Y > b.UpperBound.Y)
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// Raycast against this AABB using the specificed points and maxfraction (found in input)
	/// </summary>
	/// <param name="output">The results of the raycast.</param>
	/// <param name="input">The parameters for the raycast.</param>
	/// <returns>True if the ray intersects the AABB</returns>
	public bool RayCast(out RayCastOutput output, ref RayCastInput input, bool doInteriorCheck = true)
	{
		output = default;
		float tmin = float.MinValue;
		float tmax = float.MaxValue;
		Vector2 p = input.Point1;
		Vector2 d = input.Point2 - input.Point1;
		Vector2 absD = Vector2.Abs(d);
		Vector2 normal = Vector2.Zero;
		for (int i = 0; i < 2; i++)
		{
			float absD_i = ((i == 0) ? absD.X : absD.Y);
			float lowerBound_i = ((i == 0) ? LowerBound.X : LowerBound.Y);
			float upperBound_i = ((i == 0) ? UpperBound.X : UpperBound.Y);
			float p_i = ((i == 0) ? p.X : p.Y);
			if (absD_i < 1.1920929E-07f)
			{
				if (p_i < lowerBound_i || upperBound_i < p_i)
				{
					return false;
				}
				continue;
			}
			float d_i = ((i == 0) ? d.X : d.Y);
			float inv_d = 1f / d_i;
			float t1 = (lowerBound_i - p_i) * inv_d;
			float t2 = (upperBound_i - p_i) * inv_d;
			float s = -1f;
			if (t1 > t2)
			{
				MathUtils.Swap(ref t1, ref t2);
				s = 1f;
			}
			if (t1 > tmin)
			{
				if (i == 0)
				{
					normal.X = s;
				}
				else
				{
					normal.Y = s;
				}
				tmin = t1;
			}
			tmax = Mathx.Min(tmax, t2);
			if (tmin > tmax)
			{
				return false;
			}
		}
		if (doInteriorCheck && (tmin < 0f || input.MaxFraction < tmin))
		{
			return false;
		}
		output.Fraction = tmin;
		output.Normal = normal;
		return true;
	}

	public void Displace(Vector2 d)
	{
		if (d.X < 0f)
		{
			LowerBound.X += d.X;
		}
		else
		{
			UpperBound.X += d.X;
		}
		if (d.Y < 0f)
		{
			LowerBound.Y += d.Y;
		}
		else
		{
			UpperBound.Y += d.Y;
		}
	}

	public static void Transform(ref Transform t, ref AABB aabb)
	{
		Vector2 p1 = Halfling.Physics2D.Common.Transform.Multiply(aabb.LowerBound, ref t);
		Vector2 p2 = Halfling.Physics2D.Common.Transform.Multiply(new Vector2(aabb.LowerBound.X, aabb.UpperBound.Y), ref t);
		Vector2 p3 = Halfling.Physics2D.Common.Transform.Multiply(new Vector2(aabb.UpperBound.X, aabb.LowerBound.Y), ref t);
		Vector2 p4 = Halfling.Physics2D.Common.Transform.Multiply(aabb.UpperBound, ref t);
		aabb.LowerBound = Vector2.Min(Vector2.Min(p1, p2), Vector2.Min(p3, p4));
		aabb.UpperBound = Vector2.Max(Vector2.Max(p1, p2), Vector2.Max(p3, p4));
	}

	public static void InvTransform(ref Transform t, ref AABB aabb)
	{
		Vector2 p1 = Halfling.Physics2D.Common.Transform.Divide(aabb.LowerBound, ref t);
		Vector2 p2 = Halfling.Physics2D.Common.Transform.Divide(new Vector2(aabb.LowerBound.X, aabb.UpperBound.Y), ref t);
		Vector2 p3 = Halfling.Physics2D.Common.Transform.Divide(new Vector2(aabb.UpperBound.X, aabb.LowerBound.Y), ref t);
		Vector2 p4 = Halfling.Physics2D.Common.Transform.Divide(aabb.UpperBound, ref t);
		aabb.LowerBound = Vector2.Min(Vector2.Min(p1, p2), Vector2.Min(p3, p4));
		aabb.UpperBound = Vector2.Max(Vector2.Max(p1, p2), Vector2.Max(p3, p4));
	}
}
