using System.Numerics;
using System.Runtime.InteropServices;

namespace Halfling.Physics2D.Common;

public static class MathUtils
{
	[StructLayout(LayoutKind.Explicit)]
	private struct FloatConverter
	{
		[FieldOffset(0)]
		public float x;

		[FieldOffset(0)]
		public int i;
	}

	public static float Cross(ref Vector2 a, ref Vector2 b)
	{
		return a.X * b.Y - a.Y * b.X;
	}

	public static float Cross(Vector2 a, Vector2 b)
	{
		return Cross(ref a, ref b);
	}

	/// Perform the cross product on two vectors.
	public static Vector3 Cross(ref Vector3 a, ref Vector3 b)
	{
		return new Vector3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
	}

	public static Vector2 Cross(Vector2 a, float s)
	{
		return new Vector2(s * a.Y, (0f - s) * a.X);
	}

	public static Vector2 Rot270(ref Vector2 a)
	{
		return new Vector2(a.Y, 0f - a.X);
	}

	public static Vector2 Cross(float s, ref Vector2 a)
	{
		return new Vector2((0f - s) * a.Y, s * a.X);
	}

	public static Vector2 Rot90(ref Vector2 a)
	{
		return new Vector2(0f - a.Y, a.X);
	}

	public static Vector2 Mul(ref Mat22 A, Vector2 v)
	{
		return Mul(ref A, ref v);
	}

	public static Vector2 Mul(ref Mat22 A, ref Vector2 v)
	{
		return new Vector2(A.ex.X * v.X + A.ey.X * v.Y, A.ex.Y * v.X + A.ey.Y * v.Y);
	}

	public static Vector2 MulT(ref Mat22 A, Vector2 v)
	{
		return MulT(ref A, ref v);
	}

	public static Vector2 MulT(ref Mat22 A, ref Vector2 v)
	{
		return new Vector2(v.X * A.ex.X + v.Y * A.ex.Y, v.X * A.ey.X + v.Y * A.ey.Y);
	}

	public static void MulT(ref Mat22 A, ref Mat22 B, out Mat22 C)
	{
		C = default;
		C.ex.X = A.ex.X * B.ex.X + A.ex.Y * B.ex.Y;
		C.ex.Y = A.ey.X * B.ex.X + A.ey.Y * B.ex.Y;
		C.ey.X = A.ex.X * B.ey.X + A.ex.Y * B.ey.Y;
		C.ey.Y = A.ey.X * B.ey.X + A.ey.Y * B.ey.Y;
	}

	/// Multiply a matrix times a vector.
	public static Vector3 Mul(Mat33 A, Vector3 v)
	{
		return v.X * A.ex + v.Y * A.ey + v.Z * A.ez;
	}

	public static void Swap<T>(ref T a, ref T b)
	{
		T tmp = a;
		a = b;
		b = tmp;
	}

	/// Multiply a matrix times a vector.
	public static Vector2 Mul22(Mat33 A, Vector2 v)
	{
		return new Vector2(A.ex.X * v.X + A.ey.X * v.Y, A.ex.Y * v.X + A.ey.Y * v.Y);
	}

	/// Get the skew vector such that dot(skew_vec, other) == cross(vec, other)
	public static Vector2 Skew(Vector2 input)
	{
		return new Vector2(0f - input.Y, input.X);
	}

	/// <summary>
	/// This function is used to ensure that a floating point number is
	/// not a NaN or infinity.
	/// </summary>
	/// <param name="x">The x.</param>
	/// <returns>
	/// 	<c>true</c> if the specified x is valid; otherwise, <c>false</c>.
	/// </returns>
	public static bool IsValid(float x)
	{
		if (float.IsNaN(x))
		{
			return false;
		}
		return !float.IsInfinity(x);
	}

	public static bool IsValid(this Vector2 x)
	{
		if (IsValid(x.X))
		{
			return IsValid(x.Y);
		}
		return false;
	}

	/// <summary>
	/// This is a approximate yet fast inverse square-root.
	/// </summary>
	/// <param name="x">The x.</param>
	/// <returns></returns>
	public static float InvSqrt(float x)
	{
		FloatConverter convert = default;
		convert.x = x;
		float xhalf = 0.5f * x;
		convert.i = 1597463007 - (convert.i >> 1);
		x = convert.x;
		x *= 1.5f - xhalf * x * x;
		return x;
	}

	public static void Cross(ref Vector2 a, ref Vector2 b, out float c)
	{
		c = a.X * b.Y - a.Y * b.X;
	}

	/// <summary>
	/// Return the angle between two vectors on a plane
	/// The angle is from vector 1 to vector 2, positive anticlockwise
	/// The result is between -pi -&gt; pi
	/// </summary>
	public static double VectorAngle(ref Vector2 p1, ref Vector2 p2)
	{
		double theta1 = Mathx.Atan2(p1.Y, p1.X);
		double theta2 = Mathx.Atan2(p2.Y, p2.X);
		double dtheta;
		for (dtheta = theta2 - theta1; dtheta > 3.1415927410125732; dtheta -= 6.2831854820251465)
		{
		}
		for (; dtheta < -3.1415927410125732; dtheta += 6.2831854820251465)
		{
		}
		return dtheta;
	}

	/// Perform the dot product on two vectors.
	public static float Dot(Vector3 a, Vector3 b)
	{
		return a.X * b.X + a.Y * b.Y + a.Z * b.Z;
	}

	/// Perform the dot product on two vectors.
	public static float Dot(Vector2 a, ref Vector2 b)
	{
		return a.X * b.X + a.Y * b.Y;
	}

	public static double VectorAngle(Vector2 p1, Vector2 p2)
	{
		return VectorAngle(ref p1, ref p2);
	}

	/// <summary>
	/// Returns a positive number if c is to the left of the line going from a to b.
	/// </summary>
	/// <returns>Positive number if point is left, negative if point is right,
	/// and 0 if points are collinear.</returns>
	public static float Area(Vector2 a, Vector2 b, Vector2 c)
	{
		return Area(ref a, ref b, ref c);
	}

	/// <summary>
	/// Returns a positive number if c is to the left of the line going from a to b.
	/// </summary>
	/// <returns>Positive number if point is left, negative if point is right,
	/// and 0 if points are collinear.</returns>
	public static float Area(ref Vector2 a, ref Vector2 b, ref Vector2 c)
	{
		return a.X * (b.Y - c.Y) + b.X * (c.Y - a.Y) + c.X * (a.Y - b.Y);
	}

	/// <summary>
	/// Determines if three vertices are collinear (ie. on a straight line)
	/// </summary>
	/// <param name="a">First vertex</param>
	/// <param name="b">Second vertex</param>
	/// <param name="c">Third vertex</param>
	/// <param name="tolerance">The tolerance</param>
	/// <returns></returns>
	public static bool IsCollinear(ref Vector2 a, ref Vector2 b, ref Vector2 c, float tolerance = 0f)
	{
		return FloatInRange(Area(ref a, ref b, ref c), 0f - tolerance, tolerance);
	}

	public static void Cross(float s, ref Vector2 a, out Vector2 b)
	{
		b = new Vector2((0f - s) * a.Y, s * a.X);
	}

	public static bool FloatEquals(float value1, float value2)
	{
		return Mathx.Abs(value1 - value2) <= 1.1920929E-07f;
	}

	/// <summary>
	/// Checks if a floating point Value is equal to another,
	/// within a certain tolerance.
	/// </summary>
	/// <param name="value1">The first floating point Value.</param>
	/// <param name="value2">The second floating point Value.</param>
	/// <param name="delta">The floating point tolerance.</param>
	/// <returns>True if the values are "equal", false otherwise.</returns>
	public static bool FloatEquals(float value1, float value2, float delta)
	{
		return FloatInRange(value1, value2 - delta, value2 + delta);
	}

	/// <summary>
	/// Checks if a floating point Value is within a specified
	/// range of values (inclusive).
	/// </summary>
	/// <param name="value">The Value to check.</param>
	/// <param name="min">The minimum Value.</param>
	/// <param name="max">The maximum Value.</param>
	/// <returns>True if the Value is within the range specified,
	/// false otherwise.</returns>
	public static bool FloatInRange(float value, float min, float max)
	{
		if (value >= min)
		{
			return value <= max;
		}
		return false;
	}

	public static float CatmullRom(float value1, float value2, float value3, float value4, float amount)
	{
		double amountSquared = amount * amount;
		double amountCubed = amountSquared * (double)amount;
		return (float)(0.5 * (2.0 * (double)value2 + (double)((value3 - value1) * amount) + (2.0 * (double)value1 - 5.0 * (double)value2 + 4.0 * (double)value3 - (double)value4) * amountSquared + (3.0 * (double)value2 - (double)value1 - 3.0 * (double)value3 + (double)value4) * amountCubed));
	}

	public static Vector2 CatmullRom(Vector2 value1, Vector2 value2, Vector2 value3, Vector2 value4, float amount)
	{
		return new Vector2(CatmullRom(value1.X, value2.X, value3.X, value4.X, amount), CatmullRom(value1.Y, value2.Y, value3.Y, value4.Y, amount));
	}

	public static Vector3 CatmullRom(Vector3 value1, Vector3 value2, Vector3 value3, Vector3 value4, float amount)
	{
		return new Vector3(CatmullRom(value1.X, value2.X, value3.X, value4.X, amount), CatmullRom(value1.Y, value2.Y, value3.Y, value4.Y, amount), CatmullRom(value1.Z, value2.Z, value3.Z, value4.Z, amount));
	}
}
