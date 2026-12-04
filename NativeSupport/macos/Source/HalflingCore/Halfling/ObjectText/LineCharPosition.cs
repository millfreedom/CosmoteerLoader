using System;

namespace Halfling.ObjectText;

/// <summary>
/// Stores a position within a file.
/// </summary>
public readonly struct LineCharPosition : IEquatable<LineCharPosition>, IComparable<LineCharPosition>
{
	public static readonly LineCharPosition Initial = new LineCharPosition(1, 1);

	public readonly int Line;

	public readonly int Char;

	/// <summary>
	/// Initializes a new LineCharPosition.
	/// </summary>
	public LineCharPosition(int line, int cha)
	{
		Line = line;
		Char = cha;
	}

	/// <summary>
	/// Deconstructs this LineCharPosition into its constituent values.
	/// </summary>
	public void Deconstruct(out int line, out int cha)
	{
		line = Line;
		cha = Char;
	}

	/// <summary>
	/// Returns whether this LineCharPosition is equal to the specified object.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj is LineCharPosition lcp)
		{
			return Equals(lcp);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this LineCharPosition is equal to the specified LineCharPosition.
	/// </summary>
	public bool Equals(LineCharPosition lcp)
	{
		if (Line == lcp.Line)
		{
			return Char == lcp.Char;
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this LineCharPosition.
	/// </summary>
	public override int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + Line.GetHashCode();
		return hash * 23 + Char.GetHashCode();
	}

	/// <summary>
	/// Compares this LineCharPosition to the specified LineCharPosition and returns the result.
	/// </summary>
	public int CompareTo(LineCharPosition lcp)
	{
		int res = Line.CompareTo(lcp.Line);
		if (res == 0)
		{
			return Char.CompareTo(lcp.Char);
		}
		return res;
	}

	/// <summary>
	/// Returns the string representation of this position.
	/// </summary>
	public override string ToString()
	{
		return $"Line={Line},Char={Char}";
	}

	/// <summary>
	/// Returns a new position advanced based on the specified input.
	/// </summary>
	public LineCharPosition Advance(char input)
	{
		if (input == '\n')
		{
			return new LineCharPosition(Line + 1, 1);
		}
		return new LineCharPosition(Line, Char + 1);
	}

	/// <summary>
	/// Returns a new position advanced based on the specified input.
	/// </summary>
	public LineCharPosition Advance(string input)
	{
		return Advance(input, 0, input.Length);
	}

	/// <summary>
	/// Returns a new position advanced based on the specified input.
	/// </summary>
	public LineCharPosition Advance(string input, int startIndex, int length)
	{
		int line = Line;
		int cha = Char;
		for (int i = 0; i < length; i++)
		{
			if (input[i + startIndex] == '\n')
			{
				line++;
				cha = 1;
			}
			else
			{
				cha++;
			}
		}
		return new LineCharPosition(line, cha);
	}

	/// <summary>
	/// Returns whether the specified LineCharPosition objects are equal.
	/// </summary>
	public static bool operator ==(LineCharPosition lcp1, LineCharPosition lcp2)
	{
		return lcp1.Equals(lcp2);
	}

	/// <summary>
	/// Returns whether the specified LineCharPosition objects are not equal.
	/// </summary>
	public static bool operator !=(LineCharPosition lcp1, LineCharPosition lcp2)
	{
		return !lcp1.Equals(lcp2);
	}
}
