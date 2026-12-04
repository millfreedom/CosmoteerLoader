using System;
using System.Collections.Generic;

namespace Halfling.Physics2D.Common.Decomposition.CDT.Delaunay.Sweep;

internal static class DTSweep
{
	private const double PI_div2 = 1.5707963705062866;

	private const double PI_3div4 = 2.356194496154785;

	/// <summary>
	/// Triangulate simple polygon with holes
	/// </summary>
	public static void Triangulate(DTSweepContext tcx)
	{
		tcx.CreateAdvancingFront();
		Sweep(tcx);
		if (tcx.TriangulationMode == TriangulationMode.Polygon)
		{
			FinalizationPolygon(tcx);
		}
		else
		{
			FinalizationConvexHull(tcx);
		}
		tcx.Done();
	}

	/// <summary>
	/// Start sweeping the Y-sorted point set from bottom to top
	/// </summary>
	private static void Sweep(DTSweepContext tcx)
	{
		List<TriangulationPoint> points = tcx.Points;
		for (int i = 1; i < points.Count; i++)
		{
			TriangulationPoint point = points[i];
			AdvancingFrontNode node = PointEvent(tcx, point);
			if (!point.HasEdges)
			{
				continue;
			}
			foreach (DTSweepConstraint e in point.Edges)
			{
				EdgeEvent(tcx, e, node);
			}
		}
	}

	/// <summary>
	/// If this is a Delaunay Triangulation of a pointset we need to fill so the triangle mesh gets a ConvexHull
	/// </summary>
	private static void FinalizationConvexHull(DTSweepContext tcx)
	{
		AdvancingFrontNode n1 = tcx.aFront.Head.Next;
		AdvancingFrontNode n2 = n1.Next;
		TurnAdvancingFrontConvex(tcx, n1, n2);
		n1 = tcx.aFront.Tail.Prev;
		DelaunayTriangle t1;
		if (n1.Triangle.Contains(n1.Next.Point) && n1.Triangle.Contains(n1.Prev.Point))
		{
			t1 = n1.Triangle.NeighborAcross(n1.Point);
			RotateTrianglePair(n1.Triangle, n1.Point, t1, t1.OppositePoint(n1.Triangle, n1.Point));
			tcx.MapTriangleToNodes(n1.Triangle);
			tcx.MapTriangleToNodes(t1);
		}
		n1 = tcx.aFront.Head.Next;
		if (n1.Triangle.Contains(n1.Prev.Point) && n1.Triangle.Contains(n1.Next.Point))
		{
			t1 = n1.Triangle.NeighborAcross(n1.Point);
			RotateTrianglePair(n1.Triangle, n1.Point, t1, t1.OppositePoint(n1.Triangle, n1.Point));
			tcx.MapTriangleToNodes(n1.Triangle);
			tcx.MapTriangleToNodes(t1);
		}
		TriangulationPoint first = tcx.aFront.Head.Point;
		n2 = tcx.aFront.Tail.Prev;
		t1 = n2.Triangle;
		TriangulationPoint p1 = n2.Point;
		n2.Triangle = null;
		DelaunayTriangle t2;
		while (true)
		{
			tcx.RemoveFromList(t1);
			p1 = t1.PointCCW(p1);
			if (p1 == first)
			{
				break;
			}
			t2 = t1.NeighborCCW(p1);
			t1.Clear();
			t1 = t2;
		}
		first = tcx.aFront.Head.Next.Point;
		p1 = t1.PointCW(tcx.aFront.Head.Point);
		t2 = t1.NeighborCW(tcx.aFront.Head.Point);
		t1.Clear();
		t1 = t2;
		while (p1 != first)
		{
			tcx.RemoveFromList(t1);
			p1 = t1.PointCCW(p1);
			t2 = t1.NeighborCCW(p1);
			t1.Clear();
			t1 = t2;
		}
		tcx.aFront.Head = tcx.aFront.Head.Next;
		tcx.aFront.Head.Prev = null;
		tcx.aFront.Tail = tcx.aFront.Tail.Prev;
		tcx.aFront.Tail.Next = null;
		tcx.FinalizeTriangulation();
	}

	/// <summary>
	/// We will traverse the entire advancing front and fill it to form a convex hull.
	/// </summary>
	private static void TurnAdvancingFrontConvex(DTSweepContext tcx, AdvancingFrontNode b, AdvancingFrontNode c)
	{
		AdvancingFrontNode first = b;
		while (c != tcx.aFront.Tail)
		{
			if (TriangulationUtil.Orient2d(b.Point, c.Point, c.Next.Point) == Orientation.CCW)
			{
				Fill(tcx, c);
				c = c.Next;
			}
			else if (b != first && TriangulationUtil.Orient2d(b.Prev.Point, b.Point, c.Point) == Orientation.CCW)
			{
				Fill(tcx, b);
				b = b.Prev;
			}
			else
			{
				b = c;
				c = c.Next;
			}
		}
	}

	private static void FinalizationPolygon(DTSweepContext tcx)
	{
		DelaunayTriangle t = tcx.aFront.Head.Next.Triangle;
		TriangulationPoint p = tcx.aFront.Head.Next.Point;
		while (!t.GetConstrainedEdgeCW(p))
		{
			t = t.NeighborCCW(p);
		}
		tcx.MeshClean(t);
	}

	/// <summary>
	/// Find closes node to the left of the new point and
	/// create a new triangle. If needed new holes and basins
	/// will be filled to.
	/// </summary>
	private static AdvancingFrontNode PointEvent(DTSweepContext tcx, TriangulationPoint point)
	{
		AdvancingFrontNode node = tcx.LocateNode(point);
		AdvancingFrontNode newNode = NewFrontTriangle(tcx, point, node);
		if (point.X <= node.Point.X + TriangulationUtil.EPSILON)
		{
			Fill(tcx, node);
		}
		tcx.AddNode(newNode);
		FillAdvancingFront(tcx, newNode);
		return newNode;
	}

	/// <summary>
	/// Creates a new front triangle and legalize it
	/// </summary>
	private static AdvancingFrontNode NewFrontTriangle(DTSweepContext tcx, TriangulationPoint point, AdvancingFrontNode node)
	{
		DelaunayTriangle triangle = new DelaunayTriangle(point, node.Point, node.Next.Point);
		triangle.MarkNeighbor(node.Triangle);
		tcx.Triangles.Add(triangle);
		AdvancingFrontNode newNode = new AdvancingFrontNode(point);
		newNode.Next = node.Next;
		newNode.Prev = node;
		node.Next.Prev = newNode;
		node.Next = newNode;
		tcx.AddNode(newNode);
		if (!Legalize(tcx, triangle))
		{
			tcx.MapTriangleToNodes(triangle);
		}
		return newNode;
	}

	private static void EdgeEvent(DTSweepContext tcx, DTSweepConstraint edge, AdvancingFrontNode node)
	{
		try
		{
			tcx.EdgeEvent.ConstrainedEdge = edge;
			tcx.EdgeEvent.Right = edge.P.X > edge.Q.X;
			if (!IsEdgeSideOfTriangle(node.Triangle, edge.P, edge.Q))
			{
				FillEdgeEvent(tcx, edge, node);
				EdgeEvent(tcx, edge.P, edge.Q, node.Triangle, edge.Q);
			}
		}
		catch (PointOnEdgeException)
		{
		}
	}

	private static void FillEdgeEvent(DTSweepContext tcx, DTSweepConstraint edge, AdvancingFrontNode node)
	{
		if (tcx.EdgeEvent.Right)
		{
			FillRightAboveEdgeEvent(tcx, edge, node);
		}
		else
		{
			FillLeftAboveEdgeEvent(tcx, edge, node);
		}
	}

	private static void FillRightConcaveEdgeEvent(DTSweepContext tcx, DTSweepConstraint edge, AdvancingFrontNode node)
	{
		Fill(tcx, node.Next);
		if (node.Next.Point != edge.P && TriangulationUtil.Orient2d(edge.Q, node.Next.Point, edge.P) == Orientation.CCW && TriangulationUtil.Orient2d(node.Point, node.Next.Point, node.Next.Next.Point) == Orientation.CCW)
		{
			FillRightConcaveEdgeEvent(tcx, edge, node);
		}
	}

	private static void FillRightConvexEdgeEvent(DTSweepContext tcx, DTSweepConstraint edge, AdvancingFrontNode node)
	{
		if (TriangulationUtil.Orient2d(node.Next.Point, node.Next.Next.Point, node.Next.Next.Next.Point) == Orientation.CCW)
		{
			FillRightConcaveEdgeEvent(tcx, edge, node.Next);
		}
		else if (TriangulationUtil.Orient2d(edge.Q, node.Next.Next.Point, edge.P) == Orientation.CCW)
		{
			FillRightConvexEdgeEvent(tcx, edge, node.Next);
		}
	}

	private static void FillRightBelowEdgeEvent(DTSweepContext tcx, DTSweepConstraint edge, AdvancingFrontNode node)
	{
		if (node.Point.X < edge.P.X)
		{
			if (TriangulationUtil.Orient2d(node.Point, node.Next.Point, node.Next.Next.Point) == Orientation.CCW)
			{
				FillRightConcaveEdgeEvent(tcx, edge, node);
				return;
			}
			FillRightConvexEdgeEvent(tcx, edge, node);
			FillRightBelowEdgeEvent(tcx, edge, node);
		}
	}

	private static void FillRightAboveEdgeEvent(DTSweepContext tcx, DTSweepConstraint edge, AdvancingFrontNode node)
	{
		while (node.Next.Point.X < edge.P.X)
		{
			Orientation o1 = TriangulationUtil.Orient2d(edge.Q, node.Next.Point, edge.P);
			if (o1 == Orientation.CCW)
			{
				FillRightBelowEdgeEvent(tcx, edge, node);
			}
			else
			{
				node = node.Next;
			}
		}
	}

	private static void FillLeftConvexEdgeEvent(DTSweepContext tcx, DTSweepConstraint edge, AdvancingFrontNode node)
	{
		if (TriangulationUtil.Orient2d(node.Prev.Point, node.Prev.Prev.Point, node.Prev.Prev.Prev.Point) == Orientation.CW)
		{
			FillLeftConcaveEdgeEvent(tcx, edge, node.Prev);
		}
		else if (TriangulationUtil.Orient2d(edge.Q, node.Prev.Prev.Point, edge.P) == Orientation.CW)
		{
			FillLeftConvexEdgeEvent(tcx, edge, node.Prev);
		}
	}

	private static void FillLeftConcaveEdgeEvent(DTSweepContext tcx, DTSweepConstraint edge, AdvancingFrontNode node)
	{
		Fill(tcx, node.Prev);
		if (node.Prev.Point != edge.P && TriangulationUtil.Orient2d(edge.Q, node.Prev.Point, edge.P) == Orientation.CW && TriangulationUtil.Orient2d(node.Point, node.Prev.Point, node.Prev.Prev.Point) == Orientation.CW)
		{
			FillLeftConcaveEdgeEvent(tcx, edge, node);
		}
	}

	private static void FillLeftBelowEdgeEvent(DTSweepContext tcx, DTSweepConstraint edge, AdvancingFrontNode node)
	{
		if (node.Point.X > edge.P.X)
		{
			if (TriangulationUtil.Orient2d(node.Point, node.Prev.Point, node.Prev.Prev.Point) == Orientation.CW)
			{
				FillLeftConcaveEdgeEvent(tcx, edge, node);
				return;
			}
			FillLeftConvexEdgeEvent(tcx, edge, node);
			FillLeftBelowEdgeEvent(tcx, edge, node);
		}
	}

	private static void FillLeftAboveEdgeEvent(DTSweepContext tcx, DTSweepConstraint edge, AdvancingFrontNode node)
	{
		while (node.Prev.Point.X > edge.P.X)
		{
			if (TriangulationUtil.Orient2d(edge.Q, node.Prev.Point, edge.P) == Orientation.CW)
			{
				FillLeftBelowEdgeEvent(tcx, edge, node);
			}
			else
			{
				node = node.Prev;
			}
		}
	}

	private static bool IsEdgeSideOfTriangle(DelaunayTriangle triangle, TriangulationPoint ep, TriangulationPoint eq)
	{
		int index = triangle.EdgeIndex(ep, eq);
		if (index != -1)
		{
			triangle.MarkConstrainedEdge(index);
			triangle = triangle.Neighbors[index];
			triangle?.MarkConstrainedEdge(ep, eq);
			return true;
		}
		return false;
	}

	private static void EdgeEvent(DTSweepContext tcx, TriangulationPoint ep, TriangulationPoint eq, DelaunayTriangle triangle, TriangulationPoint point)
	{
		if (IsEdgeSideOfTriangle(triangle, ep, eq))
		{
			return;
		}
		TriangulationPoint p1 = triangle.PointCCW(point);
		Orientation o1 = TriangulationUtil.Orient2d(eq, p1, ep);
		if (o1 == Orientation.Collinear)
		{
			if (triangle.Contains(eq, p1))
			{
				triangle.MarkConstrainedEdge(eq, p1);
				tcx.EdgeEvent.ConstrainedEdge.Q = p1;
				triangle = triangle.NeighborAcross(point);
				EdgeEvent(tcx, ep, p1, triangle, p1);
				return;
			}
			throw new PointOnEdgeException("EdgeEvent - Point on constrained edge not supported yet");
		}
		TriangulationPoint p2 = triangle.PointCW(point);
		Orientation o2 = TriangulationUtil.Orient2d(eq, p2, ep);
		if (o2 == Orientation.Collinear)
		{
			if (!triangle.Contains(eq, p2))
			{
				throw new PointOnEdgeException("EdgeEvent - Point on constrained edge not supported yet");
			}
			triangle.MarkConstrainedEdge(eq, p2);
			tcx.EdgeEvent.ConstrainedEdge.Q = p2;
			triangle = triangle.NeighborAcross(point);
			EdgeEvent(tcx, ep, p2, triangle, p2);
		}
		else if (o1 == o2)
		{
			triangle = ((o1 != Orientation.CW) ? triangle.NeighborCW(point) : triangle.NeighborCCW(point));
			EdgeEvent(tcx, ep, eq, triangle, point);
		}
		else
		{
			FlipEdgeEvent(tcx, ep, eq, triangle, point);
		}
	}

	private static void FlipEdgeEvent(DTSweepContext tcx, TriangulationPoint ep, TriangulationPoint eq, DelaunayTriangle t, TriangulationPoint p)
	{
		DelaunayTriangle ot = t.NeighborAcross(p);
		TriangulationPoint op = ot.OppositePoint(t, p);
		if (ot == null)
		{
			throw new InvalidOperationException("[BUG:FIXME] FLIP failed due to missing triangle");
		}
		if (t.GetConstrainedEdgeAcross(p))
		{
			throw new Exception("Intersecting Constraints");
		}
		if (TriangulationUtil.InScanArea(p, t.PointCCW(p), t.PointCW(p), op))
		{
			RotateTrianglePair(t, p, ot, op);
			tcx.MapTriangleToNodes(t);
			tcx.MapTriangleToNodes(ot);
			if (p == eq && op == ep)
			{
				if (eq == tcx.EdgeEvent.ConstrainedEdge.Q && ep == tcx.EdgeEvent.ConstrainedEdge.P)
				{
					t.MarkConstrainedEdge(ep, eq);
					ot.MarkConstrainedEdge(ep, eq);
					Legalize(tcx, t);
					Legalize(tcx, ot);
				}
			}
			else
			{
				Orientation o = TriangulationUtil.Orient2d(eq, op, ep);
				t = NextFlipTriangle(tcx, o, t, ot, p, op);
				FlipEdgeEvent(tcx, ep, eq, t, p);
			}
		}
		else
		{
			TriangulationPoint newP = NextFlipPoint(ep, eq, ot, op);
			FlipScanEdgeEvent(tcx, ep, eq, t, ot, newP);
			EdgeEvent(tcx, ep, eq, t, p);
		}
	}

	/// <summary>
	/// When we need to traverse from one triangle to the next we need
	/// the point in current triangle that is the opposite point to the next
	/// triangle.
	/// </summary>
	private static TriangulationPoint NextFlipPoint(TriangulationPoint ep, TriangulationPoint eq, DelaunayTriangle ot, TriangulationPoint op)
	{
		return TriangulationUtil.Orient2d(eq, op, ep) switch
		{
			Orientation.CW => ot.PointCCW(op), 
			Orientation.CCW => ot.PointCW(op), 
			_ => throw new PointOnEdgeException("Point on constrained edge not supported yet"), 
		};
	}

	/// <summary>
	/// After a flip we have two triangles and know that only one will still be
	/// intersecting the edge. So decide which to contiune with and legalize the other
	/// </summary>
	/// <param name="tcx"></param>
	/// <param name="o">should be the result of an TriangulationUtil.orient2d( eq, op, ep )</param>
	/// <param name="t">triangle 1</param>
	/// <param name="ot">triangle 2</param>
	/// <param name="p">a point shared by both triangles</param>
	/// <param name="op">another point shared by both triangles</param>
	/// <returns>returns the triangle still intersecting the edge</returns>
	private static DelaunayTriangle NextFlipTriangle(DTSweepContext tcx, Orientation o, DelaunayTriangle t, DelaunayTriangle ot, TriangulationPoint p, TriangulationPoint op)
	{
		int edgeIndex;
		if (o == Orientation.CCW)
		{
			edgeIndex = ot.EdgeIndex(p, op);
			ot.EdgeIsDelaunay[edgeIndex] = true;
			Legalize(tcx, ot);
			ot.EdgeIsDelaunay.Clear();
			return t;
		}
		edgeIndex = t.EdgeIndex(p, op);
		t.EdgeIsDelaunay[edgeIndex] = true;
		Legalize(tcx, t);
		t.EdgeIsDelaunay.Clear();
		return ot;
	}

	/// <summary>
	/// Scan part of the FlipScan algorithm.
	/// When a triangle pair isn't flippable we will scan for the next
	/// point that is inside the flip triangle scan area. When found
	/// we generate a new flipEdgeEvent
	/// </summary>
	/// <param name="tcx"></param>
	/// <param name="ep">last point on the edge we are traversing</param>
	/// <param name="eq">first point on the edge we are traversing</param>
	/// <param name="flipTriangle">the current triangle sharing the point eq with edge</param>
	/// <param name="t"></param>
	/// <param name="p"></param>
	private static void FlipScanEdgeEvent(DTSweepContext tcx, TriangulationPoint ep, TriangulationPoint eq, DelaunayTriangle flipTriangle, DelaunayTriangle t, TriangulationPoint p)
	{
		DelaunayTriangle ot = t.NeighborAcross(p);
		TriangulationPoint op = ot.OppositePoint(t, p);
		if (ot == null)
		{
			throw new Exception("[BUG:FIXME] FLIP failed due to missing triangle");
		}
		if (TriangulationUtil.InScanArea(eq, flipTriangle.PointCCW(eq), flipTriangle.PointCW(eq), op))
		{
			FlipEdgeEvent(tcx, eq, op, ot, op);
			return;
		}
		TriangulationPoint newP = NextFlipPoint(ep, eq, ot, op);
		FlipScanEdgeEvent(tcx, ep, eq, flipTriangle, ot, newP);
	}

	/// <summary>
	/// Fills holes in the Advancing Front
	/// </summary>
	private static void FillAdvancingFront(DTSweepContext tcx, AdvancingFrontNode n)
	{
		AdvancingFrontNode node = n.Next;
		while (node.HasNext && !LargeHole_DontFill(node))
		{
			Fill(tcx, node);
			node = node.Next;
		}
		node = n.Prev;
		while (node.HasPrev && !LargeHole_DontFill(node))
		{
			double angle = HoleAngle(node);
			if (angle > 1.5707963705062866 || angle < -1.5707963705062866)
			{
				break;
			}
			Fill(tcx, node);
			node = node.Prev;
		}
		if (n.HasNext && n.Next.HasNext)
		{
			double angle = BasinAngle(n);
			if (angle < 2.356194496154785)
			{
				FillBasin(tcx, n);
			}
		}
	}

	private static bool LargeHole_DontFill(AdvancingFrontNode node)
	{
		AdvancingFrontNode nextNode = node.Next;
		AdvancingFrontNode prevNode = node.Prev;
		if (!AngleExceeds90Degrees(node.Point, nextNode.Point, prevNode.Point))
		{
			return false;
		}
		AdvancingFrontNode next2Node = nextNode.Next;
		if (next2Node != null && !AngleExceedsPlus90DegreesOrIsNegative(node.Point, next2Node.Point, prevNode.Point))
		{
			return false;
		}
		AdvancingFrontNode prev2Node = prevNode.Prev;
		if (prev2Node != null && !AngleExceedsPlus90DegreesOrIsNegative(node.Point, nextNode.Point, prev2Node.Point))
		{
			return false;
		}
		return true;
	}

	private static bool AngleExceeds90Degrees(TriangulationPoint origin, TriangulationPoint pa, TriangulationPoint pb)
	{
		double angle = Angle(origin, pa, pb);
		return angle > 1.5707963705062866 || angle < -1.5707963705062866;
	}

	private static bool AngleExceedsPlus90DegreesOrIsNegative(TriangulationPoint origin, TriangulationPoint pa, TriangulationPoint pb)
	{
		double angle = Angle(origin, pa, pb);
		return angle > 1.5707963705062866 || angle < 0.0;
	}

	private static double Angle(TriangulationPoint origin, TriangulationPoint pa, TriangulationPoint pb)
	{
		double px = origin.X;
		double py = origin.Y;
		double ax = pa.X - px;
		double ay = pa.Y - py;
		double bx = pb.X - px;
		double by = pb.Y - py;
		double x = ax * by - ay * bx;
		double y = ax * bx + ay * by;
		return Mathx.Atan2(x, y);
	}

	/// <summary>
	/// Fills a basin that has formed on the Advancing Front to the right
	/// of given node.
	/// First we decide a left,bottom and right node that forms the
	/// boundaries of the basin. Then we do a reqursive fill.
	/// </summary>
	/// <param name="tcx"></param>
	/// <param name="node">starting node, this or next node will be left node</param>
	private static void FillBasin(DTSweepContext tcx, AdvancingFrontNode node)
	{
		if (TriangulationUtil.Orient2d(node.Point, node.Next.Point, node.Next.Next.Point) == Orientation.CCW)
		{
			tcx.Basin.leftNode = node;
		}
		else
		{
			tcx.Basin.leftNode = node.Next;
		}
		tcx.Basin.bottomNode = tcx.Basin.leftNode;
		while (tcx.Basin.bottomNode.HasNext && tcx.Basin.bottomNode.Point.Y >= tcx.Basin.bottomNode.Next.Point.Y)
		{
			tcx.Basin.bottomNode = tcx.Basin.bottomNode.Next;
		}
		if (tcx.Basin.bottomNode != tcx.Basin.leftNode)
		{
			tcx.Basin.rightNode = tcx.Basin.bottomNode;
			while (tcx.Basin.rightNode.HasNext && tcx.Basin.rightNode.Point.Y < tcx.Basin.rightNode.Next.Point.Y)
			{
				tcx.Basin.rightNode = tcx.Basin.rightNode.Next;
			}
			if (tcx.Basin.rightNode != tcx.Basin.bottomNode)
			{
				tcx.Basin.width = tcx.Basin.rightNode.Point.X - tcx.Basin.leftNode.Point.X;
				tcx.Basin.leftHighest = tcx.Basin.leftNode.Point.Y > tcx.Basin.rightNode.Point.Y;
				FillBasinReq(tcx, tcx.Basin.bottomNode);
			}
		}
	}

	/// <summary>
	/// Recursive algorithm to fill a Basin with triangles
	/// </summary>
	private static void FillBasinReq(DTSweepContext tcx, AdvancingFrontNode node)
	{
		if (IsShallow(tcx, node))
		{
			return;
		}
		Fill(tcx, node);
		if (node.Prev == tcx.Basin.leftNode && node.Next == tcx.Basin.rightNode)
		{
			return;
		}
		if (node.Prev == tcx.Basin.leftNode)
		{
			if (TriangulationUtil.Orient2d(node.Point, node.Next.Point, node.Next.Next.Point) == Orientation.CW)
			{
				return;
			}
			node = node.Next;
		}
		else if (node.Next != tcx.Basin.rightNode)
		{
			node = ((!(node.Prev.Point.Y < node.Next.Point.Y)) ? node.Next : node.Prev);
		}
		else
		{
			Orientation o = TriangulationUtil.Orient2d(node.Point, node.Prev.Point, node.Prev.Prev.Point);
			if (o == Orientation.CCW)
			{
				return;
			}
			node = node.Prev;
		}
		FillBasinReq(tcx, node);
	}

	private static bool IsShallow(DTSweepContext tcx, AdvancingFrontNode node)
	{
		double height = ((!tcx.Basin.leftHighest) ? (tcx.Basin.rightNode.Point.Y - node.Point.Y) : (tcx.Basin.leftNode.Point.Y - node.Point.Y));
		if (tcx.Basin.width > height)
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// ???
	/// </summary>
	/// <param name="node">middle node</param>
	/// <returns>the angle between 3 front nodes</returns>
	private static double HoleAngle(AdvancingFrontNode node)
	{
		double px = node.Point.X;
		double py = node.Point.Y;
		double ax = node.Next.Point.X - px;
		double ay = node.Next.Point.Y - py;
		double bx = node.Prev.Point.X - px;
		double by = node.Prev.Point.Y - py;
		return Mathx.Atan2(ax * by - ay * bx, ax * bx + ay * by);
	}

	/// <summary>
	/// The basin angle is decided against the horizontal line [1,0]
	/// </summary>
	private static double BasinAngle(AdvancingFrontNode node)
	{
		double ax = node.Point.X - node.Next.Next.Point.X;
		double ay = node.Point.Y - node.Next.Next.Point.Y;
		return Mathx.Atan2(ay, ax);
	}

	/// <summary>
	/// Adds a triangle to the advancing front to fill a hole.
	/// </summary>
	/// <param name="tcx"></param>
	/// <param name="node">middle node, that is the bottom of the hole</param>
	private static void Fill(DTSweepContext tcx, AdvancingFrontNode node)
	{
		DelaunayTriangle triangle = new DelaunayTriangle(node.Prev.Point, node.Point, node.Next.Point);
		triangle.MarkNeighbor(node.Prev.Triangle);
		triangle.MarkNeighbor(node.Triangle);
		tcx.Triangles.Add(triangle);
		node.Prev.Next = node.Next;
		node.Next.Prev = node.Prev;
		tcx.RemoveNode(node);
		if (!Legalize(tcx, triangle))
		{
			tcx.MapTriangleToNodes(triangle);
		}
	}

	/// <summary>
	/// Returns true if triangle was legalized
	/// </summary>
	private static bool Legalize(DTSweepContext tcx, DelaunayTriangle t)
	{
		for (int i = 0; i < 3; i++)
		{
			if (t.EdgeIsDelaunay[i])
			{
				continue;
			}
			DelaunayTriangle ot = t.Neighbors[i];
			if (ot == null)
			{
				continue;
			}
			TriangulationPoint p = t.Points[i];
			TriangulationPoint op = ot.OppositePoint(t, p);
			int oi = ot.IndexOf(op);
			if (ot.EdgeIsConstrained[oi] || ot.EdgeIsDelaunay[oi])
			{
				t.EdgeIsConstrained[i] = ot.EdgeIsConstrained[oi];
			}
			else if (TriangulationUtil.SmartIncircle(p, t.PointCCW(p), t.PointCW(p), op))
			{
				t.EdgeIsDelaunay[i] = true;
				ot.EdgeIsDelaunay[oi] = true;
				RotateTrianglePair(t, p, ot, op);
				if (!Legalize(tcx, t))
				{
					tcx.MapTriangleToNodes(t);
				}
				if (!Legalize(tcx, ot))
				{
					tcx.MapTriangleToNodes(ot);
				}
				t.EdgeIsDelaunay[i] = false;
				ot.EdgeIsDelaunay[oi] = false;
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Rotates a triangle pair one vertex CW
	///       n2                    n2
	///  P +-----+             P +-----+
	///    | t  /|               |\  t |
	///    |   / |               | \   |
	///  n1|  /  |n3           n1|  \  |n3
	///    | /   |    after CW   |   \ |
	///    |/ oT |               | oT \|
	///    +-----+ oP            +-----+
	///       n4                    n4
	/// </summary>
	private static void RotateTrianglePair(DelaunayTriangle t, TriangulationPoint p, DelaunayTriangle ot, TriangulationPoint op)
	{
		DelaunayTriangle n1 = t.NeighborCCW(p);
		DelaunayTriangle n2 = t.NeighborCW(p);
		DelaunayTriangle n3 = ot.NeighborCCW(op);
		DelaunayTriangle n4 = ot.NeighborCW(op);
		bool ce1 = t.GetConstrainedEdgeCCW(p);
		bool ce2 = t.GetConstrainedEdgeCW(p);
		bool ce3 = ot.GetConstrainedEdgeCCW(op);
		bool ce4 = ot.GetConstrainedEdgeCW(op);
		bool de1 = t.GetDelaunayEdgeCCW(p);
		bool de2 = t.GetDelaunayEdgeCW(p);
		bool de3 = ot.GetDelaunayEdgeCCW(op);
		bool de4 = ot.GetDelaunayEdgeCW(op);
		t.Legalize(p, op);
		ot.Legalize(op, p);
		ot.SetDelaunayEdgeCCW(p, de1);
		t.SetDelaunayEdgeCW(p, de2);
		t.SetDelaunayEdgeCCW(op, de3);
		ot.SetDelaunayEdgeCW(op, de4);
		ot.SetConstrainedEdgeCCW(p, ce1);
		t.SetConstrainedEdgeCW(p, ce2);
		t.SetConstrainedEdgeCCW(op, ce3);
		ot.SetConstrainedEdgeCW(op, ce4);
		t.Neighbors.Clear();
		ot.Neighbors.Clear();
		if (n1 != null)
		{
			ot.MarkNeighbor(n1);
		}
		if (n2 != null)
		{
			t.MarkNeighbor(n2);
		}
		if (n3 != null)
		{
			t.MarkNeighbor(n3);
		}
		if (n4 != null)
		{
			ot.MarkNeighbor(n4);
		}
		t.MarkNeighbor(ot);
	}
}
