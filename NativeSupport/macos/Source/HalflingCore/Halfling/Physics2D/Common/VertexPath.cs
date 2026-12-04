using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using Halfling.Geometry;

namespace Halfling.Physics2D.Common;

/// <summary>
/// VertexPath:
/// Very similar to Vertices, but this
/// class contains vectors describing
/// control points on a Catmull-Rom
/// curve.
/// </summary>
public class VertexPath
{
	/// <summary>
	/// All the points that makes up the curve
	/// </summary>
	public List<System.Numerics.Vector2> ControlPoints;

	private float _deltaT;

	/// <summary>
	/// True if the curve is closed.
	/// </summary>
	/// <value><c>true</c> if closed; otherwise, <c>false</c>.</value>
	public bool Closed { get; set; }

	/// <summary>
	/// Initializes a new instance of the <see cref="T:Halfling.Physics2D.Common.VertexPath" /> class.
	/// </summary>
	public VertexPath()
	{
		ControlPoints = new List<System.Numerics.Vector2>();
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="T:Halfling.Physics2D.Common.VertexPath" /> class.
	/// </summary>
	/// <param name="vertices">The vertices to created the path from.</param>
	public VertexPath(System.Numerics.Vector2[] vertices)
	{
		ControlPoints = new List<System.Numerics.Vector2>(vertices.Length);
		for (int i = 0; i < vertices.Length; i++)
		{
			Add(vertices[i]);
		}
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="T:Halfling.Physics2D.Common.VertexPath" /> class.
	/// </summary>
	/// <param name="vertices">The vertices to created the path from.</param>
	public VertexPath(IList<System.Numerics.Vector2> vertices)
	{
		ControlPoints = new List<System.Numerics.Vector2>(vertices.Count);
		for (int i = 0; i < vertices.Count; i++)
		{
			Add(vertices[i]);
		}
	}

	/// <summary>
	/// Gets the next index of a controlpoint
	/// </summary>
	/// <param name="index">The index.</param>
	/// <returns></returns>
	public int NextIndex(int index)
	{
		if (index == ControlPoints.Count - 1)
		{
			return 0;
		}
		return index + 1;
	}

	/// <summary>
	/// Gets the previous index of a controlpoint
	/// </summary>
	/// <param name="index">The index.</param>
	/// <returns></returns>
	public int PreviousIndex(int index)
	{
		if (index == 0)
		{
			return ControlPoints.Count - 1;
		}
		return index - 1;
	}

	/// <summary>
	/// Translates the control points by the specified vector.
	/// </summary>
	/// <param name="vector">The vector.</param>
	public void Translate(ref System.Numerics.Vector2 vector)
	{
		for (int i = 0; i < ControlPoints.Count; i++)
		{
			ControlPoints[i] = System.Numerics.Vector2.Add(ControlPoints[i], vector);
		}
	}

	/// <summary>
	/// Scales the control points by the specified vector.
	/// </summary>
	/// <param name="value">The Value.</param>
	public void Scale(ref System.Numerics.Vector2 value)
	{
		for (int i = 0; i < ControlPoints.Count; i++)
		{
			ControlPoints[i] = System.Numerics.Vector2.Multiply(ControlPoints[i], value);
		}
	}

	/// <summary>
	/// Rotate the control points by the defined value in radians.
	/// </summary>
	/// <param name="value">The amount to rotate by in radians.</param>
	public void Rotate(float value)
	{
		Matrix rotationMatrix = Matrix.RotationZ(value);
		for (int i = 0; i < ControlPoints.Count; i++)
		{
			ControlPoints[i] = System.Numerics.Vector2.Transform(ControlPoints[i], rotationMatrix);
		}
	}

	public override string ToString()
	{
		StringBuilder builder = new StringBuilder();
		for (int i = 0; i < ControlPoints.Count; i++)
		{
			builder.Append(ControlPoints[i].ToString());
			if (i < ControlPoints.Count - 1)
			{
				builder.Append(" ");
			}
		}
		return builder.ToString();
	}

	/// <summary>
	/// Returns a set of points defining the
	/// curve with the specifed number of divisions
	/// between each control point.
	/// </summary>
	/// <param name="divisions">Number of divisions between each control point.</param>
	/// <returns></returns>
	public Vertices GetVertices(int divisions)
	{
		Vertices verts = new Vertices();
		float timeStep = 1f / (float)divisions;
		for (float i = 0f; i < 1f; i += timeStep)
		{
			verts.Add(GetPosition(i));
		}
		return verts;
	}

	public System.Numerics.Vector2 GetPosition(float time)
	{
		if (ControlPoints.Count < 2)
		{
			throw new Exception("You need at least 2 control points to calculate a position.");
		}
		System.Numerics.Vector2 temp;
		if (Closed)
		{
			Add(ControlPoints[0]);
			_deltaT = 1f / (float)(ControlPoints.Count - 1);
			int p = (int)(time / _deltaT);
			int p2 = p - 1;
			if (p2 < 0)
			{
				p2 += ControlPoints.Count - 1;
			}
			else if (p2 >= ControlPoints.Count - 1)
			{
				p2 -= ControlPoints.Count - 1;
			}
			int p3 = p;
			if (p3 < 0)
			{
				p3 += ControlPoints.Count - 1;
			}
			else if (p3 >= ControlPoints.Count - 1)
			{
				p3 -= ControlPoints.Count - 1;
			}
			int p4 = p + 1;
			if (p4 < 0)
			{
				p4 += ControlPoints.Count - 1;
			}
			else if (p4 >= ControlPoints.Count - 1)
			{
				p4 -= ControlPoints.Count - 1;
			}
			int p5 = p + 2;
			if (p5 < 0)
			{
				p5 += ControlPoints.Count - 1;
			}
			else if (p5 >= ControlPoints.Count - 1)
			{
				p5 -= ControlPoints.Count - 1;
			}
			float lt = (time - _deltaT * (float)p) / _deltaT;
			temp = MathUtils.CatmullRom(ControlPoints[p2], ControlPoints[p3], ControlPoints[p4], ControlPoints[p5], lt);
			RemoveAt(ControlPoints.Count - 1);
		}
		else
		{
			int p6 = (int)(time / _deltaT);
			int p7 = p6 - 1;
			if (p7 < 0)
			{
				p7 = 0;
			}
			else if (p7 >= ControlPoints.Count - 1)
			{
				p7 = ControlPoints.Count - 1;
			}
			int p8 = p6;
			if (p8 < 0)
			{
				p8 = 0;
			}
			else if (p8 >= ControlPoints.Count - 1)
			{
				p8 = ControlPoints.Count - 1;
			}
			int p9 = p6 + 1;
			if (p9 < 0)
			{
				p9 = 0;
			}
			else if (p9 >= ControlPoints.Count - 1)
			{
				p9 = ControlPoints.Count - 1;
			}
			int p10 = p6 + 2;
			if (p10 < 0)
			{
				p10 = 0;
			}
			else if (p10 >= ControlPoints.Count - 1)
			{
				p10 = ControlPoints.Count - 1;
			}
			float lt2 = (time - _deltaT * (float)p6) / _deltaT;
			temp = MathUtils.CatmullRom(ControlPoints[p7], ControlPoints[p8], ControlPoints[p9], ControlPoints[p10], lt2);
		}
		return temp;
	}

	/// <summary>
	/// Gets the normal for the given time.
	/// </summary>
	/// <param name="time">The time</param>
	/// <returns>The normal.</returns>
	public System.Numerics.Vector2 GetPositionNormal(float time)
	{
		float offsetTime = time + 0.0001f;
		System.Numerics.Vector2 a = GetPosition(time);
		System.Numerics.Vector2 b = GetPosition(offsetTime);
		System.Numerics.Vector2 temp = a - b;
		System.Numerics.Vector2 output = default;
		output.X = 0f - temp.Y;
		output.Y = temp.X;
		return System.Numerics.Vector2.Normalize(output);
	}

	public void Add(System.Numerics.Vector2 point)
	{
		ControlPoints.Add(point);
		_deltaT = 1f / (float)(ControlPoints.Count - 1);
	}

	public void Remove(System.Numerics.Vector2 point)
	{
		ControlPoints.Remove(point);
		_deltaT = 1f / (float)(ControlPoints.Count - 1);
	}

	public void RemoveAt(int index)
	{
		ControlPoints.RemoveAt(index);
		_deltaT = 1f / (float)(ControlPoints.Count - 1);
	}

	public float GetLength()
	{
		List<System.Numerics.Vector2> verts = GetVertices(ControlPoints.Count * 25);
		float length = 0f;
		for (int i = 1; i < verts.Count; i++)
		{
			length += System.Numerics.Vector2.Distance(verts[i - 1], verts[i]);
		}
		if (Closed)
		{
			length += System.Numerics.Vector2.Distance(verts[ControlPoints.Count - 1], verts[0]);
		}
		return length;
	}

	public List<System.Numerics.Vector3> SubdivideEvenly(int divisions)
	{
		List<System.Numerics.Vector3> verts = new List<System.Numerics.Vector3>();
		float length = GetLength();
		float deltaLength = length / (float)divisions + 0.001f;
		float t = 0f;
		System.Numerics.Vector2 start = ControlPoints[0];
		System.Numerics.Vector2 end = GetPosition(t);
		while (deltaLength * 0.5f >= System.Numerics.Vector2.Distance(start, end))
		{
			end = GetPosition(t);
			t += 0.0001f;
			if (t >= 1f)
			{
				break;
			}
		}
		start = end;
		for (int i = 1; i < divisions; i++)
		{
			System.Numerics.Vector2 normal = GetPositionNormal(t);
			float angle = Mathx.Atan2(normal.Y, normal.X);
			verts.Add(new System.Numerics.Vector3(end, angle));
			while (deltaLength >= System.Numerics.Vector2.Distance(start, end))
			{
				end = GetPosition(t);
				t += 1E-05f;
				if (t >= 1f)
				{
					break;
				}
			}
			if (t >= 1f)
			{
				break;
			}
			start = end;
		}
		return verts;
	}
}
