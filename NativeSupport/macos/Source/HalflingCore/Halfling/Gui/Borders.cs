using System;
using System.Reflection;
using Halfling.Geometry;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;

namespace Halfling.Gui;

/// <summary>
/// Contains values for the sizes of left, right, top, and bottom borders.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public struct Borders : IEquatable<Borders>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>
{
	public static readonly Borders Zero = new Borders(0f);

	[Serialize(Optional = true, InheritMember = true)]
	public float Left;

	[Serialize(Optional = true, InheritMember = true)]
	public float Top;

	[Serialize(Optional = true, InheritMember = true)]
	public float Right;

	[Serialize(Optional = true, InheritMember = true)]
	public float Bottom;

	/// <summary>
	/// Initializes a new Borders object with the specified values.
	/// </summary>
	public Borders(float left, float top, float right, float bottom)
	{
		Left = left;
		Top = top;
		Right = right;
		Bottom = bottom;
	}

	/// <summary>
	/// Initializes a new Borders object where the left, top, right, and bottom values are all set to the specified value.
	/// </summary>
	public Borders(float value)
	{
		Left = value;
		Top = value;
		Right = value;
		Bottom = value;
	}

	/// <summary>
	/// Deconstructs this Borders into its constituent values.
	/// </summary>
	public readonly void Deconstruct(out float left, out float top, out float right, out float bottom)
	{
		left = Left;
		top = Top;
		right = Right;
		bottom = Bottom;
	}

	/// <summary>
	/// Adds the borders values specified by this Borders object to the edges of the specified rect.
	/// </summary>
	public readonly Rect ExtendRect(Rect rect)
	{
		rect.X -= Left;
		rect.Width += Left + Right;
		rect.Y -= Top;
		rect.Height += Top + Bottom;
		return rect;
	}

	/// <summary>
	/// Subtracts the borders values specified by this Borders object from the edges of the specified rect.
	/// </summary>
	public readonly Rect ShrinkRect(Rect rect)
	{
		rect.X += Left;
		rect.Width -= Left + Right;
		rect.Y += Top;
		rect.Height -= Top + Bottom;
		return rect;
	}

	public readonly Vector2 ExtendVector(Vector2 vector)
	{
		vector.X += Left + Right;
		vector.Y += Top + Bottom;
		return vector;
	}

	public readonly Vector2 ShrinkVector(Vector2 vector)
	{
		vector.X -= Left + Right;
		vector.Y -= Top + Bottom;
		return vector;
	}

	/// <summary>
	/// Returns whether this Borders object is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is Borders b)
		{
			return Equals(b);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Borders object is equal to the specified Borders object.
	/// </summary>
	public readonly bool Equals(Borders b)
	{
		if (Left.Equals(b.Left) && Top.Equals(b.Top) && Right.Equals(b.Right))
		{
			return Bottom.Equals(b.Bottom);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this Borders object.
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
	/// Returns the string representation of this Borders object.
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
			Bottom = (Right = (Top = (Left = s.Read<float>(f, ReadFlags.None, null, member))));
		}
		else if (source is OTListNode l)
		{
			Left = s.ReadFromPath<float>(l, "0", ReadFlags.None, null, member);
			Top = s.ReadFromPath<float>(l, "1", ReadFlags.None, null, member);
			Right = s.ReadFromPath<float>(l, "2", ReadFlags.None, null, member);
			Bottom = s.ReadFromPath<float>(l, "3", ReadFlags.None, null, member);
		}
		else
		{
			Left = s.ReadOptionalFromPath(source, "Left", 0f, ReadFlags.None, null, member);
			Top = s.ReadOptionalFromPath(source, "Top", 0f, ReadFlags.None, null, member);
			Right = s.ReadOptionalFromPath(source, "Right", 0f, ReadFlags.None, null, member);
			Bottom = s.ReadOptionalFromPath(source, "Bottom", 0f, ReadFlags.None, null, member);
		}
	}

	/// <summary>
	/// Returns whether the specified Borders objects are equal.
	/// </summary>
	public static bool operator ==(Borders b1, Borders b2)
	{
		if (b1.Left == b2.Left && b1.Top == b2.Top && b1.Right == b2.Right)
		{
			return b1.Bottom == b2.Bottom;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified Borders objects are not equal.
	/// </summary>
	public static bool operator !=(Borders b1, Borders b2)
	{
		if (b1.Left == b2.Left && b1.Top == b2.Top && b1.Right == b2.Right)
		{
			return b1.Bottom != b2.Bottom;
		}
		return true;
	}

	/// <summary>
	/// Adds the specified Borders objects together, combining the sizes of their borders.
	/// </summary>
	public static Borders operator +(Borders b1, Borders b2)
	{
		return new Borders(b1.Left + b2.Left, b1.Top + b2.Top, b1.Right + b2.Right, b1.Bottom + b2.Bottom);
	}

	/// <summary>
	/// Subtracts the sizes of the borders of 'b2' from those of 'b1' and returns the result.
	/// </summary>
	public static Borders operator -(Borders b1, Borders b2)
	{
		return new Borders(b1.Left - b2.Left, b1.Top - b2.Top, b1.Right - b2.Right, b1.Bottom - b2.Bottom);
	}

	/// <summary>
	/// Multiplies each value of the specified Borders object by the specified factor.
	/// </summary>
	public static Borders operator *(Borders b, float f)
	{
		return new Borders(b.Left * f, b.Top * f, b.Right * f, b.Bottom * f);
	}

	/// <summary>
	/// Multiplies each value of the specified Borders object by the specified factor.
	/// </summary>
	public static Borders operator /(Borders b, float d)
	{
		return new Borders(b.Left / d, b.Top / d, b.Right / d, b.Bottom / d);
	}

	/// <summary>
	/// Multiplies each value of 'b1' with the corresponding values of 'b2'.
	/// </summary>
	public static Borders operator *(Borders b1, Borders b2)
	{
		return new Borders(b1.Left * b2.Left, b1.Top * b2.Top, b1.Right * b2.Right, b1.Bottom * b2.Bottom);
	}

	/// <summary>
	/// Divides each value of 'b1' by the corresponding values of 'b2'.
	/// </summary>
	public static Borders operator /(Borders b1, Borders b2)
	{
		return new Borders(b1.Left / b2.Left, b1.Top / b2.Top, b1.Right / b2.Right, b1.Bottom / b2.Bottom);
	}
}
