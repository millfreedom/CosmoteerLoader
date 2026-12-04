using System;
using System.Text;

namespace Halfling.Physics2D.Common.Decomposition.CDT.Delaunay.Sweep;

/// @author Thomas Åhlen (thahlen@gmail.com)
internal class AdvancingFront
{
	public AdvancingFrontNode Head;

	protected AdvancingFrontNode Search;

	public AdvancingFrontNode Tail;

	public AdvancingFront(AdvancingFrontNode head, AdvancingFrontNode tail)
	{
		Head = head;
		Tail = tail;
		Search = head;
		AddNode(head);
		AddNode(tail);
	}

	public void AddNode(AdvancingFrontNode node)
	{
	}

	public void RemoveNode(AdvancingFrontNode node)
	{
	}

	public override string ToString()
	{
		StringBuilder sb = new StringBuilder();
		for (AdvancingFrontNode node = Head; node != Tail; node = node.Next)
		{
			sb.Append(node.Point.X).Append("->");
		}
		sb.Append(Tail.Point.X);
		return sb.ToString();
	}

	/// <summary>
	/// MM:  This seems to be used by LocateNode to guess a position in the implicit linked list of AdvancingFrontNodes near x
	///      Removed an overload that depended on this being exact
	/// </summary>
	private AdvancingFrontNode FindSearchNode(double x)
	{
		return Search;
	}

	/// <summary>
	/// We use a balancing tree to locate a node smaller or equal to given key value
	/// </summary>
	public AdvancingFrontNode LocateNode(TriangulationPoint point)
	{
		return LocateNode(point.X);
	}

	private AdvancingFrontNode LocateNode(double x)
	{
		AdvancingFrontNode node = FindSearchNode(x);
		if (x < node.Value)
		{
			while ((node = node.Prev) != null)
			{
				if (x >= node.Value)
				{
					Search = node;
					return node;
				}
			}
		}
		else
		{
			while ((node = node.Next) != null)
			{
				if (x < node.Value)
				{
					Search = node.Prev;
					return node.Prev;
				}
			}
		}
		return null;
	}

	/// <summary>
	/// This implementation will use simple node traversal algorithm to find a point on the front
	/// </summary>
	public AdvancingFrontNode LocatePoint(TriangulationPoint point)
	{
		double px = point.X;
		AdvancingFrontNode node = FindSearchNode(px);
		double nx = node.Point.X;
		if (px == nx)
		{
			if (point != node.Point)
			{
				if (point == node.Prev.Point)
				{
					node = node.Prev;
				}
				else
				{
					if (point != node.Next.Point)
					{
						throw new Exception("Failed to find Node for given afront point");
					}
					node = node.Next;
				}
			}
		}
		else if (px < nx)
		{
			while ((node = node.Prev) != null && point != node.Point)
			{
			}
		}
		else
		{
			while ((node = node.Next) != null && point != node.Point)
			{
			}
		}
		Search = node;
		return node;
	}
}
