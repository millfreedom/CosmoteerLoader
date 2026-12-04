using System;

namespace Halfling.Graphics.Text;

/// <summary>
/// Stores the location of a text entry/selection caret in a string of text.
/// </summary>
public struct CaretLocation : IEquatable<CaretLocation>, IComparable<CaretLocation>
{
	/// <summary>
	/// Specifies on which side of a character the text entry/selection caret is located.
	/// </summary>
	public enum CharSide
	{
		/// <summary>
		/// The caret is on the left side of the character.
		/// </summary>
		Left,
		/// <summary>
		/// The caret is on the right side of the character.
		/// </summary>
		Right
	}

	/// <summary>
	/// The index of the character whose left or right side is the location of the caret.
	/// </summary>
	public int Index;

	/// <summary>
	/// Whether the caret is on the left or right side of the character referred to by the Index property.
	/// </summary>
	public CharSide Side;

	/// <summary>
	/// Gets the index of the character immediately after the caret location.
	/// </summary>
	public readonly int NextCharIndex => Side switch
	{
		CharSide.Left => Index, 
		CharSide.Right => Index + 1, 
		_ => throw new NotSupportedException($"Unknown CharSide '{Side}'."), 
	};

	/// <summary>
	/// Gets the index of the character immediately before the caret location.
	/// </summary>
	public readonly int PrevCharIndex => Side switch
	{
		CharSide.Left => Index - 1, 
		CharSide.Right => Index, 
		_ => throw new NotSupportedException($"Unknown CharSide '{Side}'."), 
	};

	/// <summary>
	/// Initializes a new CaretLocation with the specified values.
	/// </summary>
	public CaretLocation(int index, CharSide side)
	{
		Index = index;
		Side = side;
	}

	/// <summary>
	/// Returns whether this CaretLocation is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is CaretLocation cl)
		{
			return Equals(cl);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this CaretLocation is equal to the specified other CaretLocation.
	/// </summary>
	public readonly bool Equals(CaretLocation other)
	{
		if (Index == other.Index)
		{
			return Side == other.Side;
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this CaretLocation.
	/// </summary>
	public override readonly int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + Index.GetHashCode();
		int num = hash * 23;
		int side = (int)Side;
		return num + side.GetHashCode();
	}

	/// <summary>
	/// Compares this CaretLocation to the specified CaretLocation.
	/// </summary>
	public readonly int CompareTo(CaretLocation other)
	{
		int ret = other.Index - Index;
		if (ret != 0)
		{
			return ret;
		}
		return other.Side - Side;
	}

	/// <summary>
	/// Returns the string representation of this CaretLocation.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{{Index} {Side}}}";
	}

	/// <summary>
	/// Returns whether the specified CaretLocation values are equal.
	/// </summary>
	public static bool operator ==(CaretLocation cl1, CaretLocation cl2)
	{
		return cl1.Equals(cl2);
	}

	/// <summary>
	/// Returns whether the specified CaretLocation values are not equal.
	/// </summary>
	public static bool operator !=(CaretLocation cl1, CaretLocation cl2)
	{
		return !cl1.Equals(cl2);
	}
}
