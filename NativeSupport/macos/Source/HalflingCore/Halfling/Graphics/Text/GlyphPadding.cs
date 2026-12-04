using System;
using System.Reflection;
using Halfling.Geometry;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;

namespace Halfling.Graphics.Text;

/// <summary>
/// Contains values for the sizes of left, right, top, and bottom character glyph padding.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public struct GlyphPadding : IEquatable<GlyphPadding>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>
{
	public static readonly GlyphPadding Zero = new GlyphPadding(0);

	[Serialize(Optional = true, InheritMember = true)]
	public int Left;

	[Serialize(Optional = true, InheritMember = true)]
	public int Top;

	[Serialize(Optional = true, InheritMember = true)]
	public int Right;

	[Serialize(Optional = true, InheritMember = true)]
	public int Bottom;

	/// <summary>
	/// Initializes a new GlyphPadding object with the specified values.
	/// </summary>
	public GlyphPadding(int left, int top, int right, int bottom)
	{
		Left = left;
		Top = top;
		Right = right;
		Bottom = bottom;
	}

	/// <summary>
	/// Initializes a new GlyphPadding object where the left, top, right, and bottom values are all set to the specified value.
	/// </summary>
	public GlyphPadding(int value)
	{
		Left = value;
		Top = value;
		Right = value;
		Bottom = value;
	}

	/// <summary>
	/// Deconstructs this GlyphPadding into its constituent values.
	/// </summary>
	public readonly void Deconstruct(out float left, out float top, out float right, out float bottom)
	{
		left = Left;
		top = Top;
		right = Right;
		bottom = Bottom;
	}

	/// <summary>
	/// Adds the padding values specified by this GlyphPadding object to the edges of the specified rect.
	/// </summary>
	public readonly IntRect ExtendRect(IntRect rect)
	{
		rect.Left -= Left;
		rect.Right += Right;
		rect.Top -= Top;
		rect.Bottom += Bottom;
		return rect;
	}

	/// <summary>
	/// Subtracts the padding values specified by this GlyphPadding object from the edges of the specified rect.
	/// </summary>
	public readonly IntRect ShrinkRect(IntRect rect)
	{
		rect.Left += Left;
		rect.Right -= Right;
		rect.Top += Top;
		rect.Bottom -= Bottom;
		return rect;
	}

	/// <summary>
	/// Adds the padding values specified by this GlyphPadding object to the edges of the specified rect.
	/// </summary>
	public readonly Rect ExtendRect(Rect rect)
	{
		rect.Left -= Left;
		rect.Right += Right;
		rect.Top -= Top;
		rect.Bottom += Bottom;
		return rect;
	}

	/// <summary>
	/// Subtracts the padding values specified by this GlyphPadding object from the edges of the specified rect.
	/// </summary>
	public readonly Rect ShrinkRect(Rect rect)
	{
		rect.Left += Left;
		rect.Right -= Right;
		rect.Top += Top;
		rect.Bottom -= Bottom;
		return rect;
	}

	/// <summary>
	/// Returns whether this GlyphPadding object is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is GlyphPadding gp)
		{
			return Equals(gp);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this GlyphPadding object is equal to the specified GlyphPadding object.
	/// </summary>
	public readonly bool Equals(GlyphPadding b)
	{
		if (Left.Equals(b.Left) && Top.Equals(b.Top) && Right.Equals(b.Right))
		{
			return Bottom.Equals(b.Bottom);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this GlyphPadding object.
	/// </summary>
	public override readonly int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + Left.GetHashCode();
		hash = hash * 23 + Top.GetHashCode();
		hash = hash * 23 + Right.GetHashCode();
		return hash * 23 + Bottom.GetHashCode();
	}

	/// <summary>
	/// Returns the string representation of this GlyphPadding object.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{Left={Left},Top={Top},Right={Right},Bottom={Bottom}}}";
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectTextSerializer, IOTNode>.ReadContentFrom(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (source is OTFieldNode f)
		{
			Bottom = (Right = (Top = (Left = s.Read<int>(f, ReadFlags.None, null, member))));
		}
		else if (source is OTListNode l)
		{
			Left = s.ReadFromPath<int>(l, "0", ReadFlags.None, null, member);
			Top = s.ReadFromPath<int>(l, "1", ReadFlags.None, null, member);
			Right = s.ReadFromPath<int>(l, "2", ReadFlags.None, null, member);
			Bottom = s.ReadFromPath<int>(l, "3", ReadFlags.None, null, member);
		}
		else
		{
			Left = s.ReadOptionalFromPath(source, "Left", 0, ReadFlags.None, null, member);
			Top = s.ReadOptionalFromPath(source, "Top", 0, ReadFlags.None, null, member);
			Right = s.ReadOptionalFromPath(source, "Right", 0, ReadFlags.None, null, member);
			Bottom = s.ReadOptionalFromPath(source, "Bottom", 0, ReadFlags.None, null, member);
		}
	}

	/// <summary>
	/// Returns whether the specified GlyphPadding objects are equal.
	/// </summary>
	public static bool operator ==(GlyphPadding b1, GlyphPadding b2)
	{
		if (b1.Left == b2.Left && b1.Top == b2.Top && b1.Right == b2.Right)
		{
			return b1.Bottom == b2.Bottom;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified GlyphPadding objects are not equal.
	/// </summary>
	public static bool operator !=(GlyphPadding b1, GlyphPadding b2)
	{
		if (b1.Left == b2.Left && b1.Top == b2.Top && b1.Right == b2.Right)
		{
			return b1.Bottom != b2.Bottom;
		}
		return true;
	}

	/// <summary>
	/// Adds the specified GlyphPadding objects together, combining the sizes of their borders.
	/// </summary>
	public static GlyphPadding operator +(GlyphPadding b1, GlyphPadding b2)
	{
		return new GlyphPadding(b1.Left + b2.Left, b1.Top + b2.Top, b1.Right + b2.Right, b1.Bottom + b2.Bottom);
	}

	/// <summary>
	/// Subtracts the sizes of the borders of 'b2' from those of 'b1' and returns the result.
	/// </summary>
	public static GlyphPadding operator -(GlyphPadding b1, GlyphPadding b2)
	{
		return new GlyphPadding(b1.Left - b2.Left, b1.Top - b2.Top, b1.Right - b2.Right, b1.Bottom - b2.Bottom);
	}

	/// <summary>
	/// Adds the specified GlyphPadding objects together, combining the sizes of their borders.
	/// </summary>
	public static GlyphPadding operator *(GlyphPadding b, float f)
	{
		return new GlyphPadding((int)((float)b.Left * f), (int)((float)b.Top * f), (int)((float)b.Right * f), (int)((float)b.Bottom * f));
	}

	/// <summary>
	/// Adds the specified GlyphPadding objects together, combining the sizes of their borders.
	/// </summary>
	public static GlyphPadding operator *(float f, GlyphPadding b)
	{
		return new GlyphPadding((int)((float)b.Left * f), (int)((float)b.Top * f), (int)((float)b.Right * f), (int)((float)b.Bottom * f));
	}
}
