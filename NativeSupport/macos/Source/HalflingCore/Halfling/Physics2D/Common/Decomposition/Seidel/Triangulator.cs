using System;
using System.Collections.Generic;

namespace Halfling.Physics2D.Common.Decomposition.Seidel;

internal class Triangulator
{
	public List<Trapezoid> Trapezoids;

	public List<List<Point>> Triangles;

	private Trapezoid _boundingBox;

	private List<Edge> _edgeList;

	private QueryGraph _queryGraph;

	private float _sheer = 0.001f;

	private TrapezoidalMap _trapezoidalMap;

	private List<MonotoneMountain> _xMonoPoly;

	public Triangulator(List<Point> polyLine, float sheer)
	{
		_sheer = sheer;
		Triangles = new List<List<Point>>();
		Trapezoids = new List<Trapezoid>();
		_xMonoPoly = new List<MonotoneMountain>();
		_edgeList = InitEdges(polyLine);
		_trapezoidalMap = new TrapezoidalMap();
		_boundingBox = _trapezoidalMap.BoundingBox(_edgeList);
		_queryGraph = new QueryGraph(Sink.Isink(_boundingBox));
		Process();
	}

	private void Process()
	{
		foreach (Edge edge in _edgeList)
		{
			List<Trapezoid> traps = _queryGraph.FollowEdge(edge);
			foreach (Trapezoid t in traps)
			{
				_trapezoidalMap.Map.Remove(t);
				bool cp = t.Contains(edge.P);
				bool cq = t.Contains(edge.Q);
				Trapezoid[] tList;
				if (cp & cq)
				{
					tList = _trapezoidalMap.Case1(t, edge);
					_queryGraph.Case1(t.Sink, edge, tList);
				}
				else if (cp && !cq)
				{
					tList = _trapezoidalMap.Case2(t, edge);
					_queryGraph.Case2(t.Sink, edge, tList);
				}
				else if (!cp && !cq)
				{
					tList = _trapezoidalMap.Case3(t, edge);
					_queryGraph.Case3(t.Sink, edge, tList);
				}
				else
				{
					tList = _trapezoidalMap.Case4(t, edge);
					_queryGraph.Case4(t.Sink, edge, tList);
				}
				Trapezoid[] array = tList;
				foreach (Trapezoid y in array)
				{
					_trapezoidalMap.Map.Add(y);
				}
			}
			_trapezoidalMap.Clear();
		}
		foreach (Trapezoid t2 in _trapezoidalMap.Map)
		{
			MarkOutside(t2);
		}
		foreach (Trapezoid t3 in _trapezoidalMap.Map)
		{
			if (t3.Inside)
			{
				Trapezoids.Add(t3);
				t3.AddPoints();
			}
		}
		CreateMountains();
	}

	private void CreateMountains()
	{
		foreach (Edge edge in _edgeList)
		{
			if (edge.MPoints.Count <= 2)
			{
				continue;
			}
			MonotoneMountain mountain = new MonotoneMountain();
			List<Point> points = new List<Point>(edge.MPoints);
			points.Sort((Point point, Point point2) => point.X.CompareTo(point2.X));
			foreach (Point p in points)
			{
				mountain.Add(p);
			}
			mountain.Process();
			foreach (List<Point> t in mountain.Triangles)
			{
				Triangles.Add(t);
			}
			_xMonoPoly.Add(mountain);
		}
	}

	private void MarkOutside(Trapezoid t)
	{
		if (t.Top == _boundingBox.Top || t.Bottom == _boundingBox.Bottom)
		{
			t.TrimNeighbors();
		}
	}

	private List<Edge> InitEdges(List<Point> points)
	{
		List<Edge> edges = new List<Edge>();
		for (int i = 0; i < points.Count - 1; i++)
		{
			edges.Add(new Edge(points[i], points[i + 1]));
		}
		edges.Add(new Edge(points[0], points[points.Count - 1]));
		return OrderSegments(edges);
	}

	private List<Edge> OrderSegments(List<Edge> edgeInput)
	{
		List<Edge> edges = new List<Edge>();
		foreach (Edge e in edgeInput)
		{
			Point p = ShearTransform(e.P);
			Point q = ShearTransform(e.Q);
			if (p.X > q.X)
			{
				edges.Add(new Edge(q, p));
			}
			else if (p.X < q.X)
			{
				edges.Add(new Edge(p, q));
			}
		}
		Shuffle(edges);
		return edges;
	}

	private static void Shuffle<T>(IList<T> list)
	{
		System.Random rng = new System.Random();
		int n = list.Count;
		while (n > 1)
		{
			n--;
			int k = rng.Next(n + 1);
			T value = list[k];
			list[k] = list[n];
			list[n] = value;
		}
	}

	private Point ShearTransform(Point point)
	{
		return new Point(point.X + _sheer * point.Y, point.Y);
	}
}
