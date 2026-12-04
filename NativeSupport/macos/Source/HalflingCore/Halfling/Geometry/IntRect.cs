using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using Halfling.Developer.Editing;
using Halfling.Gui;
using Halfling.Gui.Quick;
using Halfling.ObjectBits;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;
using Halfling.Serialization.ObjectBits;
using Halfling.Serialization.ObjectText;

namespace Halfling.Geometry;

/// <summary>
/// Stores the x, y, width, and height integer values of a rectangle in 2-dimensional space.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
public struct IntRect : IEquatable<IntRect>, IComparable, IComparable<IntRect>, IEnumerable<IntVector2>, IEnumerable, IEditable, IFormattable, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>, IObjectBitsSerializable, IBaseSerializable<ObjectBitsSerializer, OBNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>, IBinaryContentDeserializable, IBaseContentDeserializable<BinarySerializer, BinaryReader>, IObjectBitsContentDeserializable, IBaseContentDeserializable<ObjectBitsSerializer, OBNode>
{
	/// <summary>
	/// Specifies how a distance check should be resolved.
	/// </summary>
	public enum CornerCheckMode : byte
	{
		/// <summary>
		/// Always within distance.
		/// </summary>
		Always,
		/// <summary>
		/// Never within distance.
		/// </summary>
		Never,
		/// <summary>
		/// Within Manhattan distance.
		/// </summary>
		Manhattan,
		/// <summary>
		/// Within Euclidean (Pythagorean) distance.
		/// </summary>
		Euclidean
	}

	public static readonly IntRect Zero;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public int X;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public int Y;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public int Width;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public int Height;

	/// <summary>
	/// Gets or sets the position of the left edge.
	/// The position of the right edge will remain unaffected.
	/// </summary>
	public int Left
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return X;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Width = Right - value;
			X = value;
		}
	}

	/// <summary>
	/// Gets or sets the position of the right edge.
	/// The position of the left edge will remain unaffected.
	/// </summary>
	public int Right
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return X + Width;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Width = value - X;
		}
	}

	/// <summary>
	/// Gets or sets the position of the top edge.
	/// The position of the bottom edge will remain unaffected.
	/// </summary>
	public int Top
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return Y;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Height = Bottom - value;
			Y = value;
		}
	}

	/// <summary>
	/// Gets or sets the position of the bottom edge.
	/// The position of the top edge will remain unaffected.
	/// </summary>
	public int Bottom
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return Y + Height;
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Height = value - Y;
		}
	}

	/// <summary>
	/// Gets or sets the upper-left location of this IntRect.
	/// The Size will remain unaffected.
	/// </summary>
	public IntVector2 Location
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector2(X, Y);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X;
			Y = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets the size of this IntRect.
	/// The upper-left Location will remain unaffected.
	/// </summary>
	public IntVector2 Size
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector2(Width, Height);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Width = value.X;
			Height = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets the Left and Right edges of this IntRect as a Range object.
	/// </summary>
	public Range<int> XRange
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Range<int>(Left, Right);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.Min;
			Right = value.Max;
		}
	}

	/// <summary>
	/// Gets or sets the Top and Bottom edges of this IntRect as a Range object.
	/// </summary>
	public Range<int> YRange
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Range<int>(Top, Bottom);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Y = value.Min;
			Bottom = value.Max;
		}
	}

	/// <summary>
	/// Gets or sets the center of this IntRect.
	/// The Width and Height will remain unaffected.
	/// </summary>
	public IntVector2 IntCenter
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector2(X + Width / 2, Y + Height / 2);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X - Width / 2;
			Y = value.Y - Height / 2;
		}
	}

	/// <summary>
	/// Gets the area covered by this IntRect.
	/// </summary>
	public readonly int Area
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Width * Height;
		}
	}

	/// <summary>
	/// Gets the length of the perimeter of this IntRect.
	/// </summary>
	public readonly int Perimeter
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Width * 2 + Height * 2;
		}
	}

	/// <summary>
	/// Gets whether the width and height of this IntRect are both zero or positive.
	/// </summary>
	public readonly bool IsRegular
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			if (Width >= 0)
			{
				return Height >= 0;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the Point that represents the top-left corner of this IntRect.
	/// </summary>
	public readonly IntVector2 TopLeft
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector2(Left, Top);
		}
	}

	/// <summary>
	/// Gets the Point that represents the top-right corner of this IntRect.
	/// </summary>
	public readonly IntVector2 TopRight
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector2(Right, Top);
		}
	}

	/// <summary>
	/// Gets the Point that represents the bottom-left corner of this IntRect.
	/// </summary>
	public readonly IntVector2 BottomLeft
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector2(Left, Bottom);
		}
	}

	/// <summary>
	/// Gets the Point that represents the bottom-right corner of this IntRect.
	/// </summary>
	public readonly IntVector2 BottomRight
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector2(Right, Bottom);
		}
	}

	/// <summary>
	/// Creates a new IntRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public IntRect(int x, int y, int width, int height)
	{
		X = x;
		Y = y;
		Width = width;
		Height = height;
	}

	/// <summary>
	/// Creates a new IntRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public IntRect(in IntVector2 point, in IntVector2 size)
	{
		X = point.X;
		Y = point.Y;
		Width = size.X;
		Height = size.Y;
	}

	/// <summary>
	/// Returns whether this IntRect is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is IntRect ir)
		{
			return Equals(in ir);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this IntRect is equal to the specified IntRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(in IntRect r)
	{
		if (X.Equals(r.X) && Y.Equals(r.Y) && Width.Equals(r.Width))
		{
			return Height.Equals(r.Height);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this IntRect is equal to the specified IntRect.
	/// </summary>
	bool IEquatable<IntRect>.Equals(IntRect other)
	{
		return Equals(in other);
	}

	/// <summary>
	/// Compares this IntRect to the specified object.
	/// </summary>
	readonly int IComparable.CompareTo(object? obj)
	{
		return CompareTo((IntRect)obj);
	}

	/// <summary>
	/// Compares this IntRect to the specified IntRect.
	/// </summary>
	public readonly int CompareTo(in IntRect r)
	{
		int result = X.CompareTo(r.X);
		if (result != 0)
		{
			return result;
		}
		result = Y.CompareTo(r.Y);
		if (result != 0)
		{
			return result;
		}
		result = Width.CompareTo(r.Width);
		if (result != 0)
		{
			return result;
		}
		return Height.CompareTo(r.Height);
	}

	/// <summary>
	/// Compares this IntRect to the specified IntRect.
	/// </summary>
	int IComparable<IntRect>.CompareTo(IntRect other)
	{
		return CompareTo(in other);
	}

	/// <summary>
	/// Returns the hash code for this IntRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override readonly int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + X.GetHashCode();
		hash = hash * 23 + Y.GetHashCode();
		hash = hash * 23 + Width.GetHashCode();
		return hash * 23 + Height.GetHashCode();
	}

	/// <summary>
	/// Returns whether the specified Point is contained within this IntRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in IntVector2 p)
	{
		if (p.X >= Left && p.X < Right && p.Y >= Top)
		{
			return p.Y < Bottom;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified IntRect is contained within this IntRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in IntRect r)
	{
		if (r.Left >= Left && r.Right <= Right && r.Top >= Top)
		{
			return r.Bottom <= Bottom;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this IntRect intersects with the specified IntRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IntersectsWith(in IntRect rect)
	{
		if (Right > rect.Left && Left < rect.Right && Bottom > rect.Top)
		{
			return Top < rect.Bottom;
		}
		return false;
	}

	/// <summary>
	/// Returns the intersecting IntRect between this IntRect and the specified IntRect, or null if none was found.
	/// </summary>
	public readonly IntRect? FindIntersection(in IntRect rect)
	{
		IntRect r = new IntRect
		{
			Left = ((Left >= rect.Left) ? Left : rect.Left),
			Right = ((Right <= rect.Right) ? Right : rect.Right),
			Top = ((Top >= rect.Top) ? Top : rect.Top),
			Bottom = ((Bottom <= rect.Bottom) ? Bottom : rect.Bottom)
		};
		if (r.Left > r.Right || r.Top > r.Bottom)
		{
			return null;
		}
		return r;
	}

	/// <summary>
	/// Returns this IntRect inflated by the specified amounts in each cardinal direction.
	/// The size increase in each dimensional will actually be twice the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly IntRect Inflate(int x, int y)
	{
		return new IntRect(X - x, Y - y, Width + x * 2, Height + y * 2);
	}

	/// <summary>
	/// Returns this IntRect inflated by the specified amounts in each cardinal direction.
	/// The size increase in each dimensional will actually be twice the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly IntRect Inflate(in IntVector2 size)
	{
		return Inflate(size.X, size.Y);
	}

	/// <summary>
	/// Returns this IntRect inflated by the specified amount in each cardinal direction.
	/// The size increase in each dimensional will actually be twice the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly IntRect Inflate(int amount)
	{
		return Inflate(amount, amount);
	}

	/// <summary>
	/// Returns a version of this IntRect whose width and height are both positive.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly IntRect Regularize()
	{
		IntRect ret = this;
		if (ret.Width < 0)
		{
			ret.X = ret.Right;
			ret.Width = -ret.Width;
		}
		if (ret.Height < 0)
		{
			ret.Y = ret.Bottom;
			ret.Height = -ret.Height;
		}
		return ret;
	}

	/// <summary>
	/// Clamps the specified point so that it is inside this IntRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly IntVector2 ClampPoint(IntVector2 point)
	{
		if (point.X < Left)
		{
			point.X = Left;
		}
		else if (point.X >= Right)
		{
			point.X = Right - 1;
		}
		if (point.Y < Top)
		{
			point.Y = Top;
		}
		else if (point.Y >= Bottom)
		{
			point.Y = Bottom - 1;
		}
		return point;
	}

	/// <summary>
	/// Clamps and rounds a <see cref="T:Halfling.Geometry.Vector2" /> point to a cell inside this <see cref="T:Halfling.Geometry.IntRect" />.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly IntVector2 ClampAndRoundPoint(Vector2 point)
	{
		if (point.X < (float)Left + 0.5f)
		{
			point.X = Left;
		}
		else if (point.X >= (float)Right)
		{
			point.X = Right - 1;
		}
		else
		{
			point.X = Mathx.Floor(point.X);
		}
		if (point.Y < (float)Top + 0.5f)
		{
			point.Y = Top;
		}
		else if (point.Y >= (float)Bottom)
		{
			point.Y = Bottom - 1;
		}
		else
		{
			point.Y = Mathx.Floor(point.Y);
		}
		return (IntVector2)point;
	}

	/// <summary>
	/// Returns the result of rotating this IntRect an integer number of 90-degree rotations.
	/// The returned IntRect will always have a positive Width and Height.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly IntRect Rotate90(int rotations)
	{
		return new IntRect(Location.Rotate90(rotations), Size.Rotate90(rotations)).Regularize();
	}

	/// <summary>
	/// Returns the result of rotating this IntRect an integer number of 90-degree rotations around the specified point.
	/// The returned IntRect will always have a positive Width and Height.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly IntRect Rotate90Around(in IntVector2 point, int rotations)
	{
		return new IntRect(Location.Rotate90Around(in point, rotations), Size.Rotate90(rotations)).Regularize();
	}

	/// <summary>
	/// Returns the manhattan distance from this IntRect to the specified point.
	/// This will be zero if this IntRect contains the specified point.
	/// </summary>
	public readonly int ManhattanDistanceTo(in IntVector2 point)
	{
		int x = ((point.X < Left) ? (Left - point.X) : ((point.X > Right) ? (point.X - Right) : 0));
		int y = ((point.Y < Top) ? (Top - point.Y) : ((point.Y > Bottom) ? (point.Y - Bottom) : 0));
		return x + y;
	}

	/// <summary>
	/// Returns the manhattan distance from this IntRect to the specified IntRect.
	/// This will be zero if they intersect.
	/// </summary>
	public readonly int ManhattanDistanceTo(in IntRect rect)
	{
		int x = ((rect.Right < Left) ? (Left - rect.Right) : ((rect.Left > Right) ? (rect.Left - Right) : 0));
		int y = ((rect.Bottom < Top) ? (Top - rect.Bottom) : ((rect.Top > Bottom) ? (rect.Top - Bottom) : 0));
		return x + y;
	}

	/// <summary>
	/// Returns the string representation of this IntRect.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{X={X}, Y={Y}, Width={Width}, Height={Height}}}";
	}

	/// <summary>
	/// Returns the string representation of this IntRect using the specified formatting.
	/// </summary>
	public readonly string ToString(string format)
	{
		return $"{{X={X.ToString(format)}, Y={Y.ToString(format)}, Width={Width.ToString(format)}, Height={Height.ToString(format)}}}";
	}

	/// <summary>
	/// Returns the string representation of this IntRect.
	/// </summary>
	public readonly string ToString(IFormatProvider provider)
	{
		return $"{{X={X.ToString(provider)}, Y={Y.ToString(provider)}, Width={Width.ToString(provider)}, Height={Height.ToString(provider)}}}";
	}

	/// <summary>
	/// Returns the string representation of this IntRect using the specified formatting.
	/// </summary>
	public readonly string ToString(string? format, IFormatProvider? provider)
	{
		return $"{{X={X.ToString(format, provider)}, Y={Y.ToString(format, provider)}, Width={Width.ToString(format, provider)}, Height={Height.ToString(format, provider)}}}";
	}

	/// <summary>
	/// Returns all of the points covered by this IntRect, excluding those points on the very right and bottom edges.
	/// </summary>
	readonly IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns all of the points covered by this IntRect, excluding those points on the very right and bottom edges.
	/// </summary>
	public readonly IEnumerator<IntVector2> GetEnumerator()
	{
		for (int y = Top; y < Bottom; y++)
		{
			for (int x = Left; x < Right; x++)
			{
				yield return new IntVector2(x, y);
			}
		}
	}

	/// <summary>
	/// Returns the coordinates of the cells adjacent to this IntRect.
	/// </summary>
	/// <param name="includeCorners">Whether cells that are only adjacent by their corners are included.</param>
	public readonly IEnumerable<IntVector2> GetAdjacentCells(bool includeCorners)
	{
		for (int x = Left; x < Right; x++)
		{
			yield return new IntVector2(x, Top - 1);
			yield return new IntVector2(x, Bottom);
		}
		for (int x = Top; x < Bottom; x++)
		{
			yield return new IntVector2(Left - 1, x);
			yield return new IntVector2(Right, x);
		}
		if (includeCorners)
		{
			yield return new IntVector2(Left - 1, Top - 1);
			yield return new IntVector2(Right, Top - 1);
			yield return new IntVector2(Left - 1, Bottom);
			yield return new IntVector2(Right, Bottom);
		}
	}

	/// <summary>
	/// Return all cells within <paramref name="range" /> of this <see cref="T:Halfling.Geometry.IntRect" />, excluding its interior.
	/// Non-orthogonal distances are calculated according to <paramref name="cornerCheckMode" />.
	/// </summary>
	public IEnumerable<IntVector2> GetCellsInRange(int range, CornerCheckMode cornerCheckMode)
	{
		IntRect rect = this;
		bool ignoreCorners = cornerCheckMode == CornerCheckMode.Never || (cornerCheckMode == CornerCheckMode.Manhattan && range == 1);
		float squareRange = Mathx.Pow(range, 2f);
		foreach (IntVector2 item in _GetTopLeftCells())
		{
			yield return item;
		}
		foreach (IntVector2 item2 in _GetTopCells())
		{
			yield return item2;
		}
		foreach (IntVector2 item3 in _GetTopRightCells())
		{
			yield return item3;
		}
		foreach (IntVector2 item4 in _GetRightCells())
		{
			yield return item4;
		}
		foreach (IntVector2 item5 in _GetBottomRightCells())
		{
			yield return item5;
		}
		foreach (IntVector2 item6 in _GetBottomCells())
		{
			yield return item6;
		}
		foreach (IntVector2 item7 in _GetBottomLeftCells())
		{
			yield return item7;
		}
		foreach (IntVector2 item8 in _GetLeftCells())
		{
			yield return item8;
		}
		IEnumerable<IntVector2> _GetBottomCells()
		{
			for (int x = rect.Right - 1; x >= rect.Left; x--)
			{
				for (int y = rect.Bottom; y < rect.Bottom + range; y++)
				{
					yield return new IntVector2(x, y);
				}
			}
		}
		IEnumerable<IntVector2> _GetBottomLeftCells()
		{
			if (!ignoreCorners)
			{
				IntVector2 corner = rect.BottomLeft;
				IntVector2 cornerCell = new IntVector2(corner.X, corner.Y - 1);
				for (int y = corner.Y + range - 1; y >= corner.Y; y--)
				{
					for (int x = corner.X - 1; x >= corner.X - range; x--)
					{
						if (_IsCornerCellInShape(cornerCell, x, y))
						{
							yield return new IntVector2(x, y);
						}
					}
				}
			}
		}
		IEnumerable<IntVector2> _GetBottomRightCells()
		{
			if (!ignoreCorners)
			{
				IntVector2 corner = rect.BottomRight;
				IntVector2 cornerCell = new IntVector2(corner.X - 1, corner.Y - 1);
				for (int x = corner.X + range - 1; x >= corner.X; x--)
				{
					for (int y = corner.Y; y < corner.Y + range; y++)
					{
						if (_IsCornerCellInShape(cornerCell, x, y))
						{
							yield return new IntVector2(x, y);
						}
					}
				}
			}
		}
		IEnumerable<IntVector2> _GetLeftCells()
		{
			for (int y = rect.Bottom - 1; y >= rect.Top; y--)
			{
				for (int x = rect.Left - 1; x >= rect.Left - range; x--)
				{
					yield return new IntVector2(x, y);
				}
			}
		}
		IEnumerable<IntVector2> _GetRightCells()
		{
			for (int y = rect.Top; y < rect.Bottom; y++)
			{
				for (int x = rect.Right; x < rect.Right + range; x++)
				{
					yield return new IntVector2(x, y);
				}
			}
		}
		IEnumerable<IntVector2> _GetTopCells()
		{
			for (int x = rect.Left; x < rect.Right; x++)
			{
				for (int y = rect.Top - 1; y >= rect.Top - range; y--)
				{
					yield return new IntVector2(x, y);
				}
			}
		}
		IEnumerable<IntVector2> _GetTopLeftCells()
		{
			if (!ignoreCorners)
			{
				IntVector2 corner = rect.TopLeft;
				for (int x = corner.X - range; x < corner.X; x++)
				{
					for (int y = corner.Y - 1; y >= corner.Y - range; y--)
					{
						if (_IsCornerCellInShape(corner, x, y))
						{
							yield return new IntVector2(x, y);
						}
					}
				}
			}
		}
		IEnumerable<IntVector2> _GetTopRightCells()
		{
			if (!ignoreCorners)
			{
				IntVector2 corner = rect.TopRight;
				IntVector2 cornerCell = new IntVector2(corner.X - 1, corner.Y);
				for (int y = corner.Y - range; y < corner.Y; y++)
				{
					for (int x = corner.X; x < corner.X + range; x++)
					{
						if (_IsCornerCellInShape(cornerCell, x, y))
						{
							yield return new IntVector2(x, y);
						}
					}
				}
			}
		}
		bool _IsCornerCellInShape(IntVector2 cornerCell, int x, int y)
		{
			return cornerCheckMode switch
			{
				CornerCheckMode.Always => true, 
				CornerCheckMode.Never => false, 
				CornerCheckMode.Euclidean => Mathx.Pow(x - cornerCell.X, 2f) + Mathx.Pow(y - cornerCell.Y, 2f) <= squareRange, 
				CornerCheckMode.Manhattan => cornerCell.ManhattanDistanceTo(new IntVector2(x, y)) <= range, 
				_ => throw new ArgumentOutOfRangeException("cornerCheckMode", cornerCheckMode, null), 
			};
		}
	}

	/// <summary>
	/// Returns the coordinates of the cells inside this IntRect that are on its borders.
	/// </summary>
	public readonly IEnumerable<IntVector2> GetBorderCells()
	{
		if (Width != 0 && Height != 0)
		{
			for (int x = Left; x < Right; x++)
			{
				yield return new IntVector2(x, Top);
				yield return new IntVector2(x, Bottom - 1);
			}
			for (int x = Top + 1; x < Bottom - 1; x++)
			{
				yield return new IntVector2(Left, x);
				yield return new IntVector2(Right - 1, x);
			}
		}
	}

	/// <summary>
	/// Writes this IntRect to the specified ObjectText node.
	/// </summary>
	readonly void IBaseSerializable<ObjectTextSerializer, IOTNode>.WriteTo(ObjectTextSerializer s, IOTNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (node is OTListNode)
		{
			s.WriteToPath(node, "0", X, WriteFlags.None, null, member);
			s.WriteToPath(node, "1", Y, WriteFlags.None, null, member);
			s.WriteToPath(node, "2", Width, WriteFlags.None, null, member);
			s.WriteToPath(node, "3", Height, WriteFlags.None, null, member);
		}
		else if (node is OTGroupNode g)
		{
			if (s.HasPath(g, "X") && s.HasPath(g, "Y") && s.HasPath(g, "Width") && s.HasPath(g, "Height"))
			{
				s.WriteToPath(g, "X", X, WriteFlags.None, null, member);
				s.WriteToPath(g, "Y", Y, WriteFlags.None, null, member);
				s.WriteToPath(g, "Width", Width, WriteFlags.None, null, member);
				s.WriteToPath(g, "Height", Height, WriteFlags.None, null, member);
			}
			else if (s.HasPath(g, "Left") && s.HasPath(g, "Right") && s.HasPath(g, "Top") && s.HasPath(g, "Bottom"))
			{
				s.WriteToPath(g, "Left", Left, WriteFlags.None, null, member);
				s.WriteToPath(g, "Right", Right, WriteFlags.None, null, member);
				s.WriteToPath(g, "Top", Top, WriteFlags.None, null, member);
				s.WriteToPath(g, "Bottom", Bottom, WriteFlags.None, null, member);
			}
			else if (s.HasPath(g, "Location") && s.HasPath(g, "Size"))
			{
				s.WriteToPath(g, "Location", Location, WriteFlags.None, null, member);
				s.WriteToPath(g, "Size", Size, WriteFlags.None, null, member);
			}
			else
			{
				s.ReflectiveWrite(g, this, null, member);
			}
		}
		else
		{
			s.ReflectiveWrite(node, this, null, member);
		}
	}

	/// <summary>
	/// Writes this object to the specified BinaryWriter.
	/// </summary>
	readonly void IBaseSerializable<BinarySerializer, BinaryWriter>.WriteTo(BinarySerializer s, BinaryWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.Write(X);
		writer.Write(Y);
		writer.Write(Width);
		writer.Write(Height);
	}

	/// <summary>
	/// Writes this object to the specified ObjectBits node.
	/// </summary>
	readonly void IBaseSerializable<ObjectBitsSerializer, OBNode>.WriteTo(ObjectBitsSerializer s, OBNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryWriter writer = node.GetDataWriter();
		writer.Write(X);
		writer.Write(Y);
		writer.Write(Width);
		writer.Write(Height);
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectTextSerializer, IOTNode>.ReadContentFrom(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (source is OTGroupNode g)
		{
			if (s.TryReadFromPath<int>(g, "X", out X, ReadFlags.None, null, member) && s.TryReadFromPath<int>(g, "Y", out Y, ReadFlags.None, null, member) && s.TryReadFromPath<int>(g, "Width", out Width, ReadFlags.None, null, member) && s.TryReadFromPath<int>(g, "Height", out Height, ReadFlags.None, null, member))
			{
				return;
			}
			if (s.TryReadFromPath<int>(g, "Left", out var left, ReadFlags.None, null, member) && s.TryReadFromPath<int>(g, "Right", out var right, ReadFlags.None, null, member) && s.TryReadFromPath<int>(g, "Top", out var top, ReadFlags.None, null, member) && s.TryReadFromPath<int>(g, "Bottom", out var bottom, ReadFlags.None, null, member))
			{
				X = (Y = (Width = (Height = 0)));
				Left = left;
				Right = right;
				Top = top;
				Bottom = bottom;
				return;
			}
			if (!s.TryReadFromPath<IntVector2>(g, "Location", out var loc, ReadFlags.None, null, member) || !s.TryReadFromPath<IntVector2>(g, "Size", out var size, ReadFlags.None, null, member))
			{
				throw new DeserializeException("Unable to deserialize an IntRect from ObjectText node at path " + source.PathAndPosWithFile + ".");
			}
			X = (Y = (Width = (Height = 0)));
			Location = loc;
			Size = size;
		}
		else
		{
			if (!(source is OTListNode l))
			{
				throw new DeserializeException("Unable to deserialize an IntRect from ObjectText node at path " + source.PathAndPosWithFile + ".");
			}
			X = s.ReadFromPath<int>(l, "0", ReadFlags.None, null, member);
			Y = s.ReadFromPath<int>(l, "1", ReadFlags.None, null, member);
			Width = s.ReadFromPath<int>(l, "2", ReadFlags.None, null, member);
			Height = s.ReadFromPath<int>(l, "3", ReadFlags.None, null, member);
		}
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<BinarySerializer, BinaryReader>.ReadContentFrom(BinarySerializer s, BinaryReader source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		X = source.ReadInt32();
		Y = source.ReadInt32();
		Width = source.ReadInt32();
		Height = source.ReadInt32();
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectBitsSerializer, OBNode>.ReadContentFrom(ObjectBitsSerializer s, OBNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryReader reader = source.GetDataReader();
		X = reader.ReadInt32();
		Y = reader.ReadInt32();
		Width = reader.ReadInt32();
		Height = reader.ReadInt32();
	}

	/// <summary>
	/// Creates a new Rect of the specified size centered on the specified point.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntRect CenteredOn(in IntVector2 point, in IntVector2 size)
	{
		return new IntRect(point.X - size.X / 2, point.Y - size.Y / 2, size.X, size.Y);
	}

	/// <summary>
	/// Creates a new IntRect from the specified left, top, right, and bottom edges.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntRect FromEdges(int left, int top, int right, int bottom)
	{
		return new IntRect(left, top, right - left, bottom - top);
	}

	/// <summary>
	/// Creates the smallest possible IntRect that bounds the specified point Vectors.
	/// </summary>
	public static IntRect BoundPoints(in IntVector2 p1, in IntVector2 p2)
	{
		int left = Mathx.Min(p1.X, p2.X);
		int right = Mathx.Max(p1.X, p2.X);
		int top = Mathx.Min(p1.Y, p2.Y);
		int bottom = Mathx.Max(p1.Y, p2.Y);
		return FromEdges(left, top, right, bottom);
	}

	/// <summary>
	/// Creates the smallest possible IntRect that bounds the specified point Vectors.
	/// </summary>
	public static IntRect BoundPoints(in IntVector2 p1, in IntVector2 p2, in IntVector2 p3)
	{
		int left = Mathx.Min(Mathx.Min(p1.X, p2.X), p3.X);
		int right = Mathx.Max(Mathx.Max(p1.X, p2.X), p3.X);
		int top = Mathx.Min(Mathx.Min(p1.Y, p2.Y), p3.Y);
		int bottom = Mathx.Max(Mathx.Max(p1.Y, p2.Y), p3.Y);
		return FromEdges(left, top, right, bottom);
	}

	/// <summary>
	/// Creates the smallest possible IntRect that bounds the specified point Vectors.
	/// </summary>
	public static IntRect BoundPoints(in IntVector2 p1, in IntVector2 p2, in IntVector2 p3, in IntVector2 p4)
	{
		int left = Mathx.Min(Mathx.Min(p1.X, p2.X), Mathx.Min(p3.X, p4.X));
		int right = Mathx.Max(Mathx.Max(p1.X, p2.X), Mathx.Max(p3.X, p4.X));
		int top = Mathx.Min(Mathx.Min(p1.Y, p2.Y), Mathx.Min(p3.Y, p4.Y));
		int bottom = Mathx.Max(Mathx.Max(p1.Y, p2.Y), Mathx.Max(p3.Y, p4.Y));
		return FromEdges(left, top, right, bottom);
	}

	/// <summary>
	/// Creates the smallest possible IntRect that bounds the specified Points.
	/// </summary>
	public static IntRect BoundPoints(in IntVector2 p1, in IntVector2 p2, in IntVector2 p3, in IntVector2 p4, params IEnumerable<IntVector2> points)
	{
		if (points == null)
		{
			throw new ArgumentNullException("points");
		}
		return BoundRects(BoundPoints(in p1, in p2, in p3, in p4), BoundPoints(points));
	}

	/// <summary>
	/// Creates the smallest possible IntRect that bounds the specified Points.
	/// </summary>
	public static IntRect BoundPoints(IEnumerable<IntVector2> points)
	{
		if (points == null)
		{
			throw new ArgumentNullException("points");
		}
		int left = int.MaxValue;
		int right = int.MinValue;
		int top = int.MaxValue;
		int bottom = int.MinValue;
		foreach (IntVector2 p in points)
		{
			left = Mathx.Min(p.X, left);
			right = Mathx.Max(p.X, right);
			top = Mathx.Min(p.Y, top);
			bottom = Mathx.Max(p.Y, bottom);
		}
		return FromEdges(left, top, right, bottom);
	}

	/// <summary>
	/// Returns the smallest possible IntRect that bounds the specified IntRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntRect BoundRects(in IntRect r1, in IntRect r2)
	{
		return FromEdges(Mathx.Min(r1.Left, r2.Left), Mathx.Min(r1.Top, r2.Top), Mathx.Max(r1.Right, r2.Right), Mathx.Max(r1.Bottom, r2.Bottom));
	}

	/// <summary>
	/// Returns the smallest possible IntRect that bounds the specified IntRect.
	/// </summary>
	/// <returns>Null if no IntRect were specified.</returns>
	public static IntRect? BoundRects(in IntRect r1, in IntRect r2, params IEnumerable<IntRect> rects)
	{
		return BoundRects(BoundRects(in r1, in r2), BoundRects(rects));
	}

	/// <summary>
	/// Returns the smallest possible IntRect that bounds the specified IntRect.
	/// </summary>
	/// <returns>Null if no IntRect were specified.</returns>
	public static IntRect BoundRects(IEnumerable<IntRect> rects)
	{
		if (rects == null)
		{
			throw new ArgumentNullException("rects");
		}
		int left = int.MaxValue;
		int right = int.MinValue;
		int top = int.MaxValue;
		int bottom = int.MinValue;
		foreach (IntRect r in rects)
		{
			left = Mathx.Min(r.Left, left);
			right = Mathx.Max(r.Right, right);
			top = Mathx.Min(r.Top, top);
			bottom = Mathx.Max(r.Bottom, bottom);
		}
		return FromEdges(left, top, right, bottom);
	}

	/// <summary>
	/// Returns an IntRect created by rounding the specified Rect to the nearest whole numbers.
	/// </summary>
	public static IntRect FromRounded(Rect r)
	{
		return new IntRect((int)Mathx.Round(r.X), (int)Mathx.Round(r.Y), (int)Mathx.Round(r.Width), (int)Mathx.Round(r.Height));
	}

	/// <summary>
	/// Returns an IntRect created by bounding the specified Rect to the nearest whole numbers that contain it.
	/// </summary>
	public static IntRect FromBounded(Rect r)
	{
		return FromEdges((int)Mathx.Floor(r.Left), (int)Mathx.Floor(r.Top), (int)Mathx.Ceiling(r.Right), (int)Mathx.Ceiling(r.Bottom));
	}

	/// <summary>
	/// Returns whether the specified IntRects are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(in IntRect a, in IntRect b)
	{
		if (a.X == b.X && a.Y == b.Y && a.Width == b.Width)
		{
			return a.Height == b.Height;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified IntRects are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(in IntRect a, in IntRect b)
	{
		if (a.X == b.X && a.Y == b.Y && a.Width == b.Width)
		{
			return a.Height != b.Height;
		}
		return true;
	}

	/// <summary>
	/// Implicitly converts an IntRect to a System.Drawing.Rectangle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Rectangle(in IntRect r)
	{
		return new Rectangle(r.X, r.Y, r.Width, r.Height);
	}

	/// <summary>
	/// Implicitly converts an IntRect to a System.Drawing.RectangleF.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator RectangleF(in IntRect r)
	{
		return new RectangleF(r.X, r.Y, r.Width, r.Height);
	}

	/// <summary>
	/// Implicitly converts a System.Drawing.Rectangle to an IntRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator IntRect(in Rectangle r)
	{
		return new IntRect
		{
			X = r.X,
			Y = r.Y,
			Width = r.Width,
			Height = r.Height
		};
	}

	/// <summary>
	/// Explicitly converts a System.Drawing.RectangleF to an IntRect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator IntRect(in RectangleF r)
	{
		return Rectangle.Truncate(r);
	}

	/// <summary>
	/// Returns the EditorFormFactor which indicates how the GUI created by OnEditorGui should be inserted into its parent GUI.
	/// </summary>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	readonly EditorFormFactor IEditable.GetEditorFormFactor(EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		return EditorFormFactor.Inline;
	}

	/// <summary>
	/// Uses the passed QuickGui object to create an editor GUI for this object.
	/// </summary>
	/// <param name="gui">The QuickGui object used to create the GUI.</param>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	/// <returns>The new object value as edited by the user.</returns>
	object? IEditable.OnEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		QuickVar<bool> useLtrb = gui.GetVariable<bool>(curPath + ".useLtrb");
		ContextMenuRef contextMenu;
		bool open;
		using (gui.ContextMenu(out contextMenu, out open))
		{
			if (open)
			{
				bool wasUseLtrb = useLtrb;
				if (gui.MenuToggleItem(ToggleButton.Style.Radio, "XYWH", !wasUseLtrb) & wasUseLtrb)
				{
					useLtrb.Value = false;
				}
				if (gui.MenuToggleItem(ToggleButton.Style.Radio, "LTRB", wasUseLtrb) && !wasUseLtrb)
				{
					useLtrb.Value = true;
				}
			}
		}
		using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, EditorHelpers.ReadOnly(flags), contextMenu, EditorHelpers.ContextMenuTooltip))
		{
			if ((bool)useLtrb)
			{
				using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.WidgetPadding(0f, 0f)))
				{
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("L:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						Left = gui.Int32EditField(Left);
					}
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("T:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						Top = gui.Int32EditField(Top);
					}
				}
				using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.WidgetPadding(0f, 0f)))
				{
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("R:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						Right = gui.Int32EditField(Right);
					}
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("B:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						Bottom = gui.Int32EditField(Bottom);
					}
				}
			}
			else
			{
				using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.WidgetPadding(0f, 0f)))
				{
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("X:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						gui.Int32EditField(ref X);
					}
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("Y:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						gui.Int32EditField(ref Y);
					}
				}
				using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.WidgetPadding(0f, 0f)))
				{
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("W:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						gui.Int32EditField(ref Width);
					}
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("H:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						gui.Int32EditField(ref Height);
					}
				}
			}
		}
		return this;
	}
}
