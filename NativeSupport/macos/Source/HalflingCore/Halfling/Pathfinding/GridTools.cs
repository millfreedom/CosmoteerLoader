using System;
using System.Collections.Generic;
using Halfling.Geometry;
using Halfling.Performance;

namespace Halfling.Pathfinding;

/// <summary>
/// Contains static methods for creating and modifying pathfinding grids.
/// </summary>
public static class GridTools
{
	/// <summary>
	/// Returns the distance between the specified grid points.
	/// </summary>
	public static float CalcGridDistanceBetween(IntVector2 p1, IntVector2 p2, bool diagonalsAllowed, float straightCost = 1f, float diagonalCost = 1.4142135f)
	{
		return CalcGridDistanceBetween(p1, new IntRect(in p2, in IntVector2.One), diagonalsAllowed, straightCost, diagonalCost);
	}

	/// <summary>
	/// Returns the distance between the specified grid points.
	/// </summary>
	public static float CalcGridDistanceBetween(IntVector2 p1, IntRect r, bool diagonalsAllowed, float straightCost = 1f, float diagonalCost = 1.4142135f)
	{
		int x = Mathx.Max(Mathx.Max(r.Left - p1.X, p1.X - r.Right + 1), 0);
		int y = Mathx.Max(Mathx.Max(r.Top - p1.Y, p1.Y - r.Bottom + 1), 0);
		int manhattanSteps = x + y;
		if (diagonalsAllowed)
		{
			int diagonalSteps = Mathx.Min(x, y);
			int straightSteps = manhattanSteps - 2 * diagonalSteps;
			return (float)straightSteps * straightCost + (float)diagonalSteps * diagonalCost;
		}
		return (float)manhattanSteps * straightCost;
	}

	/// <summary>
	/// Creates and returns a grid of adjacency flags from the specified passability grid.
	/// </summary>
	/// <param name="passability">A 2-dimensional grid of passability values. True means a cell is passable, false means it is impassible.</param>
	/// <param name="diagonalsAllowed">Whether movement between diagonal cells is allowed.</param>
	public static Fast2DArray<AdjacencyFlags> CreateAdjacencyGrid(Fast2DArray<bool> passability, bool diagonalsAllowed)
	{
		if (passability == null)
		{
			throw new ArgumentNullException("passability");
		}
		IntRect rect = new IntRect(0, 0, passability.Width, passability.Height);
		return CreateAdjacencyGrid(passability, diagonalsAllowed, rect);
	}

	/// <summary>
	/// Creates and returns a grid of adjacency flags from the specified passability grid.
	/// </summary>
	/// <param name="passability">A 2-dimensional grid of passability values. True means a cell is passable, false means it is impassible.</param>
	/// <param name="diagonalsAllowed">Whether movement between diagonal cells is allowed.</param>
	/// <param name="rect">The rectangle defining the sub-region from which the returned adjacency grid is created.</param>
	public static Fast2DArray<AdjacencyFlags> CreateAdjacencyGrid(Fast2DArray<bool> passability, bool diagonalsAllowed, IntRect rect)
	{
		if (passability == null)
		{
			throw new ArgumentNullException("passability");
		}
		if (rect.Left < 0 || rect.Top < 0 || rect.Right > passability.Width || rect.Bottom > passability.Height)
		{
			throw new ArgumentException("Specified sub-region rectangle is out of bounds of the specified passability grid.", "rect");
		}
		Fast2DArray<AdjacencyFlags> adjacency = new Fast2DArray<AdjacencyFlags>(rect.Width, rect.Height);
		for (int y = rect.Top; y < rect.Bottom; y++)
		{
			for (int x = rect.Left; x < rect.Right; x++)
			{
				if (IsValidNode(passability, new IntVector2(x, y), rect))
				{
					AdjacencyFlags flags = ~(AdjacencyFlags.TopLeft | AdjacencyFlags.Top | AdjacencyFlags.TopRight | AdjacencyFlags.Left | AdjacencyFlags.Right | AdjacencyFlags.BottomLeft | AdjacencyFlags.Bottom | AdjacencyFlags.BottomRight);
					flags = (AdjacencyFlags)((uint)flags | (uint)(IsValidNode(passability, new IntVector2(x, y - 1), rect) ? 2 : 0));
					flags = (AdjacencyFlags)((uint)flags | (uint)(IsValidNode(passability, new IntVector2(x - 1, y), rect) ? 8 : 0));
					flags = (AdjacencyFlags)((uint)flags | (uint)(IsValidNode(passability, new IntVector2(x + 1, y), rect) ? 16 : 0));
					flags = (AdjacencyFlags)((uint)flags | (uint)(IsValidNode(passability, new IntVector2(x, y + 1), rect) ? 64 : 0));
					if (diagonalsAllowed)
					{
						flags = (AdjacencyFlags)((uint)flags | (uint)(IsValidNode(passability, new IntVector2(x - 1, y - 1), rect) ? 1 : 0));
						flags = (AdjacencyFlags)((uint)flags | (uint)(IsValidNode(passability, new IntVector2(x + 1, y - 1), rect) ? 4 : 0));
						flags = (AdjacencyFlags)((uint)flags | (uint)(IsValidNode(passability, new IntVector2(x - 1, y + 1), rect) ? 32 : 0));
						flags = (AdjacencyFlags)((uint)flags | (uint)(IsValidNode(passability, new IntVector2(x + 1, y + 1), rect) ? 128 : 0));
					}
					adjacency[x - rect.X, y - rect.Y] = flags;
				}
			}
		}
		return adjacency;
	}

	/// <summary>
	/// Creates and returns a grid of flood groups from the specified adjacency grid.
	/// </summary>
	/// <param name="adjacency">A 2-dimensional grid of adjacency values created from a passability grid using GridTools.CreateAdjacencyGrid().</param>
	/// <param name="diagonalsAllowed">Whether movement between diagonal cells is allowed.</param>
	public static Fast2DArray<ushort> CreateFloodGrid(Fast2DArray<AdjacencyFlags> adjacency, bool diagonalsAllowed)
	{
		if (adjacency == null)
		{
			throw new ArgumentNullException("adjacency");
		}
		IntRect rect = new IntRect(0, 0, adjacency.Width, adjacency.Height);
		return CreateFloodGrid(adjacency, diagonalsAllowed, rect);
	}

	/// <summary>
	/// Creates and returns a grid of flood groups from the specified adjacency grid.
	/// </summary>
	/// <param name="adjacency">A 2-dimensional grid of adjacency values created from a passability grid using GridTools.CreateAdjacencyGrid().</param>
	/// <param name="diagonalsAllowed">Whether movement between diagonal cells is allowed.</param>
	/// <param name="rect">The rectangle defining the sub-region from which the returned flood grid is created.</param>
	public static Fast2DArray<ushort> CreateFloodGrid(Fast2DArray<AdjacencyFlags> adjacency, bool diagonalsAllowed, IntRect rect)
	{
		if (adjacency == null)
		{
			throw new ArgumentNullException("adjacency");
		}
		if (rect.Left < 0 || rect.Top < 0 || rect.Right > adjacency.Width || rect.Bottom > adjacency.Height)
		{
			throw new ArgumentException("Specified sub-region rectangle is out of bounds of the specified adjacency grid.", "rect");
		}
		Fast2DArray<ushort> floodGrid = new Fast2DArray<ushort>(rect.Width, rect.Height);
		ushort groupNum = 1;
		Queue<IntVector2> waiting = new Queue<IntVector2>();
		for (int y = rect.Top; y < rect.Bottom; y++)
		{
			for (int x = rect.Left; x < rect.Right; x++)
			{
				waiting.Enqueue(new IntVector2(x, y));
				while (waiting.Count > 0)
				{
					IntVector2 point = waiting.Dequeue();
					AdjacencyFlags flags = adjacency[point.X, point.Y];
					if (!rect.Contains(in point) || floodGrid[point.X - rect.Left, point.Y - rect.Top] != 0 || flags == 0)
					{
						continue;
					}
					floodGrid[point.X - rect.Left, point.Y - rect.Top] = groupNum;
					if ((flags & AdjacencyFlags.Top) != 0)
					{
						waiting.Enqueue(new IntVector2(point.X, point.Y - 1));
					}
					if ((flags & AdjacencyFlags.Left) != 0)
					{
						waiting.Enqueue(new IntVector2(point.X - 1, point.Y));
					}
					if ((flags & AdjacencyFlags.Right) != 0)
					{
						waiting.Enqueue(new IntVector2(point.X + 1, point.Y));
					}
					if ((flags & AdjacencyFlags.Bottom) != 0)
					{
						waiting.Enqueue(new IntVector2(point.X, point.Y + 1));
					}
					if (diagonalsAllowed)
					{
						if ((flags & AdjacencyFlags.TopLeft) != 0)
						{
							waiting.Enqueue(new IntVector2(point.X - 1, point.Y - 1));
						}
						if ((flags & AdjacencyFlags.TopRight) != 0)
						{
							waiting.Enqueue(new IntVector2(point.X + 1, point.Y - 1));
						}
						if ((flags & AdjacencyFlags.BottomLeft) != 0)
						{
							waiting.Enqueue(new IntVector2(point.X - 1, point.Y + 1));
						}
						if ((flags & AdjacencyFlags.BottomRight) != 0)
						{
							waiting.Enqueue(new IntVector2(point.X + 1, point.Y + 1));
						}
					}
				}
				groupNum++;
			}
		}
		return floodGrid;
	}

	/// <summary>
	/// Creates and returns a grid of flood groups from the specified cost grid.
	/// </summary>
	/// <param name="costs">
	/// A 3-dimensional d,x,y array containing the cost to move from node x,y in direction d.
	/// A value of +Infinity indicates that movement is impossible.
	/// The third dimension should have 8 values if diagonals are allowed or 4 if not.
	/// The order of directions is up, left, right, down, up-left, up-right, down-left, down-right.
	/// </param>
	public static Fast2DArray<ushort> CreateFloodGrid(Fast3DArray<float> costs)
	{
		if (costs == null)
		{
			throw new ArgumentNullException("costs");
		}
		IntRect rect = new IntRect(0, 0, costs.Height, costs.Depth);
		return CreateFloodGrid(costs, rect);
	}

	/// <summary>
	/// Creates and returns a grid of flood groups from the specified cost grid.
	/// </summary>
	/// <param name="costs">
	/// A 3-dimensional d,x,y array containing the cost to move from node x,y in direction d.
	/// A value of +Infinity indicates that movement is impossible.
	/// The third dimension should have 8 values if diagonals are allowed or 4 if not.
	/// The order of directions is up, left, right, down, up-left, up-right, down-left, down-right.
	/// </param>
	/// <param name="rect">The rectangle defining the sub-region from which the returned flood grid is created.</param>
	public static Fast2DArray<ushort> CreateFloodGrid(Fast3DArray<float> costs, IntRect rect)
	{
		if (costs == null)
		{
			throw new ArgumentNullException("costs");
		}
		if (costs.Width != 4 && costs.Width != 8)
		{
			throw new ArgumentException("The first dimension of the specified costs array must have a length of either 4 or 8 depending on whether diagonals are allowed.", "costs");
		}
		if (rect.Left < 0 || rect.Top < 0 || rect.Right > costs.Height || rect.Bottom > costs.Depth)
		{
			throw new ArgumentException("Specified sub-region rectangle is out of bounds of the specified adjacency grid.", "rect");
		}
		Fast2DArray<ushort> floodGrid = new Fast2DArray<ushort>(rect.Width, rect.Height);
		ushort groupNum = 1;
		Queue<IntVector2> waiting = new Queue<IntVector2>();
		for (int y = rect.Top; y < rect.Bottom; y++)
		{
			for (int x = rect.Left; x < rect.Right; x++)
			{
				waiting.Enqueue(new IntVector2(x, y));
				while (waiting.Count > 0)
				{
					IntVector2 point = waiting.Dequeue();
					if (!rect.Contains(in point) || floodGrid[point.X - rect.Left, point.Y - rect.Top] != 0 || !IsAnyCostSet(costs, point.X, point.Y, costs.Width))
					{
						continue;
					}
					floodGrid[point.X - rect.Left, point.Y - rect.Top] = groupNum;
					if (!float.IsPositiveInfinity(costs[0, point.X, point.Y]))
					{
						waiting.Enqueue(new IntVector2(point.X, point.Y - 1));
					}
					if (!float.IsPositiveInfinity(costs[1, point.X, point.Y]))
					{
						waiting.Enqueue(new IntVector2(point.X - 1, point.Y));
					}
					if (!float.IsPositiveInfinity(costs[2, point.X, point.Y]))
					{
						waiting.Enqueue(new IntVector2(point.X + 1, point.Y));
					}
					if (!float.IsPositiveInfinity(costs[3, point.X, point.Y]))
					{
						waiting.Enqueue(new IntVector2(point.X, point.Y + 1));
					}
					if (costs.Width == 8)
					{
						if (!float.IsPositiveInfinity(costs[4, point.X, point.Y]))
						{
							waiting.Enqueue(new IntVector2(point.X - 1, point.Y - 1));
						}
						if (!float.IsPositiveInfinity(costs[5, point.X, point.Y]))
						{
							waiting.Enqueue(new IntVector2(point.X + 1, point.Y - 1));
						}
						if (!float.IsPositiveInfinity(costs[6, point.X, point.Y]))
						{
							waiting.Enqueue(new IntVector2(point.X - 1, point.Y + 1));
						}
						if (!float.IsPositiveInfinity(costs[7, point.X, point.Y]))
						{
							waiting.Enqueue(new IntVector2(point.X + 1, point.Y + 1));
						}
					}
				}
				groupNum++;
			}
		}
		return floodGrid;
	}

	/// <summary>
	/// Returns a subset of the specified adjacency grid.
	/// </summary>
	public static Fast2DArray<AdjacencyFlags> CopyAdjacency(Fast2DArray<AdjacencyFlags> adjacency, IntRect rect)
	{
		if (adjacency == null)
		{
			throw new ArgumentNullException("adjacency");
		}
		if (rect.Left < 0 || rect.Top < 0 || rect.Right > adjacency.Width || rect.Bottom > adjacency.Height)
		{
			throw new ArgumentException("Specified sub-region rectangle is out of bounds of the specified adjacency grid.", "rect");
		}
		Fast2DArray<AdjacencyFlags> ret = new Fast2DArray<AdjacencyFlags>(rect.Width, rect.Height);
		for (int x = rect.Left; x < rect.Right; x++)
		{
			for (int y = rect.Top; y < rect.Bottom; y++)
			{
				AdjacencyFlags flags = adjacency[x, y];
				if (x == rect.Left)
				{
					flags &= ~(AdjacencyFlags.TopLeft | AdjacencyFlags.Left | AdjacencyFlags.BottomLeft);
				}
				if (x == rect.Right - 1)
				{
					flags &= ~(AdjacencyFlags.TopRight | AdjacencyFlags.Right | AdjacencyFlags.BottomRight);
				}
				if (y == rect.Top)
				{
					flags &= ~(AdjacencyFlags.TopLeft | AdjacencyFlags.Top | AdjacencyFlags.TopRight);
				}
				if (y == rect.Bottom - 1)
				{
					flags &= ~(AdjacencyFlags.BottomLeft | AdjacencyFlags.Bottom | AdjacencyFlags.BottomRight);
				}
				ret[x - rect.Left, y - rect.Top] = flags;
			}
		}
		return ret;
	}

	/// <summary>
	/// Returns a subset of the specified costs grid.
	/// The first dimension of the costs grid must have a length of either 4 or 8 depending on whether diagonals are allowed.
	/// </summary>
	public static Fast3DArray<float> CopyCosts(Fast3DArray<float> costs, IntRect rect)
	{
		if (costs == null)
		{
			throw new ArgumentNullException("costs");
		}
		if (costs.Width != 4 && costs.Width != 8)
		{
			throw new ArgumentException("The first dimension of the specified costs array must have a length of either 4 or 8 depending on whether diagonals are allowed.", "costs");
		}
		if (rect.Left < 0 || rect.Top < 0 || rect.Right > costs.Height || rect.Bottom > costs.Depth)
		{
			throw new ArgumentException("Specified sub-region rectangle is out of bounds of the specified costs grid.", "rect");
		}
		Fast3DArray<float> ret = new Fast3DArray<float>(costs.Depth, rect.Width, rect.Height);
		float[] temp = new float[costs.Width];
		for (int y = rect.Top; y < rect.Bottom; y++)
		{
			for (int x = rect.Left; x < rect.Right; x++)
			{
				for (int i = 0; i < costs.Width; i++)
				{
					temp[i] = costs[i, x, y];
				}
				if (x == rect.Left)
				{
					temp[1] = float.PositiveInfinity;
					if (costs.Width == 8)
					{
						temp[4] = float.PositiveInfinity;
						temp[6] = float.PositiveInfinity;
					}
				}
				if (x == rect.Right - 1)
				{
					temp[2] = float.PositiveInfinity;
					if (costs.Width == 8)
					{
						temp[5] = float.PositiveInfinity;
						temp[7] = float.PositiveInfinity;
					}
				}
				if (y == rect.Top)
				{
					temp[0] = float.PositiveInfinity;
					if (costs.Width == 8)
					{
						temp[4] = float.PositiveInfinity;
						temp[5] = float.PositiveInfinity;
					}
				}
				if (y == rect.Bottom - 1)
				{
					temp[3] = float.PositiveInfinity;
					if (costs.Width == 8)
					{
						temp[6] = float.PositiveInfinity;
						temp[7] = float.PositiveInfinity;
					}
				}
				for (int j = 0; j < costs.Width; j++)
				{
					ret[j, x - rect.Left, y - rect.Top] = temp[j];
				}
			}
		}
		return ret;
	}

	/// <summary>
	/// Initializes the specified costs array to the specified initial value.
	/// </summary>
	public static void InitializeCosts(Fast3DArray<float> costs, float costValue = float.PositiveInfinity)
	{
		if (costs == null)
		{
			throw new ArgumentNullException("costs");
		}
		for (int i = 0; i < costs.InternalArray.Length; i++)
		{
			costs.InternalArray[i] = costValue;
		}
	}

	/// <summary>
	/// Returns whether the specified node is a valid node. (i.e., it's moveable.)
	/// </summary>
	private static bool IsValidNode(Fast2DArray<bool> grid, IntVector2 node, IntRect rect)
	{
		if (node.X < rect.Left || node.X >= rect.Right || node.Y < rect.Top || node.Y >= rect.Bottom)
		{
			return false;
		}
		return grid[node.X, node.Y];
	}

	/// <summary>
	/// Returns whether any directional cost for the specified grid cell is not zero.
	/// </summary>
	private static bool IsAnyCostSet(Fast3DArray<float> costs, int x, int y, int firstLength)
	{
		for (int i = 0; i < firstLength; i++)
		{
			if (!float.IsPositiveInfinity(costs[i, x, y]))
			{
				return true;
			}
		}
		return false;
	}
}
