using System;
using System.Collections.Generic;
using Halfling.Physics2D.Common.Decomposition.CDT.Delaunay.Sweep;
using Halfling.Physics2D.Common.Decomposition.CDT.Util;

namespace Halfling.Physics2D.Common.Decomposition.CDT.Delaunay;

internal class DelaunayTriangle
{
	/// Neighbor pointers 
	/// Flags to determine if an edge is a Delauney edge 
	public FixedBitArray3 EdgeIsConstrained;

	/// Flags to determine if an edge is a Constrained edge 
	public FixedBitArray3 EdgeIsDelaunay;

	public Halfling.Physics2D.Common.Decomposition.CDT.Util.FixedArray3<DelaunayTriangle> Neighbors;

	/// Has this triangle been marked as an interior triangle? 
	public Halfling.Physics2D.Common.Decomposition.CDT.Util.FixedArray3<TriangulationPoint> Points;

	public bool IsInterior { get; set; }

	public DelaunayTriangle(TriangulationPoint p1, TriangulationPoint p2, TriangulationPoint p3)
	{
		Points[0] = p1;
		Points[1] = p2;
		Points[2] = p3;
	}

	public int IndexOf(TriangulationPoint p)
	{
		int i = Points.IndexOf(p);
		if (i == -1)
		{
			throw new Exception("Calling index with a point that doesn't exist in triangle");
		}
		return i;
	}

	public int IndexCW(TriangulationPoint p)
	{
		return IndexOf(p) switch
		{
			0 => 2, 
			1 => 0, 
			_ => 1, 
		};
	}

	public int IndexCCW(TriangulationPoint p)
	{
		return IndexOf(p) switch
		{
			0 => 1, 
			1 => 2, 
			_ => 0, 
		};
	}

	public bool Contains(TriangulationPoint p)
	{
		if (p != Points[0] && p != Points[1])
		{
			return p == Points[2];
		}
		return true;
	}

	public bool Contains(DTSweepConstraint e)
	{
		if (Contains(e.P))
		{
			return Contains(e.Q);
		}
		return false;
	}

	public bool Contains(TriangulationPoint p, TriangulationPoint q)
	{
		if (Contains(p))
		{
			return Contains(q);
		}
		return false;
	}

	/// <summary>
	/// Update neighbor pointers
	/// </summary>
	/// <param name="p1">Point 1 of the shared edge</param>
	/// <param name="p2">Point 2 of the shared edge</param>
	/// <param name="t">This triangle's new neighbor</param>
	private void MarkNeighbor(TriangulationPoint p1, TriangulationPoint p2, DelaunayTriangle t)
	{
		if ((p1 == Points[2] && p2 == Points[1]) || (p1 == Points[1] && p2 == Points[2]))
		{
			Neighbors[0] = t;
		}
		else if ((p1 == Points[0] && p2 == Points[2]) || (p1 == Points[2] && p2 == Points[0]))
		{
			Neighbors[1] = t;
		}
		else if ((p1 == Points[0] && p2 == Points[1]) || (p1 == Points[1] && p2 == Points[0]))
		{
			Neighbors[2] = t;
		}
	}

	/// <summary>
	/// Exhaustive search to update neighbor pointers
	/// </summary>
	public void MarkNeighbor(DelaunayTriangle t)
	{
		if (t.Contains(Points[1], Points[2]))
		{
			Neighbors[0] = t;
			t.MarkNeighbor(Points[1], Points[2], this);
		}
		else if (t.Contains(Points[0], Points[2]))
		{
			Neighbors[1] = t;
			t.MarkNeighbor(Points[0], Points[2], this);
		}
		else if (t.Contains(Points[0], Points[1]))
		{
			Neighbors[2] = t;
			t.MarkNeighbor(Points[0], Points[1], this);
		}
	}

	public void ClearNeighbors()
	{
		ref Halfling.Physics2D.Common.Decomposition.CDT.Util.FixedArray3<DelaunayTriangle> neighbors = ref Neighbors;
		ref Halfling.Physics2D.Common.Decomposition.CDT.Util.FixedArray3<DelaunayTriangle> neighbors2 = ref Neighbors;
		DelaunayTriangle delaunayTriangle = (Neighbors[2] = null);
		DelaunayTriangle value = (neighbors2[1] = delaunayTriangle);
		neighbors[0] = value;
	}

	public void ClearNeighbor(DelaunayTriangle triangle)
	{
		if (Neighbors[0] == triangle)
		{
			Neighbors[0] = null;
		}
		else if (Neighbors[1] == triangle)
		{
			Neighbors[1] = null;
		}
		else
		{
			Neighbors[2] = null;
		}
	}

	/// Clears all references to all other triangles and points
	public void Clear()
	{
		for (int i = 0; i < 3; i++)
		{
			Neighbors[i]?.ClearNeighbor(this);
		}
		ClearNeighbors();
		ref Halfling.Physics2D.Common.Decomposition.CDT.Util.FixedArray3<TriangulationPoint> points = ref Points;
		ref Halfling.Physics2D.Common.Decomposition.CDT.Util.FixedArray3<TriangulationPoint> points2 = ref Points;
		TriangulationPoint triangulationPoint = (Points[2] = null);
		TriangulationPoint value = (points2[1] = triangulationPoint);
		points[0] = value;
	}

	/// <param name="t">Opposite triangle</param>
	/// <param name="p">The point in t that isn't shared between the triangles</param>
	public TriangulationPoint OppositePoint(DelaunayTriangle t, TriangulationPoint p)
	{
		return PointCW(t.PointCW(p));
	}

	public DelaunayTriangle NeighborCW(TriangulationPoint point)
	{
		return Neighbors[(Points.IndexOf(point) + 1) % 3];
	}

	public DelaunayTriangle NeighborCCW(TriangulationPoint point)
	{
		return Neighbors[(Points.IndexOf(point) + 2) % 3];
	}

	public DelaunayTriangle NeighborAcross(TriangulationPoint point)
	{
		return Neighbors[Points.IndexOf(point)];
	}

	public TriangulationPoint PointCCW(TriangulationPoint point)
	{
		return Points[(IndexOf(point) + 1) % 3];
	}

	public TriangulationPoint PointCW(TriangulationPoint point)
	{
		return Points[(IndexOf(point) + 2) % 3];
	}

	private void RotateCW()
	{
		TriangulationPoint t = Points[2];
		Points[2] = Points[1];
		Points[1] = Points[0];
		Points[0] = t;
	}

	/// <summary>
	/// Legalize triangle by rotating clockwise around oPoint
	/// </summary>
	/// <param name="oPoint">The origin point to rotate around</param>
	/// <param name="nPoint">???</param>
	public void Legalize(TriangulationPoint oPoint, TriangulationPoint nPoint)
	{
		RotateCW();
		Points[IndexCCW(oPoint)] = nPoint;
	}

	public override string ToString()
	{
		return Points[0]?.ToString() + "," + Points[1]?.ToString() + "," + Points[2];
	}

	/// <summary>
	/// Finalize edge marking
	/// </summary>
	public void MarkNeighborEdges()
	{
		for (int i = 0; i < 3; i++)
		{
			if (EdgeIsConstrained[i] && Neighbors[i] != null)
			{
				Neighbors[i].MarkConstrainedEdge(Points[(i + 1) % 3], Points[(i + 2) % 3]);
			}
		}
	}

	public void MarkEdge(DelaunayTriangle triangle)
	{
		for (int i = 0; i < 3; i++)
		{
			if (EdgeIsConstrained[i])
			{
				triangle.MarkConstrainedEdge(Points[(i + 1) % 3], Points[(i + 2) % 3]);
			}
		}
	}

	public void MarkEdge(List<DelaunayTriangle> tList)
	{
		foreach (DelaunayTriangle t in tList)
		{
			for (int i = 0; i < 3; i++)
			{
				if (t.EdgeIsConstrained[i])
				{
					MarkConstrainedEdge(t.Points[(i + 1) % 3], t.Points[(i + 2) % 3]);
				}
			}
		}
	}

	public void MarkConstrainedEdge(int index)
	{
		EdgeIsConstrained[index] = true;
	}

	public void MarkConstrainedEdge(DTSweepConstraint edge)
	{
		MarkConstrainedEdge(edge.P, edge.Q);
	}

	/// <summary>
	/// Mark edge as constrained
	/// </summary>
	public void MarkConstrainedEdge(TriangulationPoint p, TriangulationPoint q)
	{
		int i = EdgeIndex(p, q);
		if (i != -1)
		{
			EdgeIsConstrained[i] = true;
		}
	}

	public double Area()
	{
		double b = Points[0].X - Points[1].X;
		double h = Points[2].Y - Points[1].Y;
		return Mathx.Abs(b * h * 0.5);
	}

	public TriangulationPoint Centroid()
	{
		double cx = (Points[0].X + Points[1].X + Points[2].X) / 3.0;
		double cy = (Points[0].Y + Points[1].Y + Points[2].Y) / 3.0;
		return new TriangulationPoint(cx, cy);
	}

	/// <summary>
	/// Get the index of the neighbor that shares this edge (or -1 if it isn't shared)
	/// </summary>
	/// <returns>index of the shared edge or -1 if edge isn't shared</returns>
	public int EdgeIndex(TriangulationPoint p1, TriangulationPoint p2)
	{
		int i1 = Points.IndexOf(p1);
		int i2 = Points.IndexOf(p2);
		bool a = i1 == 0 || i2 == 0;
		bool b = i1 == 1 || i2 == 1;
		bool c = i1 == 2 || i2 == 2;
		if (b & c)
		{
			return 0;
		}
		if (a & c)
		{
			return 1;
		}
		if (a & b)
		{
			return 2;
		}
		return -1;
	}

	public bool GetConstrainedEdgeCCW(TriangulationPoint p)
	{
		return EdgeIsConstrained[(IndexOf(p) + 2) % 3];
	}

	public bool GetConstrainedEdgeCW(TriangulationPoint p)
	{
		return EdgeIsConstrained[(IndexOf(p) + 1) % 3];
	}

	public bool GetConstrainedEdgeAcross(TriangulationPoint p)
	{
		return EdgeIsConstrained[IndexOf(p)];
	}

	public void SetConstrainedEdgeCCW(TriangulationPoint p, bool ce)
	{
		EdgeIsConstrained[(IndexOf(p) + 2) % 3] = ce;
	}

	public void SetConstrainedEdgeCW(TriangulationPoint p, bool ce)
	{
		EdgeIsConstrained[(IndexOf(p) + 1) % 3] = ce;
	}

	public void SetConstrainedEdgeAcross(TriangulationPoint p, bool ce)
	{
		EdgeIsConstrained[IndexOf(p)] = ce;
	}

	public bool GetDelaunayEdgeCCW(TriangulationPoint p)
	{
		return EdgeIsDelaunay[(IndexOf(p) + 2) % 3];
	}

	public bool GetDelaunayEdgeCW(TriangulationPoint p)
	{
		return EdgeIsDelaunay[(IndexOf(p) + 1) % 3];
	}

	public bool GetDelaunayEdgeAcross(TriangulationPoint p)
	{
		return EdgeIsDelaunay[IndexOf(p)];
	}

	public void SetDelaunayEdgeCCW(TriangulationPoint p, bool ce)
	{
		EdgeIsDelaunay[(IndexOf(p) + 2) % 3] = ce;
	}

	public void SetDelaunayEdgeCW(TriangulationPoint p, bool ce)
	{
		EdgeIsDelaunay[(IndexOf(p) + 1) % 3] = ce;
	}

	public void SetDelaunayEdgeAcross(TriangulationPoint p, bool ce)
	{
		EdgeIsDelaunay[IndexOf(p)] = ce;
	}
}
