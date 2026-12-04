using System;
using System.Collections.Generic;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Halfling.Geometry;

/// <summary>
/// Stores a collections of <see cref="T:Halfling.Geometry.Vector2" /> points, representing the connected vertices of an arbitrary polygon. 
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
public class Polygon
{
	private readonly List<Vector2> _vertices = new List<Vector2>();

	private float _cachedArea = float.NaN;

	private Rect _cachedBounds = Rect.Zero;

	/// <summary>
	/// The polygon's constituent vertices.
	/// </summary>
	public IReadOnlyList<Vector2> Vertices => _vertices;

	/// <summary>
	/// The polygon's geometric area.
	/// </summary>
	public float Area
	{
		get
		{
			if (float.IsNaN(_cachedArea))
			{
				RecalculateArea();
			}
			return _cachedArea;
		}
	}

	/// <summary>
	/// The rect that bounds all vertices in the polygon.
	/// </summary>
	public Rect Bounds
	{
		get
		{
			if (_vertices.Count > 0 && _cachedBounds == Rect.Zero)
			{
				RecalculateBounds();
			}
			return _cachedBounds;
		}
	}

	public Polygon()
	{
	}

	public Polygon(IEnumerable<Vector2> vertices)
	{
		_vertices.AddRange(vertices);
	}

	public Polygon(params Vector2[] vertices)
	{
		_vertices.AddRange(vertices);
	}

	public void AddVertex(Vector2 vertex)
	{
		_vertices.Add(vertex);
		Dirty();
	}

	public void AddVertices(IEnumerable<Vector2> vertices)
	{
		_vertices.AddRange(vertices);
		Dirty();
	}

	public void RemoveVertexAt(int index)
	{
		_vertices.RemoveAt(index);
		Dirty();
	}

	public void Clear()
	{
		_vertices.Clear();
		Dirty();
	}

	/// <summary>
	/// Clips the polygon using a convex <paramref name="clip" /> polygon, returning the resultant intersection shape.
	/// The intersection shape may be self-overlapping (see: Sutherland-Hodgman algorithm).
	/// </summary>
	public Polygon ClipApproximate(params Vector2[] clip)
	{
		return ClipApproximate((IReadOnlyList<Vector2>)clip);
	}

	/// <inheritdoc cref="M:Halfling.Geometry.Polygon.ClipApproximate(Halfling.Geometry.Vector2[])" />
	public Polygon ClipApproximate(Polygon clip)
	{
		return ClipApproximate(clip.Vertices);
	}

	/// <inheritdoc cref="M:Halfling.Geometry.Polygon.ClipApproximate(Halfling.Geometry.Vector2[])" />
	public Polygon ClipApproximate(IReadOnlyList<Vector2> clip)
	{
		Polygon result = new Polygon();
		ClipApproximate(clip, ref result);
		return result;
	}

	/// <inheritdoc cref="M:Halfling.Geometry.Polygon.ClipApproximate(Halfling.Geometry.Vector2[])" />
	public void ClipApproximate(IReadOnlyList<Vector2> clip, ref Polygon result)
	{
		result.Clear();
		result.AddVertices(_vertices);
		TempList<Vector2> subjectVerts = TempList<Vector2>.Alloc();
		for (int clipIndex = 0; clipIndex < clip.Count; clipIndex++)
		{
			subjectVerts.Clear();
			subjectVerts.AddRange(result.Vertices);
			result.Clear();
			Vector2 clipVert1 = clip[((clipIndex > 0) ? ((Index)(clipIndex - 1)) : (^1)).GetOffset(clip.Count)];
			Vector2 clipVert2 = clip[clipIndex];
			Line clipLine = new Line(in clipVert1, in clipVert2);
			for (int subjectIndex = 0; subjectIndex < subjectVerts.Count; subjectIndex++)
			{
				TempList<Vector2> tempList = subjectVerts;
				Vector2 subjectVert1 = tempList[((subjectIndex > 0) ? ((Index)(subjectIndex - 1)) : (^1)).GetOffset(tempList.Count)];
				Vector2 subjectVert2 = subjectVerts[subjectIndex];
				Segment subjectSegment = new Segment(in subjectVert1, in subjectVert2);
				if (_IsRightOfLine(clipVert1, clipVert2, subjectVert2))
				{
					if (!_IsRightOfLine(clipVert1, clipVert2, subjectVert1))
					{
						Vector2? intersection = subjectSegment.FindIntersection(in clipLine);
						result.AddVertex(intersection.Value);
					}
					result.AddVertex(subjectVert2);
				}
				else if (_IsRightOfLine(clipVert1, clipVert2, subjectVert1))
				{
					Vector2? intersection2 = subjectSegment.FindIntersection(in clipLine);
					result.AddVertex(intersection2.Value);
				}
			}
		}
		static bool _IsRightOfLine(Vector2 l1, Vector2 l2, Vector2 point)
		{
			return (l2.X - l1.X) * (point.Y - l1.Y) - (l2.Y - l1.Y) * (point.X - l1.X) >= 0f;
		}
	}

	/// <summary>
	/// Returns whether this polygon's vertices are in clockwise order.
	/// </summary>
	/// <returns></returns>
	public bool IsClockwise()
	{
		return IsClockwise(_vertices);
	}

	/// <summary>
	/// Returns whether a set of vertices are in clockwise order.
	/// </summary>
	public static bool IsClockwise(IReadOnlyList<Vector2> vertices)
	{
		float total = 0f;
		for (int i = 0; i < vertices.Count; i++)
		{
			Vector2 v1 = vertices[((i > 0) ? ((Index)(i - 1)) : (^1)).GetOffset(vertices.Count)];
			Vector2 v2 = vertices[i];
			total += (v2.X - v1.X) * (v2.Y + v1.Y);
		}
		return total < 0f;
	}

	private void Dirty()
	{
		_cachedArea = float.NaN;
		_cachedBounds = Rect.Zero;
	}

	/// <summary>
	/// Recalculates and caches the polygon's area using the Triangle formula.
	/// </summary>
	/// <exception cref="T:System.InvalidOperationException"></exception>
	private void RecalculateArea()
	{
		if (_vertices.Count < 3)
		{
			throw new InvalidOperationException("Polygons must have at least 3 vertices.");
		}
		float area = 0f;
		for (int i = 0; i < _vertices.Count; i++)
		{
			List<Vector2> vertices = _vertices;
			Vector2 v1 = vertices[((i > 0) ? ((Index)(i - 1)) : (^1)).GetOffset(vertices.Count)];
			Vector2 v2 = _vertices[i];
			area += v1.X * v2.Y - v2.X * v1.Y;
		}
		_cachedArea = area / 2f;
	}

	private void RecalculateBounds()
	{
		_cachedBounds = Rect.BoundPoints(_vertices);
	}
}
