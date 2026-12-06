using System.Numerics;
using Complex = Halfling.Physics2D.Common.Maths.Complex;

namespace Halfling.Physics2D.Common;

/// <summary>
/// A transform contains translation and rotation. It is used to represent
/// the position and orientation of rigid frames.
/// </summary>
public struct Transform
{
	public Complex q;

	public Vector2 p;

	public static readonly Transform Identity = new Transform(Vector2.Zero, Complex.One);

	/// <summary>
	/// Initialize using a position vector and a Complex rotation.
	/// </summary>
	/// <param name="position">The position.</param>
	/// <param name="rotation">The rotation</param>
	public Transform(Vector2 position, Complex rotation)
	{
		q = rotation;
		p = position;
	}

	/// <summary>
	/// Initialize using a position vector and a rotation.
	/// </summary>
	/// <param name="position">The position.</param>
	/// <param name="angle">The rotation angle</param>
	public Transform(Vector2 position, float angle)
		: this(position, Complex.FromAngle(angle))
	{
	}

	public static Vector2 Multiply(Vector2 left, ref Transform right)
	{
		return Multiply(ref left, ref right);
	}

	public static Vector2 Multiply(ref Vector2 left, ref Transform right)
	{
		return new Vector2(left.X * right.q.Real - left.Y * right.q.Imaginary + right.p.X, left.Y * right.q.Real + left.X * right.q.Imaginary + right.p.Y);
	}

	public static Vector2 Divide(Vector2 left, ref Transform right)
	{
		return Divide(ref left, ref right);
	}

	public static Vector2 Divide(ref Vector2 left, ref Transform right)
	{
		float px = left.X - right.p.X;
		float py = left.Y - right.p.Y;
		return new Vector2(px * right.q.Real + py * right.q.Imaginary, py * right.q.Real - px * right.q.Imaginary);
	}

	public static void Divide(Vector2 left, ref Transform right, out Vector2 result)
	{
		float px = left.X - right.p.X;
		float py = left.Y - right.p.Y;
		result.X = px * right.q.Real + py * right.q.Imaginary;
		result.Y = py * right.q.Real - px * right.q.Imaginary;
	}

	public static Transform Multiply(ref Transform left, ref Transform right)
	{
		return new Transform(Complex.Multiply(ref left.p, ref right.q) + right.p, Complex.Multiply(ref left.q, ref right.q));
	}

	public static Transform Divide(ref Transform left, ref Transform right)
	{
		return new Transform(Complex.Divide(left.p - right.p, ref right.q), Complex.Divide(ref left.q, ref right.q));
	}

	public static void Divide(ref Transform left, ref Transform right, out Transform result)
	{
		Complex.Divide(left.p - right.p, ref right.q, out result.p);
		Complex.Divide(ref left.q, ref right.q, out result.q);
	}

	public static void Multiply(ref Transform left, Complex right, out Transform result)
	{
		result.p = Complex.Multiply(ref left.p, ref right);
		result.q = Complex.Multiply(ref left.q, ref right);
	}

	public static void Divide(ref Transform left, Complex right, out Transform result)
	{
		result.p = Complex.Divide(ref left.p, ref right);
		result.q = Complex.Divide(ref left.q, ref right);
	}
}
