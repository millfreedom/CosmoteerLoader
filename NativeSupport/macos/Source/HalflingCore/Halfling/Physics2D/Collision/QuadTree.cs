using System;
using System.Collections.Generic;
using System.Numerics;
using Halfling.Physics2D.Common;

namespace Halfling.Physics2D.Collision;

public class QuadTree<T>
{
	public int MaxBucket;

	public int MaxDepth;

	public List<Element<T>> Nodes;

	public AABB Span;

	public QuadTree<T>[] SubTrees;

	public bool IsPartitioned => SubTrees != null;

	public QuadTree(AABB span, int maxbucket, int maxdepth)
	{
		Span = span;
		Nodes = new List<Element<T>>();
		MaxBucket = maxbucket;
		MaxDepth = maxdepth;
	}

	/// <summary>
	/// returns the quadrant of span that entirely contains test. if none, return 0.
	/// </summary>
	/// <param name="span"></param>
	/// <param name="test"></param>
	/// <returns></returns>
	private int Partition(AABB span, AABB test)
	{
		if (span.Q1.Contains(ref test))
		{
			return 1;
		}
		if (span.Q2.Contains(ref test))
		{
			return 2;
		}
		if (span.Q3.Contains(ref test))
		{
			return 3;
		}
		if (span.Q4.Contains(ref test))
		{
			return 4;
		}
		return 0;
	}

	public void AddNode(Element<T> node)
	{
		if (!IsPartitioned)
		{
			if (Nodes.Count >= MaxBucket && MaxDepth > 0)
			{
				Nodes.Add(node);
				SubTrees = new QuadTree<T>[4];
				SubTrees[0] = new QuadTree<T>(Span.Q1, MaxBucket, MaxDepth - 1);
				SubTrees[1] = new QuadTree<T>(Span.Q2, MaxBucket, MaxDepth - 1);
				SubTrees[2] = new QuadTree<T>(Span.Q3, MaxBucket, MaxDepth - 1);
				SubTrees[3] = new QuadTree<T>(Span.Q4, MaxBucket, MaxDepth - 1);
				List<Element<T>> remNodes = new List<Element<T>>();
				foreach (Element<T> n in Nodes)
				{
					switch (Partition(Span, n.Span))
					{
					case 1:
						SubTrees[0].AddNode(n);
						break;
					case 2:
						SubTrees[1].AddNode(n);
						break;
					case 3:
						SubTrees[2].AddNode(n);
						break;
					case 4:
						SubTrees[3].AddNode(n);
						break;
					default:
						n.Parent = this;
						remNodes.Add(n);
						break;
					}
				}
				Nodes = remNodes;
			}
			else
			{
				node.Parent = this;
				Nodes.Add(node);
			}
		}
		else
		{
			switch (Partition(Span, node.Span))
			{
			case 1:
				SubTrees[0].AddNode(node);
				break;
			case 2:
				SubTrees[1].AddNode(node);
				break;
			case 3:
				SubTrees[2].AddNode(node);
				break;
			case 4:
				SubTrees[3].AddNode(node);
				break;
			default:
				node.Parent = this;
				Nodes.Add(node);
				break;
			}
		}
	}

	/// <summary>
	/// tests if ray intersects AABB
	/// </summary>
	/// <param name="aabb"></param>
	/// <returns></returns>
	public static bool RayCastAABB(AABB aabb, Vector2 p1, Vector2 p2)
	{
		AABB segmentAABB = new AABB
		{
			LowerBound = Vector2.Min(p1, p2),
			UpperBound = Vector2.Max(p1, p2)
		};
		if (!AABB.TestOverlap(ref aabb, ref segmentAABB))
		{
			return false;
		}
		Vector2 rayDir = p2 - p1;
		Vector2 norm = new Vector2(0f - rayDir.Y, rayDir.X);
		if (norm.Length() == 0f)
		{
			return true;
		}
		norm = Vector2.Normalize(norm);
		float dPos = Vector2.Dot(p1, norm);
		Vertices verts = aabb.Vertices;
		float d0 = Vector2.Dot(verts[0], norm) - dPos;
		for (int i = 1; i < 4; i++)
		{
			float d1 = Vector2.Dot(verts[i], norm) - dPos;
			if (Mathx.Sign(d1) != Mathx.Sign(d0))
			{
				return true;
			}
		}
		return false;
	}

	public void QueryAABB(Func<Element<T>, object, bool> callback, ref AABB searchR, out bool proceeded, object userData)
	{
		Stack<QuadTree<T>> stack = new Stack<QuadTree<T>>();
		stack.Push(this);
		while (stack.Count > 0)
		{
			QuadTree<T> qt = stack.Pop();
			if (!AABB.TestOverlap(ref searchR, ref qt.Span))
			{
				continue;
			}
			foreach (Element<T> n in qt.Nodes)
			{
				if (AABB.TestOverlap(ref searchR, ref n.Span) && !callback(n, userData))
				{
					proceeded = false;
					return;
				}
			}
			if (qt.IsPartitioned)
			{
				QuadTree<T>[] subTrees = qt.SubTrees;
				foreach (QuadTree<T> st in subTrees)
				{
					stack.Push(st);
				}
			}
		}
		proceeded = true;
	}

	public void RayCast(Func<RayCastInput, Element<T>, object, float> callback, ref RayCastInput input, out float maxFraction, object userData)
	{
		Stack<QuadTree<T>> stack = new Stack<QuadTree<T>>();
		stack.Push(this);
		maxFraction = input.MaxFraction;
		Vector2 p1 = input.Point1;
		Vector2 p2 = p1 + (input.Point2 - input.Point1) * maxFraction;
		Vector2 radiusOffset = new Vector2(input.Radius, input.Radius);
		RayCastInput subInput = default;
		while (stack.Count > 0)
		{
			QuadTree<T> qt = stack.Pop();
			AABB qtSpan = qt.Span;
			qtSpan.LowerBound -= radiusOffset;
			qtSpan.UpperBound += radiusOffset;
			if (!RayCastAABB(qtSpan, p1, p2))
			{
				continue;
			}
			foreach (Element<T> n in qt.Nodes)
			{
				AABB nSpan = n.Span;
				nSpan.LowerBound -= radiusOffset;
				nSpan.UpperBound += radiusOffset;
				if (RayCastAABB(nSpan, p1, p2))
				{
					subInput.Point1 = input.Point1;
					subInput.Point2 = input.Point2;
					subInput.MaxFraction = maxFraction;
					subInput.Radius = input.Radius;
					float value = callback(subInput, n, userData);
					if (value == 0f)
					{
						return;
					}
					if (!(value <= 0f))
					{
						maxFraction = value;
						p2 = p1 + (input.Point2 - input.Point1) * maxFraction;
					}
				}
			}
			if (qt.IsPartitioned)
			{
				QuadTree<T>[] subTrees = qt.SubTrees;
				foreach (QuadTree<T> st in subTrees)
				{
					stack.Push(st);
				}
			}
		}
	}

	public void GetAllNodesR(ref List<Element<T>> nodes)
	{
		nodes.AddRange(Nodes);
		if (IsPartitioned)
		{
			QuadTree<T>[] subTrees = SubTrees;
			foreach (QuadTree<T> st in subTrees)
			{
				st.GetAllNodesR(ref nodes);
			}
		}
	}

	public void RemoveNode(Element<T> node)
	{
		node.Parent.Nodes.Remove(node);
	}

	public void Reconstruct()
	{
		List<Element<T>> allNodes = new List<Element<T>>();
		GetAllNodesR(ref allNodes);
		Clear();
		foreach (Element<T> node in allNodes)
		{
			AddNode(node);
		}
	}

	public void Clear()
	{
		Nodes.Clear();
		SubTrees = null;
	}
}
