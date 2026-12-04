namespace Halfling.Physics2D.Common.Decomposition.CDT.Delaunay.Sweep;

/// @author Thomas Åhlén, thahlen@gmail.com
internal class DTSweepContext : TriangulationContext
{
	public class DTSweepBasin
	{
		public AdvancingFrontNode bottomNode;

		public bool leftHighest;

		public AdvancingFrontNode leftNode;

		public AdvancingFrontNode rightNode;

		public double width;
	}

	public class DTSweepEdgeEvent
	{
		public DTSweepConstraint ConstrainedEdge;

		public bool Right;
	}

	private const float ALPHA = 0.3f;

	public DTSweepBasin Basin = new DTSweepBasin();

	public DTSweepEdgeEvent EdgeEvent = new DTSweepEdgeEvent();

	private DTSweepPointComparator _comparator = new DTSweepPointComparator();

	public AdvancingFront aFront;

	public TriangulationPoint Head { get; set; }

	public TriangulationPoint Tail { get; set; }

	public DTSweepContext()
	{
		Clear();
	}

	public void RemoveFromList(DelaunayTriangle triangle)
	{
		Triangles.Remove(triangle);
	}

	public void MeshClean(DelaunayTriangle triangle)
	{
		MeshCleanReq(triangle);
	}

	private void MeshCleanReq(DelaunayTriangle triangle)
	{
		if (triangle == null || triangle.IsInterior)
		{
			return;
		}
		triangle.IsInterior = true;
		Triangulatable.AddTriangle(triangle);
		for (int i = 0; i < 3; i++)
		{
			if (!triangle.EdgeIsConstrained[i])
			{
				MeshCleanReq(triangle.Neighbors[i]);
			}
		}
	}

	public override void Clear()
	{
		base.Clear();
		Triangles.Clear();
	}

	public void AddNode(AdvancingFrontNode node)
	{
		aFront.AddNode(node);
	}

	public void RemoveNode(AdvancingFrontNode node)
	{
		aFront.RemoveNode(node);
	}

	public AdvancingFrontNode LocateNode(TriangulationPoint point)
	{
		return aFront.LocateNode(point);
	}

	public void CreateAdvancingFront()
	{
		DelaunayTriangle iTriangle = new DelaunayTriangle(Points[0], Tail, Head);
		Triangles.Add(iTriangle);
		AdvancingFrontNode head = new AdvancingFrontNode(iTriangle.Points[1]);
		head.Triangle = iTriangle;
		AdvancingFrontNode middle = new AdvancingFrontNode(iTriangle.Points[0]);
		middle.Triangle = iTriangle;
		AdvancingFrontNode tail = new AdvancingFrontNode(iTriangle.Points[2]);
		aFront = new AdvancingFront(head, tail);
		aFront.AddNode(middle);
		aFront.Head.Next = middle;
		middle.Next = aFront.Tail;
		middle.Prev = aFront.Head;
		aFront.Tail.Prev = middle;
	}

	/// <summary>
	/// Try to map a node to all sides of this triangle that don't have
	/// a neighbor.
	/// </summary>
	public void MapTriangleToNodes(DelaunayTriangle t)
	{
		for (int i = 0; i < 3; i++)
		{
			if (t.Neighbors[i] == null)
			{
				AdvancingFrontNode n = aFront.LocatePoint(t.PointCW(t.Points[i]));
				if (n != null)
				{
					n.Triangle = t;
				}
			}
		}
	}

	public override void PrepareTriangulation(Triangulatable t)
	{
		base.PrepareTriangulation(t);
		double xmin;
		double xmax = (xmin = Points[0].X);
		double ymin;
		double ymax = (ymin = Points[0].Y);
		foreach (TriangulationPoint p in Points)
		{
			if (p.X > xmax)
			{
				xmax = p.X;
			}
			if (p.X < xmin)
			{
				xmin = p.X;
			}
			if (p.Y > ymax)
			{
				ymax = p.Y;
			}
			if (p.Y < ymin)
			{
				ymin = p.Y;
			}
		}
		double deltaX = 0.30000001192092896 * (xmax - xmin);
		double deltaY = 0.30000001192092896 * (ymax - ymin);
		TriangulationPoint p2 = new TriangulationPoint(xmax + deltaX, ymin - deltaY);
		TriangulationPoint p3 = new TriangulationPoint(xmin - deltaX, ymin - deltaY);
		Head = p2;
		Tail = p3;
		Points.Sort(_comparator);
	}

	public void FinalizeTriangulation()
	{
		Triangulatable.AddTriangles(Triangles);
		Triangles.Clear();
	}

	public override TriangulationConstraint NewConstraint(TriangulationPoint a, TriangulationPoint b)
	{
		return new DTSweepConstraint(a, b);
	}
}
