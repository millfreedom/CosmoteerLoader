using System.Collections.Generic;

namespace Halfling.Physics2D.Common.Decomposition.Seidel;

internal class TrapezoidalMap
{
	public HashSet<Trapezoid> Map;

	private Edge _bCross;

	private Edge _cross;

	private float _margin;

	public TrapezoidalMap()
	{
		Map = new HashSet<Trapezoid>();
		_margin = 50f;
		_bCross = null;
		_cross = null;
	}

	public void Clear()
	{
		_bCross = null;
		_cross = null;
	}

	public Trapezoid[] Case1(Trapezoid t, Edge e)
	{
		Trapezoid[] trapezoids = new Trapezoid[4]
		{
			new Trapezoid(t.LeftPoint, e.P, t.Top, t.Bottom),
			new Trapezoid(e.P, e.Q, t.Top, e),
			new Trapezoid(e.P, e.Q, e, t.Bottom),
			new Trapezoid(e.Q, t.RightPoint, t.Top, t.Bottom)
		};
		trapezoids[0].UpdateLeft(t.UpperLeft, t.LowerLeft);
		trapezoids[1].UpdateLeftRight(trapezoids[0], null, trapezoids[3], null);
		trapezoids[2].UpdateLeftRight(null, trapezoids[0], null, trapezoids[3]);
		trapezoids[3].UpdateRight(t.UpperRight, t.LowerRight);
		return trapezoids;
	}

	public Trapezoid[] Case2(Trapezoid t, Edge e)
	{
		Point rp = ((e.Q.X != t.RightPoint.X) ? t.RightPoint : e.Q);
		Trapezoid[] trapezoids = new Trapezoid[3]
		{
			new Trapezoid(t.LeftPoint, e.P, t.Top, t.Bottom),
			new Trapezoid(e.P, rp, t.Top, e),
			new Trapezoid(e.P, rp, e, t.Bottom)
		};
		trapezoids[0].UpdateLeft(t.UpperLeft, t.LowerLeft);
		trapezoids[1].UpdateLeftRight(trapezoids[0], null, t.UpperRight, null);
		trapezoids[2].UpdateLeftRight(null, trapezoids[0], null, t.LowerRight);
		_bCross = t.Bottom;
		_cross = t.Top;
		e.Above = trapezoids[1];
		e.Below = trapezoids[2];
		return trapezoids;
	}

	public Trapezoid[] Case3(Trapezoid t, Edge e)
	{
		Point lp = ((e.P.X != t.LeftPoint.X) ? t.LeftPoint : e.P);
		Point rp = ((e.Q.X != t.RightPoint.X) ? t.RightPoint : e.Q);
		Trapezoid[] trapezoids = new Trapezoid[2];
		if (_cross == t.Top)
		{
			trapezoids[0] = t.UpperLeft;
			trapezoids[0].UpdateRight(t.UpperRight, null);
			trapezoids[0].RightPoint = rp;
		}
		else
		{
			trapezoids[0] = new Trapezoid(lp, rp, t.Top, e);
			trapezoids[0].UpdateLeftRight(t.UpperLeft, e.Above, t.UpperRight, null);
		}
		if (_bCross == t.Bottom)
		{
			trapezoids[1] = t.LowerLeft;
			trapezoids[1].UpdateRight(null, t.LowerRight);
			trapezoids[1].RightPoint = rp;
		}
		else
		{
			trapezoids[1] = new Trapezoid(lp, rp, e, t.Bottom);
			trapezoids[1].UpdateLeftRight(e.Below, t.LowerLeft, null, t.LowerRight);
		}
		_bCross = t.Bottom;
		_cross = t.Top;
		e.Above = trapezoids[0];
		e.Below = trapezoids[1];
		return trapezoids;
	}

	public Trapezoid[] Case4(Trapezoid t, Edge e)
	{
		Point lp = ((e.P.X != t.LeftPoint.X) ? t.LeftPoint : e.P);
		Trapezoid[] trapezoids = new Trapezoid[3];
		if (_cross == t.Top)
		{
			trapezoids[0] = t.UpperLeft;
			trapezoids[0].RightPoint = e.Q;
		}
		else
		{
			trapezoids[0] = new Trapezoid(lp, e.Q, t.Top, e);
			trapezoids[0].UpdateLeft(t.UpperLeft, e.Above);
		}
		if (_bCross == t.Bottom)
		{
			trapezoids[1] = t.LowerLeft;
			trapezoids[1].RightPoint = e.Q;
		}
		else
		{
			trapezoids[1] = new Trapezoid(lp, e.Q, e, t.Bottom);
			trapezoids[1].UpdateLeft(e.Below, t.LowerLeft);
		}
		trapezoids[2] = new Trapezoid(e.Q, t.RightPoint, t.Top, t.Bottom);
		trapezoids[2].UpdateLeftRight(trapezoids[0], trapezoids[1], t.UpperRight, t.LowerRight);
		return trapezoids;
	}

	public Trapezoid BoundingBox(List<Edge> edges)
	{
		Point max = edges[0].P + _margin;
		Point min = edges[0].Q - _margin;
		foreach (Edge e in edges)
		{
			if (e.P.X > max.X)
			{
				max = new Point(e.P.X + _margin, max.Y);
			}
			if (e.P.Y > max.Y)
			{
				max = new Point(max.X, e.P.Y + _margin);
			}
			if (e.Q.X > max.X)
			{
				max = new Point(e.Q.X + _margin, max.Y);
			}
			if (e.Q.Y > max.Y)
			{
				max = new Point(max.X, e.Q.Y + _margin);
			}
			if (e.P.X < min.X)
			{
				min = new Point(e.P.X - _margin, min.Y);
			}
			if (e.P.Y < min.Y)
			{
				min = new Point(min.X, e.P.Y - _margin);
			}
			if (e.Q.X < min.X)
			{
				min = new Point(e.Q.X - _margin, min.Y);
			}
			if (e.Q.Y < min.Y)
			{
				min = new Point(min.X, e.Q.Y - _margin);
			}
		}
		Edge top = new Edge(new Point(min.X, max.Y), new Point(max.X, max.Y));
		Edge bottom = new Edge(new Point(min.X, min.Y), new Point(max.X, min.Y));
		Point left = bottom.P;
		Point right = top.Q;
		return new Trapezoid(left, right, top, bottom);
	}
}
