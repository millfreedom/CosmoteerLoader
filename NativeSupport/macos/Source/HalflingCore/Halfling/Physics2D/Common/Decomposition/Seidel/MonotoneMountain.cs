using System.Collections.Generic;

namespace Halfling.Physics2D.Common.Decomposition.Seidel;

internal class MonotoneMountain
{
	private const float PiSlop = 3.1f;

	public List<List<Point>> Triangles;

	private HashSet<Point> _convexPoints;

	private Point _head;

	private List<Point> _monoPoly;

	private bool _positive;

	private int _size;

	private Point _tail;

	public MonotoneMountain()
	{
		_size = 0;
		_tail = null;
		_head = null;
		_positive = false;
		_convexPoints = new HashSet<Point>();
		_monoPoly = new List<Point>();
		Triangles = new List<List<Point>>();
	}

	public void Add(Point point)
	{
		if (_size == 0)
		{
			_head = point;
			_size = 1;
		}
		else if (_size == 1)
		{
			_tail = point;
			_tail.Prev = _head;
			_head.Next = _tail;
			_size = 2;
		}
		else
		{
			_tail.Next = point;
			point.Prev = _tail;
			_tail = point;
			_size++;
		}
	}

	public void Remove(Point point)
	{
		Point next = point.Next;
		Point prev = point.Prev;
		point.Prev.Next = next;
		point.Next.Prev = prev;
		_size--;
	}

	public void Process()
	{
		_positive = AngleSign();
		GenMonoPoly();
		Point p = _head.Next;
		while (p.Neq(_tail))
		{
			float a = Angle(p);
			if (a >= 3.1f || a <= -3.1f || a == 0f)
			{
				Remove(p);
			}
			else if (IsConvex(p))
			{
				_convexPoints.Add(p);
			}
			p = p.Next;
		}
		Triangulate();
	}

	private void Triangulate()
	{
		while (_convexPoints.Count != 0)
		{
			IEnumerator<Point> e = _convexPoints.GetEnumerator();
			e.MoveNext();
			Point ear = e.Current;
			_convexPoints.Remove(ear);
			Point a = ear.Prev;
			Point b = ear;
			Point c = ear.Next;
			List<Point> triangle = new List<Point>(3);
			triangle.Add(a);
			triangle.Add(b);
			triangle.Add(c);
			Triangles.Add(triangle);
			Remove(ear);
			if (Valid(a))
			{
				_convexPoints.Add(a);
			}
			if (Valid(c))
			{
				_convexPoints.Add(c);
			}
		}
	}

	private bool Valid(Point p)
	{
		if (p.Neq(_head) && p.Neq(_tail))
		{
			return IsConvex(p);
		}
		return false;
	}

	private void GenMonoPoly()
	{
		for (Point p = _head; p != null; p = p.Next)
		{
			_monoPoly.Add(p);
		}
	}

	private float Angle(Point p)
	{
		Point a = p.Next - p;
		Point b = p.Prev - p;
		return Mathx.Atan2(a.Cross(b), a.Dot(b));
	}

	private bool AngleSign()
	{
		Point a = _head.Next - _head;
		Point b = _tail - _head;
		return Mathx.Atan2(a.Cross(b), a.Dot(b)) >= 0f;
	}

	private bool IsConvex(Point p)
	{
		if (_positive != Angle(p) >= 0f)
		{
			return false;
		}
		return true;
	}
}
