using System.Collections.Generic;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Statuses.Subhandlers;

internal class StatusBoundsTracker
{
	/// <summary>
	/// By horizontal ship coordinate, stores the number of tracked rects whose borders include the respective column. 
	/// </summary>
	private readonly Dictionary<int, int> _xOccupancies = new Dictionary<int, int>();

	/// <summary>
	/// By vertical ship coordinate, stores the number of tracked rects whose borders include the respective row.
	/// </summary>
	private readonly Dictionary<int, int> _yOccupancies = new Dictionary<int, int>();

	private int _trackedCount;

	public Ship Ship { get; }

	public IntRect Bounds { get; private set; }

	public StatusBoundsTracker(Ship ship)
	{
		Ship = ship;
	}

	public void Track(IntRect rect)
	{
		IncrementOccupancy(_xOccupancies, rect.Left);
		IncrementOccupancy(_xOccupancies, rect.Right);
		IncrementOccupancy(_yOccupancies, rect.Top);
		IncrementOccupancy(_yOccupancies, rect.Bottom);
		if (!Bounds.Contains(in rect))
		{
			Bounds = ((_trackedCount > 0) ? IntRect.BoundRects(Bounds, in rect) : rect);
		}
		_trackedCount++;
	}

	public void Untrack(IntRect rect)
	{
		int leftOccupancy = DecrementOccupancy(_xOccupancies, rect.Left);
		int rightOccupancy = DecrementOccupancy(_xOccupancies, rect.Right);
		int topOccupancy = DecrementOccupancy(_yOccupancies, rect.Top);
		int bottomOccupancy = DecrementOccupancy(_yOccupancies, rect.Bottom);
		if (--_trackedCount == 0)
		{
			Bounds = IntRect.Zero;
		}
		else if ((Bounds.Left == rect.Left || Bounds.Right == rect.Right || Bounds.Top == rect.Top || Bounds.Bottom == rect.Bottom) && (leftOccupancy <= 0 || rightOccupancy <= 0 || topOccupancy <= 0 || bottomOccupancy <= 0))
		{
			IntRect newBounds = Bounds;
			if (leftOccupancy == 0 && Bounds.Left == rect.Left)
			{
				newBounds.Left = FindNextOccupied(_xOccupancies, rect.Left);
			}
			if (rightOccupancy == 0 && Bounds.Right == rect.Right)
			{
				newBounds.Right = FindLastOccupied(_xOccupancies, rect.Right);
			}
			if (topOccupancy == 0 && Bounds.Top == rect.Top)
			{
				newBounds.Top = FindNextOccupied(_yOccupancies, rect.Top);
			}
			if (bottomOccupancy == 0 && Bounds.Bottom == rect.Bottom)
			{
				newBounds.Bottom = FindLastOccupied(_yOccupancies, rect.Bottom);
			}
			Bounds = newBounds;
		}
	}

	public void Clear()
	{
		_trackedCount = 0;
		_xOccupancies.Clear();
		_yOccupancies.Clear();
		Bounds = IntRect.Zero;
	}

	/// <summary>
	/// Finds the next occupied coordinate from a <paramref name="startCoordinate" />.
	/// The <paramref name="startCoordinate" /> should always be less than the largest bound coordinate on the same axis.
	/// </summary>
	private int FindNextOccupied(Dictionary<int, int> occupancy, int startCoordinate)
	{
		int i;
		int value;
		for (i = startCoordinate; !occupancy.TryGetValue(i, out value) || value <= 0; i++)
		{
		}
		return i;
	}

	/// <summary>
	/// Finds the last occupied coordinate from a <paramref name="startCoordinate" />.
	/// The <paramref name="startCoordinate" /> should always be greater than the smallest bound coordinate on the same axis.
	/// </summary>
	private int FindLastOccupied(Dictionary<int, int> occupancy, int startCoordinate)
	{
		int i = startCoordinate;
		int value;
		while (!occupancy.TryGetValue(i, out value) || value <= 0)
		{
			i--;
		}
		return i;
	}

	private static void IncrementOccupancy(Dictionary<int, int> occupancy, int coordinate)
	{
		occupancy.TryGetValue(coordinate, out var value);
		occupancy[coordinate] = value + 1;
	}

	private static int DecrementOccupancy(Dictionary<int, int> occupancy, int coordinate)
	{
		return --occupancy[coordinate];
	}
}
