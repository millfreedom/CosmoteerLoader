using System;
using System.Collections.Generic;
using System.Linq;
using Halfling.Performance;

namespace Halfling.Geometry.Containers2D;

/// <summary>
/// Efficiently stores and searches a 2-dimensional array of boolean values.
/// </summary>
public class BoolGrid
{
	/// <summary>
	/// Represents a single node in a bool grid.
	/// </summary>
	private class BoolGridNode
	{
		private readonly IntRect _region;

		private readonly Vector2 _offset;

		private readonly Vector2 _scale;

		private bool? _value;

		private BoolGridNode? _leftOrTopNode;

		private BoolGridNode? _rightOrBottomNode;

		private readonly bool _isVertical;

		/// <summary>
		/// Gets the scaled and offset rect for this node.
		/// </summary>
		public Rect Rect { get; }

		/// <summary>
		/// Gets the number of true cells in this node or one of its descendants.
		/// </summary>
		public int TrueCount { get; private set; }

		/// <summary>
		/// Gets the number of false cells in this node or one of its descendants.
		/// </summary>
		public int FalseCount { get; private set; }

		/// <summary>
		/// Creates a new BoolGridNode surrounding the specified _region in which all cells are of the specified value.
		/// </summary>
		public BoolGridNode(IntRect region, Vector2 offset, Vector2 scale, bool value)
		{
			_region = region;
			_offset = offset;
			_scale = scale;
			Rect = GetRect(region);
			_value = value;
			if (value)
			{
				TrueCount = region.Area;
				FalseCount = 0;
			}
			else
			{
				TrueCount = 0;
				FalseCount = region.Area;
			}
		}

		/// <summary>
		/// Creates a new BoolGridNode surrounding the specified _region whose cells are of the specified values.
		/// </summary>
		/// <param name="values">This parameter is the values of the ENTIRE BoolGrid.</param>
		public BoolGridNode(IntRect region, Vector2 offset, Vector2 scale, Fast2DArray<bool> values)
		{
			_region = region;
			_offset = offset;
			_scale = scale;
			Rect = GetRect(region);
			_isVertical = region.Height > region.Width;
			TrueCount = CountTrue(region, values);
			FalseCount = region.Area - TrueCount;
			if (TrueCount == 0)
			{
				_value = false;
			}
			else if (FalseCount == 0)
			{
				_value = true;
			}
			else
			{
				_value = null;
			}
			if (!_value.HasValue)
			{
				SplitRegion(region, out IntRect subRegion1, out IntRect subRegion2);
				_leftOrTopNode = new BoolGridNode(subRegion1, offset, scale, values);
				_rightOrBottomNode = new BoolGridNode(subRegion2, offset, scale, values);
			}
			else
			{
				_leftOrTopNode = null;
				_rightOrBottomNode = null;
			}
		}

		/// <summary>
		/// Gets the value of the specified cell.
		/// </summary>
		public bool Get(int x, int y)
		{
			if (!_value.HasValue)
			{
				if (_leftOrTopNode._region.Contains(new IntVector2(x, y)))
				{
					return _leftOrTopNode.Get(x, y);
				}
				return _rightOrBottomNode.Get(x, y);
			}
			return _value.Value;
		}

		/// <summary>
		/// Sets the value of the specified cell.
		/// </summary>
		public void Set(int x, int y, bool value, out int trueDiff, out int falseDiff)
		{
			if (_value == true)
			{
				if (!value)
				{
					trueDiff = -1;
					falseDiff = 1;
				}
				else
				{
					trueDiff = 0;
					falseDiff = 0;
				}
			}
			else if (_value == false)
			{
				if (value)
				{
					trueDiff = 1;
					falseDiff = -1;
				}
				else
				{
					trueDiff = 0;
					falseDiff = 0;
				}
			}
			else if (_leftOrTopNode._region.Contains(new IntVector2(x, y)))
			{
				_leftOrTopNode.Set(x, y, value, out trueDiff, out falseDiff);
			}
			else
			{
				_rightOrBottomNode.Set(x, y, value, out trueDiff, out falseDiff);
			}
			TrueCount += trueDiff;
			FalseCount += falseDiff;
			if (TrueCount == 0)
			{
				_value = false;
			}
			else if (FalseCount == 0)
			{
				_value = true;
			}
			else
			{
				_value = null;
			}
			if (!_value.HasValue)
			{
				if (_leftOrTopNode == null)
				{
					bool childValue = ((TrueCount == 1 && FalseCount == 1) ? (!value) : (TrueCount != 1));
					SplitRegion(_region, out IntRect leftOrTopRegion, out IntRect rightOrBottomRegion);
					_leftOrTopNode = new BoolGridNode(leftOrTopRegion, _offset, _scale, childValue);
					_rightOrBottomNode = new BoolGridNode(rightOrBottomRegion, _offset, _scale, childValue);
					int unused1;
					int unused2;
					if (_leftOrTopNode._region.Contains(new IntVector2(x, y)))
					{
						_leftOrTopNode.Set(x, y, !childValue, out unused1, out unused2);
					}
					else
					{
						_rightOrBottomNode.Set(x, y, !childValue, out unused1, out unused2);
					}
				}
			}
			else
			{
				_leftOrTopNode = null;
				_rightOrBottomNode = null;
			}
		}

		/// <summary>
		/// Copies the contents of this node to the specified array.
		/// </summary>
		public void CopyTo(int x, int y, Fast2DArray<bool> array)
		{
			if (!_value.HasValue)
			{
				_leftOrTopNode.CopyTo(x, y, array);
				_rightOrBottomNode.CopyTo(x, y, array);
				return;
			}
			for (int i = _region.Top; i < _region.Bottom; i++)
			{
				for (int j = _region.Left; j < _region.Right; j++)
				{
					array[j + x, i + y] = _value.Value;
				}
			}
		}

		/// <summary>
		/// Returns whether at least one cell of the specified value intersects with the specified shape.
		/// </summary>
		public bool IntersectsWith<TSearch>(TSearch search, bool cells) where TSearch : IShapeCardinalMethods
		{
			if (cells && TrueCount == 0)
			{
				return false;
			}
			if (!cells && FalseCount == 0)
			{
				return false;
			}
			if (!_value.HasValue)
			{
				TSearch val;
				if (_isVertical)
				{
					scoped ref TSearch reference = ref search;
					val = default;
					if (val == null)
					{
						val = reference;
						reference = ref val;
					}
					float bottom = _leftOrTopNode.Rect.Bottom;
					if (!reference.IsBelow(bottom) && _leftOrTopNode.IntersectsWith(search, cells))
					{
						return true;
					}
					scoped ref TSearch reference2 = ref search;
					val = default;
					if (val == null)
					{
						val = reference2;
						reference2 = ref val;
					}
					float top = _rightOrBottomNode.Rect.Top;
					if (!reference2.IsAbove(top) && _rightOrBottomNode.IntersectsWith(search, cells))
					{
						return true;
					}
					return false;
				}
				scoped ref TSearch reference3 = ref search;
				val = default;
				if (val == null)
				{
					val = reference3;
					reference3 = ref val;
				}
				float right = _leftOrTopNode.Rect.Right;
				if (!reference3.IsRightOf(right) && _leftOrTopNode.IntersectsWith(search, cells))
				{
					return true;
				}
				scoped ref TSearch reference4 = ref search;
				val = default;
				if (val == null)
				{
					val = reference4;
					reference4 = ref val;
				}
				float left = _rightOrBottomNode.Rect.Left;
				if (!reference4.IsLeftOf(left) && _rightOrBottomNode.IntersectsWith(search, cells))
				{
					return true;
				}
				return false;
			}
			return true;
		}

		/// <summary>
		/// Returns whether all of the cells of the specified value are contained by the specified shape.
		/// </summary>
		public bool IsWithin<TSearch>(TSearch search, bool cells) where TSearch : IShapeMethods<Rect>, IShapeCardinalMethods
		{
			if (cells && TrueCount == 0)
			{
				return true;
			}
			if (!cells && FalseCount == 0)
			{
				return true;
			}
			TSearch val;
			if (_value.HasValue)
			{
				scoped ref TSearch reference = ref search;
				val = default;
				if (val == null)
				{
					val = reference;
					reference = ref val;
				}
				Rect s = Rect;
				return reference.Contains(in s);
			}
			if (_isVertical)
			{
				scoped ref TSearch reference2 = ref search;
				val = default;
				if (val == null)
				{
					val = reference2;
					reference2 = ref val;
				}
				float bottom = _leftOrTopNode.Rect.Bottom;
				if (!reference2.IsBelow(bottom) && _leftOrTopNode.IsWithin(search, cells))
				{
					return true;
				}
				scoped ref TSearch reference3 = ref search;
				val = default;
				if (val == null)
				{
					val = reference3;
					reference3 = ref val;
				}
				float top = _rightOrBottomNode.Rect.Top;
				if (!reference3.IsAbove(top) && _rightOrBottomNode.IsWithin(search, cells))
				{
					return true;
				}
				return false;
			}
			scoped ref TSearch reference4 = ref search;
			val = default;
			if (val == null)
			{
				val = reference4;
				reference4 = ref val;
			}
			float right = _leftOrTopNode.Rect.Right;
			if (!reference4.IsRightOf(right) && _leftOrTopNode.IsWithin(search, cells))
			{
				return true;
			}
			scoped ref TSearch reference5 = ref search;
			val = default;
			if (val == null)
			{
				val = reference5;
				reference5 = ref val;
			}
			float left = _rightOrBottomNode.Rect.Left;
			if (!reference5.IsLeftOf(left) && _rightOrBottomNode.IsWithin(search, cells))
			{
				return true;
			}
			return false;
		}

		/// <summary>
		/// Enumerates the cells of the specified value that intersect with the specified shape.
		/// </summary>
		public IEnumerable<IntVector2> FindIntersectsWith<TSearch>(TSearch search, bool cells) where TSearch : IShapeCardinalMethods, IShapeMethods<Rect>
		{
			if (cells && TrueCount == 0)
			{
				return Enumerable.Empty<IntVector2>();
			}
			if (!cells && FalseCount == 0)
			{
				return Enumerable.Empty<IntVector2>();
			}
			if (!_value.HasValue)
			{
				TSearch val;
				if (_isVertical)
				{
					IEnumerable<IntVector2> e = Enumerable.Empty<IntVector2>();
					scoped ref TSearch reference = ref search;
					val = default;
					if (val == null)
					{
						val = reference;
						reference = ref val;
					}
					float bottom = _leftOrTopNode.Rect.Bottom;
					if (!reference.IsBelow(bottom))
					{
						e = e.Union(_leftOrTopNode.FindIntersectsWith(search, cells));
					}
					scoped ref TSearch reference2 = ref search;
					val = default;
					if (val == null)
					{
						val = reference2;
						reference2 = ref val;
					}
					float top = _rightOrBottomNode.Rect.Top;
					if (!reference2.IsAbove(top))
					{
						e = e.Union(_rightOrBottomNode.FindIntersectsWith(search, cells));
					}
					return e;
				}
				IEnumerable<IntVector2> e2 = Enumerable.Empty<IntVector2>();
				scoped ref TSearch reference3 = ref search;
				val = default;
				if (val == null)
				{
					val = reference3;
					reference3 = ref val;
				}
				float right = _leftOrTopNode.Rect.Right;
				if (!reference3.IsRightOf(right))
				{
					e2 = e2.Union(_leftOrTopNode.FindIntersectsWith(search, cells));
				}
				scoped ref TSearch reference4 = ref search;
				val = default;
				if (val == null)
				{
					val = reference4;
					reference4 = ref val;
				}
				float left = _rightOrBottomNode.Rect.Left;
				if (!reference4.IsLeftOf(left))
				{
					e2 = e2.Union(_rightOrBottomNode.FindIntersectsWith(search, cells));
				}
				return e2;
			}
			return GetAllIntersecting(search, _region, Rect);
		}

		/// <summary>
		/// Enumerates the cells of the specified value that are contained by the specified shape.
		/// </summary>
		public IEnumerable<IntVector2> FindWithin<TSearch>(TSearch search, bool cells) where TSearch : IShapeCardinalMethods, IShapeMethods<Rect>
		{
			if (cells && TrueCount == 0)
			{
				return Enumerable.Empty<IntVector2>();
			}
			if (!cells && FalseCount == 0)
			{
				return Enumerable.Empty<IntVector2>();
			}
			if (!_value.HasValue)
			{
				TSearch val;
				if (_isVertical)
				{
					IEnumerable<IntVector2> e = Enumerable.Empty<IntVector2>();
					scoped ref TSearch reference = ref search;
					val = default;
					if (val == null)
					{
						val = reference;
						reference = ref val;
					}
					float bottom = _leftOrTopNode.Rect.Bottom;
					if (!reference.IsBelow(bottom))
					{
						e = e.Union(_leftOrTopNode.FindWithin(search, cells));
					}
					scoped ref TSearch reference2 = ref search;
					val = default;
					if (val == null)
					{
						val = reference2;
						reference2 = ref val;
					}
					float top = _rightOrBottomNode.Rect.Top;
					if (!reference2.IsAbove(top))
					{
						e = e.Union(_rightOrBottomNode.FindWithin(search, cells));
					}
					return e;
				}
				IEnumerable<IntVector2> e2 = Enumerable.Empty<IntVector2>();
				scoped ref TSearch reference3 = ref search;
				val = default;
				if (val == null)
				{
					val = reference3;
					reference3 = ref val;
				}
				float right = _leftOrTopNode.Rect.Right;
				if (!reference3.IsRightOf(right))
				{
					e2 = e2.Union(_leftOrTopNode.FindWithin(search, cells));
				}
				scoped ref TSearch reference4 = ref search;
				val = default;
				if (val == null)
				{
					val = reference4;
					reference4 = ref val;
				}
				float left = _rightOrBottomNode.Rect.Left;
				if (!reference4.IsLeftOf(left))
				{
					e2 = e2.Union(_rightOrBottomNode.FindWithin(search, cells));
				}
				return e2;
			}
			return GetAllWithin(search, _region, Rect);
		}

		/// <summary>
		/// Returns the scaled and offset rect created from the specified region.
		/// </summary>
		private Rect GetRect(IntRect region)
		{
			return new Rect((float)region.X * _scale.X + _offset.X, (float)region.Y * _scale.Y + _offset.Y, (float)region.Width * _scale.X, (float)region.Height * _scale.Y);
		}

		/// <summary>
		/// Returns the scaled and offset vertical coordinate for the specified vertical split.
		/// </summary>
		private float GetVertical(int split)
		{
			return (float)split * _scale.Y + _offset.Y;
		}

		/// <summary>
		/// Returns the scaled and offset horizontal coordinate for the specified horizontal split.
		/// </summary>
		private float GetHorizontal(int split)
		{
			return (float)split * _scale.X + _offset.X;
		}

		/// <summary>
		/// Returns all of the cells in the specified region that intersect with the specified shape.
		/// </summary>
		private IEnumerable<IntVector2> GetAllIntersecting<TSearch>(TSearch search, IntRect region, Rect rect) where TSearch : IShapeMethods<Rect>, IShapeCardinalMethods
		{
			if (region.Width == 0 || region.Height == 0)
			{
				return Enumerable.Empty<IntVector2>();
			}
			if (search.Contains(in rect))
			{
				return GetAll(region);
			}
			if (region.Area == 1)
			{
				return Enumerable.Repeat(new IntVector2(region.X, region.Y), 1);
			}
			SplitRegion(region, out int split, out bool isSplitVertically);
			if (isSplitVertically)
			{
				IEnumerable<IntVector2> e = Enumerable.Empty<IntVector2>();
				float y = GetVertical(split);
				if (!search.IsBelow(y))
				{
					IntRect topRegion = IntRect.FromEdges(region.Left, region.Top, region.Right, split);
					Rect topRect = Rect.FromEdges(rect.Left, rect.Top, rect.Right, y);
					e = e.Union(GetAllIntersecting(search, topRegion, topRect));
				}
				if (!search.IsAbove(y))
				{
					IntRect bottomRegion = IntRect.FromEdges(region.Left, split, region.Right, region.Bottom);
					Rect bottomRect = Rect.FromEdges(rect.Left, y, rect.Right, rect.Bottom);
					e = e.Union(GetAllIntersecting(search, bottomRegion, bottomRect));
				}
				return e;
			}
			IEnumerable<IntVector2> e2 = Enumerable.Empty<IntVector2>();
			float x = GetHorizontal(split);
			if (!search.IsRightOf(x))
			{
				IntRect leftRegion = IntRect.FromEdges(region.Left, region.Top, split, region.Bottom);
				Rect leftRect = Rect.FromEdges(rect.Left, rect.Top, x, rect.Bottom);
				e2 = e2.Union(GetAllIntersecting(search, leftRegion, leftRect));
			}
			if (!search.IsLeftOf(x))
			{
				IntRect rightRegion = IntRect.FromEdges(split, region.Top, region.Right, region.Bottom);
				Rect rightRect = Rect.FromEdges(x, rect.Top, rect.Right, rect.Bottom);
				e2 = e2.Union(GetAllIntersecting(search, rightRegion, rightRect));
			}
			return e2;
		}

		/// <summary>
		/// Returns all of the cells in the specified region that are within the specified shape.
		/// </summary>
		private IEnumerable<IntVector2> GetAllWithin<TSearch>(TSearch search, IntRect region, Rect rect) where TSearch : IShapeMethods<Rect>, IShapeCardinalMethods
		{
			if (region.Width == 0 || region.Height == 0)
			{
				return Enumerable.Empty<IntVector2>();
			}
			if (search.Contains(in rect))
			{
				return GetAll(region);
			}
			if (region.Area > 1)
			{
				SplitRegion(region, out int split, out bool isSplitVertically);
				if (isSplitVertically)
				{
					IEnumerable<IntVector2> e = Enumerable.Empty<IntVector2>();
					float y = GetVertical(split);
					if (!search.IsAbove(y))
					{
						IntRect topRegion = IntRect.FromEdges(region.Left, region.Top, region.Right, split);
						Rect topRect = Rect.FromEdges(rect.Left, rect.Top, rect.Right, y);
						e = e.Union(GetAllWithin(search, topRegion, topRect));
					}
					if (!search.IsBelow(y))
					{
						IntRect bottomRegion = IntRect.FromEdges(region.Left, split, region.Right, region.Bottom);
						Rect bottomRect = Rect.FromEdges(rect.Left, y, rect.Right, rect.Bottom);
						e = e.Union(GetAllWithin(search, bottomRegion, bottomRect));
					}
					return e;
				}
				IEnumerable<IntVector2> e2 = Enumerable.Empty<IntVector2>();
				float x = GetHorizontal(split);
				if (!search.IsRightOf(x))
				{
					IntRect leftRegion = IntRect.FromEdges(region.Left, region.Top, split, region.Bottom);
					Rect leftRect = Rect.FromEdges(rect.Left, rect.Top, x, rect.Bottom);
					e2 = e2.Union(GetAllWithin(search, leftRegion, leftRect));
				}
				if (!search.IsLeftOf(x))
				{
					IntRect rightRegion = IntRect.FromEdges(split, region.Top, region.Right, region.Bottom);
					Rect rightRect = Rect.FromEdges(x, rect.Top, rect.Right, rect.Bottom);
					e2 = e2.Union(GetAllWithin(search, rightRegion, rightRect));
				}
				return e2;
			}
			return Enumerable.Empty<IntVector2>();
		}

		/// <summary>
		/// Returns all of the cells in the specified region.
		/// </summary>
		private static IEnumerable<IntVector2> GetAll(IntRect region)
		{
			for (int y = region.Top; y < region.Bottom; y++)
			{
				for (int x = region.Left; x < region.Right; x++)
				{
					yield return new IntVector2(x, y);
				}
			}
		}

		/// <summary>
		/// Splits the specified region into two roughly-equal halves.
		/// </summary>
		/// <param name="split"></param>
		/// <param name="isSplitVertically">
		/// If true, the region is split into top and bottom sub-regions.
		/// If false, it is split into left and right sub-regions.
		/// </param>
		private static void SplitRegion(IntRect region, out int split, out bool isSplitVertically)
		{
			if (region.Height > region.Width)
			{
				isSplitVertically = true;
				split = region.Y + region.Height / 2;
			}
			else
			{
				isSplitVertically = false;
				split = region.X + region.Width / 2;
			}
		}

		/// <summary>
		/// Splits the specified region into two roughly-equal halves.
		/// </summary>
		private static void SplitRegion(IntRect region, out IntRect leftOrTopRegion, out IntRect rightOrBottomRegion)
		{
			if (region.Height > region.Width)
			{
				leftOrTopRegion = new IntRect(region.Left, region.Top, region.Width, region.Height / 2);
				rightOrBottomRegion = new IntRect(region.Left, region.Top + region.Height / 2, region.Width, region.Height - region.Height / 2);
			}
			else
			{
				leftOrTopRegion = new IntRect(region.Left, region.Top, region.Width / 2, region.Height);
				rightOrBottomRegion = new IntRect(region.Left + region.Width / 2, region.Top, region.Width - region.Width / 2, region.Height);
			}
		}

		/// <summary>
		/// Counts the number of true values in the specified _region.
		/// </summary>
		private static int CountTrue(IntRect region, Fast2DArray<bool> values)
		{
			int count = 0;
			for (int y = region.Top; y < region.Bottom; y++)
			{
				for (int x = region.Left; x < region.Right; x++)
				{
					if (values[x, y])
					{
						count++;
					}
				}
			}
			return count;
		}
	}

	private BoolGridNode _root;

	private readonly IntRect _region;

	private readonly Vector2 _offset;

	private readonly Vector2 _scale;

	/// <summary>
	/// Gets or sets the value of the specified cell.
	/// </summary>
	public bool this[int x, int y]
	{
		get
		{
			if (!_region.Contains(new IntVector2(x, y)))
			{
				throw new ArgumentOutOfRangeException();
			}
			return _root.Get(x, y);
		}
		set
		{
			if (!_region.Contains(new IntVector2(x, y)))
			{
				throw new ArgumentOutOfRangeException();
			}
			_root.Set(x, y, value, out var _, out var _);
		}
	}

	/// <summary>
	/// Creates a new BoolGrid of the specified size with all cells initialized to the specified value.
	/// </summary>
	/// <param name="width">The width of the grid in cells.</param>
	/// <param name="height">The height of the grid in cells.</param>
	/// <param name="offset">The offset of each cell when comparing against shapes.</param>
	/// <param name="scale">The scale of each cell when comparing against shapes.</param>
	/// <param name="initValue">The initial value for each cell.</param>
	public BoolGrid(int width, int height, Vector2 offset, Vector2 scale, bool initValue)
	{
		_region = new IntRect(0, 0, width, height);
		_scale = scale;
		_root = new BoolGridNode(_region, offset, scale, initValue);
	}

	/// <summary>
	/// Creates a new BoolGrid from the specified array of bool values.
	/// </summary>
	/// <param name="initValues">The initial values for each cell. Also implies the width and height of the grid in cells.</param>
	/// <param name="offset">The offset of each cell when comparing against shapes.</param>
	/// <param name="scale">The scale of each cell when comparing against shapes.</param>
	public BoolGrid(Fast2DArray<bool> initValues, Vector2 offset, Vector2 scale)
	{
		if (initValues == null)
		{
			throw new ArgumentNullException("initValues");
		}
		_region = new IntRect(0, 0, initValues.Width, initValues.Height);
		_scale = scale;
		_root = new BoolGridNode(_region, offset, scale, initValues);
	}

	/// <summary>
	/// Returns an array created from this BoolGrid.
	/// </summary>
	public Fast2DArray<bool> ToArray()
	{
		Fast2DArray<bool> array = new Fast2DArray<bool>(_region.Width, _region.Height);
		CopyTo(0, 0, array);
		return array;
	}

	/// <summary>
	/// Copies this BoolGrid to the specified array.
	/// </summary>
	public void CopyTo(int x, int y, Fast2DArray<bool> array)
	{
		if (array == null)
		{
			throw new ArgumentNullException("array");
		}
		_root.CopyTo(x, y, array);
	}

	/// <summary>
	/// Clears this BoolGrid to the specified value.
	/// </summary>
	public void Clear(bool value)
	{
		_root = new BoolGridNode(_region, _offset, _scale, value);
	}

	/// <summary>
	/// Returns whether at least one cell of the specified value intersects with the specified shape.
	/// </summary>
	public bool IntersectsWith<TSearch>(TSearch search, bool cells) where TSearch : IShapeMethods<Rect>, IShapeCardinalMethods
	{
		scoped ref TSearch reference = ref search;
		TSearch val = default;
		if (val == null)
		{
			val = reference;
			reference = ref val;
		}
		Rect s = _root.Rect;
		if (reference.IntersectsWith(in s))
		{
			return _root.IntersectsWith(search, cells);
		}
		return false;
	}

	/// <summary>
	/// Returns whether all of the cells of the specified value are contained by the specified shape.
	/// </summary>
	public bool IsWithin<TSearch>(TSearch search, bool cells) where TSearch : IShapeMethods<Rect>, IShapeCardinalMethods
	{
		if (cells && _root.TrueCount == 0)
		{
			return true;
		}
		if (!cells && _root.FalseCount == 0)
		{
			return true;
		}
		scoped ref TSearch reference = ref search;
		TSearch val = default;
		if (val == null)
		{
			val = reference;
			reference = ref val;
		}
		Rect s = _root.Rect;
		if (reference.IntersectsWith(in s))
		{
			return _root.IsWithin(search, cells);
		}
		return false;
	}

	/// <summary>
	/// Returns the cells of the specified value that intersect with the specified shape.
	/// </summary>
	public IEnumerable<IntVector2> FindIntersectsWith<TSearch>(TSearch search, bool cells) where TSearch : IShapeMethods<Rect>, IShapeCardinalMethods
	{
		scoped ref TSearch reference = ref search;
		TSearch val = default;
		if (val == null)
		{
			val = reference;
			reference = ref val;
		}
		Rect s = _root.Rect;
		if (reference.IntersectsWith(in s))
		{
			return _root.FindIntersectsWith(search, cells);
		}
		return Enumerable.Empty<IntVector2>();
	}

	/// <summary>
	/// Returns the cells of the specified value that are contained by the specified shape.
	/// </summary>
	public IEnumerable<IntVector2> FindWithin<TSearch>(TSearch search, bool cells) where TSearch : IShapeMethods<Rect>, IShapeCardinalMethods
	{
		scoped ref TSearch reference = ref search;
		TSearch val = default;
		if (val == null)
		{
			val = reference;
			reference = ref val;
		}
		Rect s = _root.Rect;
		if (reference.IntersectsWith(in s))
		{
			return _root.FindWithin(search, cells);
		}
		return Enumerable.Empty<IntVector2>();
	}
}
