using System;
using System.Runtime.CompilerServices;
using Halfling;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Doors;

/// <summary>
/// Stores the location and orientation of a door.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal record struct DoorLocation(IntVector2 Cell, DoorOrientation Orientation) : IComparable<DoorLocation>
{
	/// <summary>
	/// The cell whose upper-left corner coincides with the either the door's top (vertical door) or the door's left (horizontal door).
	/// </summary>
	[Serialize]
	public IntVector2 Cell = Cell;

	/// <summary>
	/// Whether the door is oriented horizontally or vertically;
	/// </summary>
	[Serialize]
	public DoorOrientation Orientation = Orientation;

	/// <summary>
	/// Gets the other cell that is bordered by a door in this location.
	/// </summary>
	public readonly IntVector2 OppositeCell => Orientation switch
	{
		DoorOrientation.Horizontal => new IntVector2(Cell.X, Cell.Y - 1), 
		DoorOrientation.Vertical => new IntVector2(Cell.X - 1, Cell.Y), 
		_ => throw new NotSupportedException($"Unknown DoorOrientation '{Orientation}'."), 
	};

	/// <summary>
	/// Gets the ship-relative center of a door in this location.
	/// </summary>
	public readonly Vector2 Center => Orientation switch
	{
		DoorOrientation.Horizontal => (Vector2)Cell + new Vector2(0.5f, 0f), 
		DoorOrientation.Vertical => (Vector2)Cell + new Vector2(0f, 0.5f), 
		_ => throw new NotSupportedException($"Unknown DoorOrientation '{Orientation}'."), 
	};

	/// <summary>
	/// Gets the orientation of this door location as a Direction.
	/// </summary>
	public readonly Direction Direction
	{
		get
		{
			if (Orientation != DoorOrientation.Horizontal)
			{
				return Direction.Down;
			}
			return Direction.Right;
		}
	}

	/// <summary>
	/// Given the specified part rect, outputs which of the Cell and OppositeCell fields are inside and outside the rect.
	/// Assumes that one of those cells is inside the rect.
	/// </summary>
	public readonly void IdentifyCells(IntRect partRect, out IntVector2 insideCell, out IntVector2 outsideCell)
	{
		if (partRect.Contains(in Cell))
		{
			insideCell = Cell;
			outsideCell = OppositeCell;
		}
		else
		{
			insideCell = OppositeCell;
			outsideCell = Cell;
		}
	}

	/// <summary>
	/// Given the specified part rect, returns which of the Cell and OppositeCell fields is inside the rect.
	/// Assumes that one of those cells is inside the rect.
	/// </summary>
	public readonly IntVector2 IdentifyInsideCell(IntRect partRect)
	{
		if (partRect.Contains(in Cell))
		{
			return Cell;
		}
		return OppositeCell;
	}

	/// <summary>
	/// Given the specified part rect, returns which of the Cell and OppositeCell fields is outside the rect.
	/// Assumes that one of those cells is inside the rect.
	/// </summary>
	public readonly IntVector2 IdentifyOutsideCell(IntRect partRect)
	{
		if (!partRect.Contains(in Cell))
		{
			return Cell;
		}
		return OppositeCell;
	}

	/// <summary>
	/// Compares this DoorLocation to the specified DoorLocation.
	/// </summary>
	public readonly int CompareTo(DoorLocation other)
	{
		int ret = Cell.CompareTo(in other.Cell);
		if (ret == 0)
		{
			return Orientation.CompareTo(other.Orientation);
		}
		return ret;
	}

	/// <summary>
	/// Returns the result of rotating this DoorLocation the specified number of 90-degree rotations around the specified point.
	/// </summary>
	public readonly DoorLocation RotateAround(IntVector2 point, int rotations)
	{
		rotations = Mathx.Wrap(rotations, 0, 3);
		DoorOrientation orientation = Orientation;
		DoorLocation ret = default;
		if (orientation == DoorOrientation.Vertical)
		{
			switch (rotations)
			{
			case 1:
				ret.Cell = Cell.Rotate90Around(in point, rotations);
				ret.Orientation = DoorOrientation.Horizontal;
				break;
			case 2:
				ret.Cell = OppositeCell.Rotate90Around(in point, rotations);
				ret.Orientation = DoorOrientation.Vertical;
				break;
			case 3:
				ret.Cell = OppositeCell.Rotate90Around(in point, rotations);
				ret.Orientation = DoorOrientation.Horizontal;
				break;
			default:
				ret.Cell = Cell;
				ret.Orientation = DoorOrientation.Vertical;
				break;
			}
		}
		else
		{
			switch (rotations)
			{
			case 1:
				ret.Cell = OppositeCell.Rotate90Around(in point, rotations);
				ret.Orientation = DoorOrientation.Vertical;
				break;
			case 2:
				ret.Cell = OppositeCell.Rotate90Around(in point, rotations);
				ret.Orientation = DoorOrientation.Horizontal;
				break;
			case 3:
				ret.Cell = Cell.Rotate90Around(in point, rotations);
				ret.Orientation = DoorOrientation.Vertical;
				break;
			default:
				ret.Cell = Cell;
				ret.Orientation = DoorOrientation.Horizontal;
				break;
			}
		}
		return ret;
	}

	/// <summary>
	/// Returns the result of flipping this DoorLocation across the vertical centerline of the ship.
	/// </summary>
	/// <param name="shipBounds">The boundaries of the ship which will determine the vertical centerline.</param>
	public readonly DoorLocation FlipX(Range<int> shipBounds)
	{
		DoorLocation ret = this;
		if (ret.Orientation == DoorOrientation.Horizontal)
		{
			ret.Cell.X = shipBounds.Min + (shipBounds.Max - ret.Cell.X) - 1;
		}
		else
		{
			ret.Cell.X = shipBounds.Min + (shipBounds.Max - ret.Cell.X);
		}
		return ret;
	}

	/// <summary>
	/// Returns the result of flipping this DoorLocation across the horizontal centerline of the ship.
	/// </summary>
	/// <param name="shipBounds">The boundaries of the ship which will determine the horizontal centerline.</param>
	public readonly DoorLocation FlipY(Range<int> shipBounds)
	{
		DoorLocation ret = this;
		if (ret.Orientation == DoorOrientation.Vertical)
		{
			ret.Cell.Y = shipBounds.Min + (shipBounds.Max - ret.Cell.Y) - 1;
		}
		else
		{
			ret.Cell.Y = shipBounds.Min + (shipBounds.Max - ret.Cell.Y);
		}
		return ret;
	}

	/// <summary>
	/// Returns the result of flipping this DoorLocation across the diagonal NE/SW centerline of the ship.
	/// </summary>
	/// <param name="shipBounds">The boundaries of the ship which will determine the vertical centerline.</param>
	public readonly DoorLocation FlipNESW(Range<int> shipBounds)
	{
		DoorLocation ret = default;
		if (Orientation == DoorOrientation.Vertical)
		{
			ret.Cell.X = shipBounds.Min + (shipBounds.Max - Cell.Y) - 1;
			ret.Cell.Y = shipBounds.Min + (shipBounds.Max - Cell.X);
			ret.Orientation = DoorOrientation.Horizontal;
		}
		else
		{
			ret.Cell.X = shipBounds.Min + (shipBounds.Max - Cell.Y);
			ret.Cell.Y = shipBounds.Min + (shipBounds.Max - Cell.X) - 1;
			ret.Orientation = DoorOrientation.Vertical;
		}
		return ret;
	}

	/// <summary>
	/// Returns the result of flipping this DoorLocation across the diagonal NW/SE centerline of the ship.
	/// </summary>
	/// <param name="shipBounds">The boundaries of the ship which will determine the horizontal centerline.</param>
	public readonly DoorLocation FlipNWSE(Range<int> shipBounds)
	{
		DoorLocation ret = default;
		if (Orientation == DoorOrientation.Vertical)
		{
			ret.Cell.X = Cell.Y - shipBounds.Min - shipBounds.Max;
			ret.Cell.Y = shipBounds.Max + Cell.X + shipBounds.Min;
			ret.Orientation = DoorOrientation.Horizontal;
		}
		else
		{
			ret.Cell.X = Cell.Y - shipBounds.Min - shipBounds.Max;
			ret.Cell.Y = shipBounds.Max + Cell.X + shipBounds.Min;
			ret.Orientation = DoorOrientation.Vertical;
		}
		return ret;
	}

	/// <summary>
	/// Returns the DoorLocation between the specified part rect and adjacent cell.
	/// Assumes that the specified cell is adjacent to the specified rect.
	/// </summary>
	public static DoorLocation BetweenRectAndCell(IntRect rect, IntVector2 cell)
	{
		if (cell.X < rect.Left)
		{
			return new DoorLocation(new IntVector2(cell.X + 1, cell.Y), DoorOrientation.Vertical);
		}
		if (cell.X >= rect.Right)
		{
			return new DoorLocation(cell, DoorOrientation.Vertical);
		}
		if (cell.Y < rect.Top)
		{
			return new DoorLocation(new IntVector2(cell.X, cell.Y + 1), DoorOrientation.Horizontal);
		}
		if (cell.Y >= rect.Bottom)
		{
			return new DoorLocation(cell, DoorOrientation.Horizontal);
		}
		throw new Exception("Internal Error");
	}

	/// <summary>
	/// Offsets the specified DoorLocation by the specified vector.
	/// </summary>
	public static DoorLocation operator +(DoorLocation left, IntVector2 right)
	{
		return new DoorLocation(left.Cell + right, left.Orientation);
	}

	/// <summary>
	/// Offsets the specified DoorLocation by the specified vector.
	/// </summary>
	public static DoorLocation operator +(IntVector2 left, DoorLocation right)
	{
		return new DoorLocation(right.Cell + left, right.Orientation);
	}

	/// <summary>
	/// Offsets the specified DoorLocation against the specified vector.
	/// </summary>
	public static DoorLocation operator -(DoorLocation left, IntVector2 right)
	{
		return new DoorLocation(left.Cell - right, left.Orientation);
	}

	/// <summary>
	/// Offsets the specified DoorLocation against the specified vector.
	/// </summary>
	public static DoorLocation operator -(IntVector2 left, DoorLocation right)
	{
		return new DoorLocation(right.Cell - left, right.Orientation);
	}

	[CompilerGenerated]
	public readonly void Deconstruct(out IntVector2 Cell, out DoorOrientation Orientation)
	{
		Cell = this.Cell;
		Orientation = this.Orientation;
	}
}
