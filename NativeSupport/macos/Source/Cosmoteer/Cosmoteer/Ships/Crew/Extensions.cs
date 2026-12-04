using System;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Crew;

/// <summary>
/// Contains various crew-related extension methods.
/// </summary>
internal static class Extensions
{
	/// <summary>
	/// Returns the TravelDirection opposite of the specified TravelDirection.
	/// </summary>
	public static TravelDirection Opposite(this TravelDirection dir)
	{
		return dir switch
		{
			TravelDirection.Up => TravelDirection.Down, 
			TravelDirection.Left => TravelDirection.Right, 
			TravelDirection.Right => TravelDirection.Left, 
			TravelDirection.Down => TravelDirection.Up, 
			_ => throw new InvalidOperationException($"Unknown TravelDirection '{dir}'."), 
		};
	}

	/// <summary>
	/// Returns this TravelDirection rotated clockwise in the specified number of 90-degree increments and then possibly flips it horizontally.
	/// </summary>
	public static TravelDirection RotateFlip(this TravelDirection dir, int rot, bool flipX)
	{
		switch (rot)
		{
		case 0:
			switch (dir)
			{
			case TravelDirection.Up:
				return TravelDirection.Up;
			case TravelDirection.Left:
				if (!flipX)
				{
					return TravelDirection.Left;
				}
				return TravelDirection.Right;
			case TravelDirection.Right:
				if (!flipX)
				{
					return TravelDirection.Right;
				}
				return TravelDirection.Left;
			case TravelDirection.Down:
				return TravelDirection.Down;
			case TravelDirection.None:
				return TravelDirection.None;
			default:
				throw new ArgumentOutOfRangeException("dir", dir, null);
			}
		case 1:
			switch (dir)
			{
			case TravelDirection.Up:
				if (!flipX)
				{
					return TravelDirection.Left;
				}
				return TravelDirection.Right;
			case TravelDirection.Left:
				return TravelDirection.Down;
			case TravelDirection.Right:
				return TravelDirection.Up;
			case TravelDirection.Down:
				if (!flipX)
				{
					return TravelDirection.Right;
				}
				return TravelDirection.Left;
			case TravelDirection.None:
				return TravelDirection.None;
			default:
				throw new ArgumentOutOfRangeException("dir", dir, null);
			}
		case 2:
			switch (dir)
			{
			case TravelDirection.Up:
				return TravelDirection.Down;
			case TravelDirection.Left:
				if (!flipX)
				{
					return TravelDirection.Right;
				}
				return TravelDirection.Left;
			case TravelDirection.Right:
				if (!flipX)
				{
					return TravelDirection.Left;
				}
				return TravelDirection.Right;
			case TravelDirection.Down:
				return TravelDirection.Up;
			case TravelDirection.None:
				return TravelDirection.None;
			default:
				throw new ArgumentOutOfRangeException("dir", dir, null);
			}
		case 3:
			switch (dir)
			{
			case TravelDirection.Up:
				if (!flipX)
				{
					return TravelDirection.Right;
				}
				return TravelDirection.Left;
			case TravelDirection.Left:
				return TravelDirection.Up;
			case TravelDirection.Right:
				return TravelDirection.Down;
			case TravelDirection.Down:
				if (!flipX)
				{
					return TravelDirection.Left;
				}
				return TravelDirection.Right;
			case TravelDirection.None:
				return TravelDirection.None;
			default:
				throw new ArgumentOutOfRangeException("dir", dir, null);
			}
		default:
			throw new Exception("Internal error.");
		}
	}

	/// <summary>
	/// Returns the cell in the direction specified from the specifie cell.
	/// </summary>
	public static IntVector2 AtDirection(this IntVector2 cell, TravelDirection dir)
	{
		return dir switch
		{
			TravelDirection.Up => new IntVector2(cell.X, cell.Y - 1), 
			TravelDirection.Left => new IntVector2(cell.X - 1, cell.Y), 
			TravelDirection.Right => new IntVector2(cell.X + 1, cell.Y), 
			TravelDirection.Down => new IntVector2(cell.X, cell.Y + 1), 
			_ => throw new InvalidOperationException($"Unknown TravelDirection '{dir}'."), 
		};
	}
}
