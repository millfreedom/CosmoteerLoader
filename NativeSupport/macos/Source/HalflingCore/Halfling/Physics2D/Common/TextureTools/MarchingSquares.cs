using System.Collections.Generic;
using System.Numerics;
using Halfling.Physics2D.Collision;

namespace Halfling.Physics2D.Common.TextureTools;

public static class MarchingSquares
{
	/// <summary>
	/// Designed as a complete port of CxFastList from CxStd.
	/// </summary>
	internal class CxFastList<T>
	{
		private CxFastListNode<T> _head;

		private int _count;

		/// <summary>
		/// Iterator to start of list (O(1))
		/// </summary>
		public CxFastListNode<T> Begin()
		{
			return _head;
		}

		/// <summary>
		/// Iterator to end of list (O(1))
		/// </summary>
		public CxFastListNode<T> End()
		{
			return null;
		}

		/// <summary>
		/// Returns first element of list (O(1))
		/// </summary>
		public T Front()
		{
			return _head.Elem();
		}

		/// <summary>
		/// add object to list (O(1))
		/// </summary>
		public CxFastListNode<T> Add(T value)
		{
			CxFastListNode<T> newNode = new CxFastListNode<T>(value);
			if (_head == null)
			{
				newNode._next = null;
				_head = newNode;
				_count++;
				return newNode;
			}
			newNode._next = _head;
			_head = newNode;
			_count++;
			return newNode;
		}

		/// <summary>
		/// remove object from list, returns true if an element was removed (O(n))
		/// </summary>
		public bool Remove(T value)
		{
			CxFastListNode<T> head = _head;
			CxFastListNode<T> prev = _head;
			EqualityComparer<T> comparer = EqualityComparer<T>.Default;
			if (head != null && value != null)
			{
				do
				{
					if (comparer.Equals(head._elt, value))
					{
						if (head == _head)
						{
							_head = head._next;
							_count--;
							return true;
						}
						prev._next = head._next;
						_count--;
						return true;
					}
					prev = head;
					head = head._next;
				}
				while (head != null);
			}
			return false;
		}

		/// <summary>
		/// pop element from head of list (O(1)) Note: this does not return the object popped!
		/// There is good reason to this, and it regards the Alloc list variants which guarantee
		/// objects are released to the object pool. You do not want to retrieve an element
		/// through pop or else that object may suddenly be used by another piece of code which
		/// retrieves it from the object pool.
		/// </summary>
		public CxFastListNode<T> Pop()
		{
			return Erase(null, _head);
		}

		/// <summary>
		/// insert object after 'node' returning an iterator to the inserted object.
		/// </summary>
		public CxFastListNode<T> Insert(CxFastListNode<T> node, T value)
		{
			if (node == null)
			{
				return Add(value);
			}
			CxFastListNode<T> newNode = new CxFastListNode<T>(value);
			CxFastListNode<T> nextNode = node._next;
			newNode._next = nextNode;
			node._next = newNode;
			_count++;
			return newNode;
		}

		/// <summary>
		/// removes the element pointed to by 'node' with 'prev' being the previous iterator,
		/// returning an iterator to the element following that of 'node' (O(1))
		/// </summary>
		public CxFastListNode<T> Erase(CxFastListNode<T> prev, CxFastListNode<T> node)
		{
			CxFastListNode<T> nextNode = node._next;
			if (prev != null)
			{
				prev._next = nextNode;
			}
			else
			{
				if (_head == null)
				{
					return null;
				}
				_head = _head._next;
			}
			_count--;
			return nextNode;
		}

		/// <summary>
		/// whether the list is empty (O(1))
		/// </summary>
		public bool Empty()
		{
			if (_head == null)
			{
				return true;
			}
			return false;
		}

		/// <summary>
		/// computes size of list (O(n))
		/// </summary>
		public int Size()
		{
			CxFastListNode<T> i = Begin();
			int count = 0;
			do
			{
				count++;
			}
			while (i.Next() != null);
			return count;
		}

		/// <summary>
		/// empty the list (O(1) if CxMixList, O(n) otherwise)
		/// </summary>
		public void Clear()
		{
			CxFastListNode<T> head = _head;
			while (head != null)
			{
				CxFastListNode<T> node2 = head;
				head = head._next;
				node2._next = null;
			}
			_head = null;
			_count = 0;
		}

		/// <summary>
		/// returns true if 'value' is an element of the list (O(n))
		/// </summary>
		public bool Has(T value)
		{
			return Find(value) != null;
		}

		public CxFastListNode<T> Find(T value)
		{
			CxFastListNode<T> head = _head;
			EqualityComparer<T> comparer = EqualityComparer<T>.Default;
			if (head != null)
			{
				if (value != null)
				{
					do
					{
						if (comparer.Equals(head._elt, value))
						{
							return head;
						}
						head = head._next;
					}
					while (head != _head);
				}
				else
				{
					do
					{
						if (head._elt == null)
						{
							return head;
						}
						head = head._next;
					}
					while (head != _head);
				}
			}
			return null;
		}

		public List<T> GetListOfElements()
		{
			List<T> list = new List<T>();
			CxFastListNode<T> iter = Begin();
			if (iter != null)
			{
				do
				{
					list.Add(iter._elt);
					iter = iter._next;
				}
				while (iter != null);
			}
			return list;
		}
	}

	internal class CxFastListNode<T>
	{
		internal T _elt;

		internal CxFastListNode<T> _next;

		public CxFastListNode(T obj)
		{
			_elt = obj;
		}

		public T Elem()
		{
			return _elt;
		}

		public CxFastListNode<T> Next()
		{
			return _next;
		}
	}

	internal class GeomPoly
	{
		public int Length;

		public CxFastList<Vector2> Points;

		public GeomPoly()
		{
			Points = new CxFastList<Vector2>();
			Length = 0;
		}
	}

	private class GeomPolyVal
	{
		/// Associated polygon at coordinate *
		/// Key of original sub-polygon *
		public int Key;

		public GeomPoly GeomP;

		public GeomPolyVal(GeomPoly geomP, int K)
		{
			GeomP = geomP;
			Key = K;
		}
	}

	/// Linearly interpolate between (x0 to x1) given a value at these coordinates (v0 and v1)
	///             such as to approximate value(return) = 0
	///         *
	private static int[] _lookMarch = new int[16]
	{
		0, 224, 56, 216, 14, 238, 54, 214, 131, 99,
		187, 91, 141, 109, 181, 85
	};

	/// <summary>
	/// Marching squares over the given domain using the mesh defined via the dimensions
	///    (wid,hei) to build a set of polygons such that f(x,y) less than 0, using the given number
	///    'bin' for recursive linear inteprolation along cell boundaries.
	///
	///    if 'comb' is true, then the polygons will also be composited into larger possible concave
	///    polygons.
	/// </summary>
	/// <param name="domain"></param>
	/// <param name="cellWidth"></param>
	/// <param name="cellHeight"></param>
	/// <param name="f"></param>
	/// <param name="lerpCount"></param>
	/// <param name="combine"></param>
	/// <returns></returns>
	public static List<Vertices> DetectSquares(AABB domain, float cellWidth, float cellHeight, sbyte[,] f, int lerpCount, bool combine)
	{
		CxFastList<GeomPoly> ret = new CxFastList<GeomPoly>();
		List<Vertices> verticesList = new List<Vertices>();
		int xn = (int)(domain.Extents.X * 2f / cellWidth);
		bool xp = (float)xn == domain.Extents.X * 2f / cellWidth;
		int yn = (int)(domain.Extents.Y * 2f / cellHeight);
		bool yp = (float)yn == domain.Extents.Y * 2f / cellHeight;
		if (!xp)
		{
			xn++;
		}
		if (!yp)
		{
			yn++;
		}
		sbyte[,] fs = new sbyte[xn + 1, yn + 1];
		GeomPolyVal[,] ps = new GeomPolyVal[xn + 1, yn + 1];
		for (int x = 0; x < xn + 1; x++)
		{
			int x2 = ((x != xn) ? ((int)((float)x * cellWidth + domain.LowerBound.X)) : ((int)domain.UpperBound.X));
			for (int y = 0; y < yn + 1; y++)
			{
				int y2 = ((y != yn) ? ((int)((float)y * cellHeight + domain.LowerBound.Y)) : ((int)domain.UpperBound.Y));
				fs[x, y] = f[x2, y2];
			}
		}
		for (int i = 0; i < yn; i++)
		{
			float y3 = (float)i * cellHeight + domain.LowerBound.Y;
			float y4 = ((i != yn - 1) ? (y3 + cellHeight) : domain.UpperBound.Y);
			GeomPoly pre = null;
			for (int j = 0; j < xn; j++)
			{
				float x3 = (float)j * cellWidth + domain.LowerBound.X;
				float x4 = ((j != xn - 1) ? (x3 + cellWidth) : domain.UpperBound.X);
				GeomPoly gp = new GeomPoly();
				int key = MarchSquare(f, fs, ref gp, j, i, x3, y3, x4, y4, lerpCount);
				if (gp.Length != 0)
				{
					if (combine && pre != null && (key & 9) != 0)
					{
						combLeft(ref pre, ref gp);
						gp = pre;
					}
					else
					{
						ret.Add(gp);
					}
					ps[j, i] = new GeomPolyVal(gp, key);
				}
				else
				{
					gp = null;
				}
				pre = gp;
			}
		}
		List<GeomPoly> polyList;
		if (!combine)
		{
			polyList = ret.GetListOfElements();
			{
				foreach (GeomPoly poly in polyList)
				{
					verticesList.Add(new Vertices(poly.Points.GetListOfElements()));
				}
				return verticesList;
			}
		}
		for (int k = 1; k < yn; k++)
		{
			int x5 = 0;
			while (x5 < xn)
			{
				GeomPolyVal p = ps[x5, k];
				if (p == null)
				{
					x5++;
					continue;
				}
				if ((p.Key & 0xC) == 0)
				{
					x5++;
					continue;
				}
				GeomPolyVal u = ps[x5, k - 1];
				if (u == null)
				{
					x5++;
					continue;
				}
				if ((u.Key & 3) == 0)
				{
					x5++;
					continue;
				}
				float ax = (float)x5 * cellWidth + domain.LowerBound.X;
				float ay = (float)k * cellHeight + domain.LowerBound.Y;
				CxFastList<Vector2> bp = p.GeomP.Points;
				CxFastList<Vector2> ap = u.GeomP.Points;
				if (u.GeomP == p.GeomP)
				{
					x5++;
					continue;
				}
				CxFastListNode<Vector2> bi = bp.Begin();
				while (Square(bi.Elem().Y - ay) > 1.1920929E-07f || bi.Elem().X < ax)
				{
					bi = bi.Next();
				}
				Vector2 b1 = bi.Next().Elem();
				if (Square(b1.Y - ay) > 1.1920929E-07f)
				{
					x5++;
					continue;
				}
				bool brk = true;
				CxFastListNode<Vector2> ai;
				for (ai = ap.Begin(); ai != ap.End(); ai = ai.Next())
				{
					if (VecDsq(ai.Elem(), b1) < 1.1920929E-07f)
					{
						brk = false;
						break;
					}
				}
				if (brk)
				{
					x5++;
					continue;
				}
				CxFastListNode<Vector2> bj = bi.Next().Next();
				if (bj == bp.End())
				{
					bj = bp.Begin();
				}
				while (bj != bi)
				{
					ai = ap.Insert(ai, bj.Elem());
					bj = bj.Next();
					if (bj == bp.End())
					{
						bj = bp.Begin();
					}
					u.GeomP.Length++;
				}
				ax = x5 + 1;
				while (ax < (float)xn)
				{
					GeomPolyVal p2 = ps[(int)ax, k];
					if (p2 == null || p2.GeomP != p.GeomP)
					{
						ax++;
						continue;
					}
					p2.GeomP = u.GeomP;
					ax++;
				}
				ax = x5 - 1;
				while (ax >= 0f)
				{
					GeomPolyVal p3 = ps[(int)ax, k];
					if (p3 == null || p3.GeomP != p.GeomP)
					{
						ax--;
						continue;
					}
					p3.GeomP = u.GeomP;
					ax--;
				}
				ret.Remove(p.GeomP);
				p.GeomP = u.GeomP;
				x5 = (int)((bi.Next().Elem().X - domain.LowerBound.X) / cellWidth) + 1;
			}
		}
		polyList = ret.GetListOfElements();
		foreach (GeomPoly poly2 in polyList)
		{
			verticesList.Add(new Vertices(poly2.Points.GetListOfElements()));
		}
		return verticesList;
	}

	private static float Lerp(float x0, float x1, float v0, float v1)
	{
		float dv = v0 - v1;
		float t = ((!(dv * dv < 1.1920929E-07f)) ? (v0 / dv) : 0.5f);
		return x0 + t * (x1 - x0);
	}

	/// Recursive linear interpolation for use in marching squares *
	private static float Xlerp(float x0, float x1, float y, float v0, float v1, sbyte[,] f, int c)
	{
		float xm = Lerp(x0, x1, v0, v1);
		if (c == 0)
		{
			return xm;
		}
		sbyte vm = f[(int)xm, (int)y];
		if (v0 * (float)vm < 0f)
		{
			return Xlerp(x0, xm, y, v0, vm, f, c - 1);
		}
		return Xlerp(xm, x1, y, vm, v1, f, c - 1);
	}

	/// Recursive linear interpolation for use in marching squares *
	private static float Ylerp(float y0, float y1, float x, float v0, float v1, sbyte[,] f, int c)
	{
		float ym = Lerp(y0, y1, v0, v1);
		if (c == 0)
		{
			return ym;
		}
		sbyte vm = f[(int)x, (int)ym];
		if (v0 * (float)vm < 0f)
		{
			return Ylerp(y0, ym, x, v0, vm, f, c - 1);
		}
		return Ylerp(ym, y1, x, vm, v1, f, c - 1);
	}

	/// Square value for use in marching squares *
	private static float Square(float x)
	{
		return x * x;
	}

	private static float VecDsq(Vector2 a, Vector2 b)
	{
		Vector2 d = a - b;
		return d.X * d.X + d.Y * d.Y;
	}

	private static float VecCross(Vector2 a, Vector2 b)
	{
		return a.X * b.Y - a.Y * b.X;
	}

	/// Look-up table to relate polygon key with the vertices that should be used for
	///             the sub polygon in marching squares
	///         *
	/// Perform a single celled marching square for for the given cell defined by (x0,y0) (x1,y1)
	///             using the function f for recursive interpolation, given the look-up table 'fs' of
	///             the values of 'f' at cell vertices with the result to be stored in 'poly' given the actual
	///             coordinates of 'ax' 'ay' in the marching squares mesh.
	///         *
	private static int MarchSquare(sbyte[,] f, sbyte[,] fs, ref GeomPoly poly, int ax, int ay, float x0, float y0, float x1, float y1, int bin)
	{
		int key = 0;
		sbyte v0 = fs[ax, ay];
		if (v0 < 0)
		{
			key |= 8;
		}
		sbyte v1 = fs[ax + 1, ay];
		if (v1 < 0)
		{
			key |= 4;
		}
		sbyte v2 = fs[ax + 1, ay + 1];
		if (v2 < 0)
		{
			key |= 2;
		}
		sbyte v3 = fs[ax, ay + 1];
		if (v3 < 0)
		{
			key |= 1;
		}
		int val = _lookMarch[key];
		if (val != 0)
		{
			CxFastListNode<Vector2> pi = null;
			for (int i = 0; i < 8; i++)
			{
				if ((val & (1 << i)) != 0)
				{
					if (i == 7 && (val & 1) == 0)
					{
						CxFastList<Vector2> points = poly.Points;
						Vector2 p = new Vector2(x0, Ylerp(y0, y1, x0, v0, v3, f, bin));
						points.Add(p);
					}
					else
					{
						Vector2 p = i switch
						{
							0 => new Vector2(x0, y0), 
							2 => new Vector2(x1, y0), 
							4 => new Vector2(x1, y1), 
							6 => new Vector2(x0, y1), 
							1 => new Vector2(Xlerp(x0, x1, y0, v0, v1, f, bin), y0), 
							5 => new Vector2(Xlerp(x0, x1, y1, v3, v2, f, bin), y1), 
							3 => new Vector2(x1, Ylerp(y0, y1, x1, v1, v2, f, bin)), 
							_ => new Vector2(x0, Ylerp(y0, y1, x0, v0, v3, f, bin)), 
						};
						pi = poly.Points.Insert(pi, p);
					}
					poly.Length++;
				}
			}
		}
		return key;
	}

	/// Used in polygon composition to composit polygons into scan lines
	///             Combining polya and polyb into one super-polygon stored in polya.
	///         *
	private static void combLeft(ref GeomPoly polya, ref GeomPoly polyb)
	{
		CxFastList<Vector2> ap = polya.Points;
		CxFastList<Vector2> bp = polyb.Points;
		CxFastListNode<Vector2> ai = ap.Begin();
		CxFastListNode<Vector2> bi = bp.Begin();
		Vector2 b = bi.Elem();
		CxFastListNode<Vector2> prea = null;
		while (ai != ap.End())
		{
			Vector2 a = ai.Elem();
			if (VecDsq(a, b) < 1.1920929E-07f)
			{
				if (prea != null)
				{
					Vector2 a2 = prea.Elem();
					b = bi.Next().Elem();
					Vector2 u = a - a2;
					Vector2 v = b - a;
					float dot = VecCross(u, v);
					if (dot * dot < 1.1920929E-07f)
					{
						ap.Erase(prea, ai);
						polya.Length--;
						ai = prea;
					}
				}
				bool fst = true;
				CxFastListNode<Vector2> preb = null;
				while (!bp.Empty())
				{
					Vector2 bb = bp.Front();
					bp.Pop();
					if (!fst && !bp.Empty())
					{
						ai = ap.Insert(ai, bb);
						polya.Length++;
						preb = ai;
					}
					fst = false;
				}
				ai = ai.Next();
				Vector2 a3 = ai.Elem();
				ai = ai.Next();
				if (ai == ap.End())
				{
					ai = ap.Begin();
				}
				Vector2 a4 = ai.Elem();
				Vector2 a5 = preb.Elem();
				Vector2 uu = a3 - a5;
				Vector2 vv = a4 - a3;
				float dot2 = VecCross(uu, vv);
				if (dot2 * dot2 < 1.1920929E-07f)
				{
					ap.Erase(preb, preb.Next());
					polya.Length--;
				}
				break;
			}
			prea = ai;
			ai = ai.Next();
		}
	}
}
