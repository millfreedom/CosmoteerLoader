using System;
using Halfling.Geometry;

namespace Cosmoteer.Generators.Ships.Stages.Structural;

/// <summary>
/// Pairs a grid coordinate with a direction.
/// Specifies where and what direction a new structural module should be placed.
/// </summary>
internal struct BuildPoint : IEquatable<BuildPoint>, IComparable<BuildPoint>
{
	public IntVector2 Location;

	public BuildPointDirection Direction;

	/// <summary>
	/// Initializes a new BuildPoint from the specified values.
	/// </summary>
	public BuildPoint(IntVector2 loc, BuildPointDirection dir)
	{
		Location = loc;
		Direction = dir;
	}

	/// <summary>
	/// Initializes a new BuildPoint from the specified values.
	/// </summary>
	public BuildPoint(int x, int y, BuildPointDirection dir)
	{
		Location = new IntVector2(x, y);
		Direction = dir;
	}

	/// <summary>
	/// Returns whether this BuildPoint is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is BuildPoint bp)
		{
			return Equals(bp);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this BuildPoint is equal to the specified BuildPoint.
	/// </summary>
	public readonly bool Equals(BuildPoint bp)
	{
		if (Location == bp.Location)
		{
			return Direction == bp.Direction;
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this BuildPoint.
	/// </summary>
	public override readonly int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + Location.GetHashCode();
		return hash * 23 + Direction.GetHashCode();
	}

	/// <summary>
	/// Compares this BuildPoint to the specified BuildPoint.
	/// </summary>
	public readonly int CompareTo(BuildPoint bp)
	{
		int ret = Location.CompareTo(in bp.Location);
		if (ret == 0)
		{
			return Direction.CompareTo(bp.Direction);
		}
		return ret;
	}

	/// <summary>
	/// Returns whether the specified BuildPoints are equal.
	/// </summary>
	public static bool operator ==(BuildPoint bp1, BuildPoint bp2)
	{
		return bp1.Equals(bp2);
	}

	/// <summary>
	/// Returns whether the specified BuildPoints are equal.
	/// </summary>
	public static bool operator !=(BuildPoint bp1, BuildPoint bp2)
	{
		return bp1.Equals(bp2);
	}
}
