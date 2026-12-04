using System.Numerics;

namespace Halfling.Physics2D.Common;

/// <summary>
/// A 2-by-2 matrix. Stored in column-major order.
/// </summary>
public struct Mat22
{
	public Vector2 ex;

	public Vector2 ey;

	public Mat22 Inverse
	{
		get
		{
			float a = ex.X;
			float b = ey.X;
			float c = ex.Y;
			float d = ey.Y;
			float det = a * d - b * c;
			if (det != 0f)
			{
				det = 1f / det;
			}
			return new Mat22
			{
				ex = 
				{
					X = det * d,
					Y = (0f - det) * c
				},
				ey = 
				{
					X = (0f - det) * b,
					Y = det * a
				}
			};
		}
	}

	/// <summary>
	/// Construct this matrix using columns.
	/// </summary>
	/// <param name="c1">The c1.</param>
	/// <param name="c2">The c2.</param>
	public Mat22(Vector2 c1, Vector2 c2)
	{
		ex = c1;
		ey = c2;
	}

	/// <summary>
	/// Construct this matrix using scalars.
	/// </summary>
	/// <param name="a11">The a11.</param>
	/// <param name="a12">The a12.</param>
	/// <param name="a21">The a21.</param>
	/// <param name="a22">The a22.</param>
	public Mat22(float a11, float a12, float a21, float a22)
	{
		ex = new Vector2(a11, a21);
		ey = new Vector2(a12, a22);
	}

	/// <summary>
	/// Initialize this matrix using columns.
	/// </summary>
	/// <param name="c1">The c1.</param>
	/// <param name="c2">The c2.</param>
	public void Set(Vector2 c1, Vector2 c2)
	{
		ex = c1;
		ey = c2;
	}

	/// <summary>
	/// Set this to the identity matrix.
	/// </summary>
	public void SetIdentity()
	{
		ex.X = 1f;
		ey.X = 0f;
		ex.Y = 0f;
		ey.Y = 1f;
	}

	/// <summary>
	/// Set this matrix to all zeros.
	/// </summary>
	public void SetZero()
	{
		ex.X = 0f;
		ey.X = 0f;
		ex.Y = 0f;
		ey.Y = 0f;
	}

	/// <summary>
	/// Solve A * x = b, where b is a column vector. This is more efficient
	/// than computing the inverse in one-shot cases.
	/// </summary>
	/// <param name="b">The b.</param>
	/// <returns></returns>
	public Vector2 Solve(Vector2 b)
	{
		float a11 = ex.X;
		float a12 = ey.X;
		float a21 = ex.Y;
		float a22 = ey.Y;
		float det = a11 * a22 - a12 * a21;
		if (det != 0f)
		{
			det = 1f / det;
		}
		return new Vector2(det * (a22 * b.X - a12 * b.Y), det * (a11 * b.Y - a21 * b.X));
	}

	public static void Add(ref Mat22 A, ref Mat22 B, out Mat22 R)
	{
		R.ex = A.ex + B.ex;
		R.ey = A.ey + B.ey;
	}
}
