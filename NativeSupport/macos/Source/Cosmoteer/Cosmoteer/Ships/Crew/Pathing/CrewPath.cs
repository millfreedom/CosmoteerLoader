using System;
using System.Collections;
using System.Collections.Generic;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Crew.Pathing;

/// <summary>
/// Stores a path to take a crew to its destination.
/// </summary>
internal class CrewPath : PathManager.ICrewPathMembers, IEnumerator<Vector2>, IEnumerator, IDisposable
{
	private readonly List<IntVector2> _gridPath = new List<IntVector2>();

	private Vector2? _finalPoint;

	private int _nextIndex;

	/// <summary>
	/// Gets or sets the crew for which this path was generated.
	/// </summary>
	public ShipCrew? Crew { get; set; }

	/// <summary>
	/// Returns the current next location to which the crew should travel.
	/// </summary>
	object IEnumerator.Current => Current;

	/// <summary>
	/// Returns the current next location to which the crew should travel.
	/// </summary>
	public Vector2 Current { get; private set; }

	/// <summary>
	/// Gets the total length of the path.
	/// </summary>
	public float TotalLength { get; private set; }

	/// <summary>
	/// Gets the remaining length of the path.
	/// </summary>
	public float RemainingLength { get; private set; }

	/// <summary>
	/// Initializes object pooling.
	/// </summary>
	static CrewPath()
	{
		ObjectPool<CrewPath>.Allocator = () => new CrewPath();
	}

	/// <summary>
	/// Private constructor to enforce recycle pattern.
	/// </summary>
	private CrewPath()
	{
	}

	/// <summary>
	/// Returns an existing recycled CrewPath, or creates a new one if there are none available.
	/// </summary>
	public static CrewPath Alloc()
	{
		return ObjectPool<CrewPath>.Alloc();
	}

	/// <summary>
	/// Does nothing.
	/// </summary>
	void IDisposable.Dispose()
	{
	}

	/// <summary>
	/// Advances this enumerator to the next crew travel location.
	/// </summary>
	public bool MoveNext()
	{
		int index = _nextIndex++;
		if (index < _gridPath.Count)
		{
			Current = (Vector2)_gridPath[index] + Vector2.Half;
			if (index > 0)
			{
				RemainingLength--;
			}
			return true;
		}
		if (index == _gridPath.Count)
		{
			Vector2? finalPoint = _finalPoint;
			if (finalPoint.HasValue)
			{
				Vector2 finalPoint2 = finalPoint.GetValueOrDefault();
				Current = finalPoint2;
				if (index > 0)
				{
					RemainingLength--;
				}
				return true;
			}
		}
		RemainingLength = 0f;
		return false;
	}

	/// <summary>
	/// Resets this enumerator back to the beginning of the path.
	/// </summary>
	public void Reset()
	{
		Current = default;
		RemainingLength = TotalLength;
		_nextIndex = 0;
	}

	/// <summary>
	/// Fills the specified collection with any remaining path points.
	/// </summary>
	public void GetRemainingPath(ICollection<Vector2> path)
	{
		int curIndex = _nextIndex - 1;
		for (int i = Mathx.Max(curIndex, 0); i < _gridPath.Count; i++)
		{
			path.Add((Vector2)_gridPath[i] + Vector2.Half);
		}
		if (curIndex <= _gridPath.Count)
		{
			Vector2? finalPoint = _finalPoint;
			if (finalPoint.HasValue)
			{
				Vector2 finalPoint2 = finalPoint.GetValueOrDefault();
				path.Add(finalPoint2);
			}
		}
	}

	/// <summary>
	/// Returns the list into which the grid path should be stored.
	/// </summary>
	List<IntVector2> PathManager.ICrewPathMembers.GetGridPathList()
	{
		return _gridPath;
	}

	/// <summary>
	/// Sets the length of the path.
	/// </summary>
	void PathManager.ICrewPathMembers.SetLength(float length)
	{
		TotalLength = length;
		RemainingLength = length;
	}

	/// <summary>
	/// Sets the final non-grid-aligned point to which the crew should travel when done traversing the grid path.
	/// </summary>
	void PathManager.ICrewPathMembers.SetFinalPoint(Vector2? finalPoint)
	{
		_finalPoint = finalPoint;
		if (finalPoint.HasValue)
		{
			Vector2 point = finalPoint.GetValueOrDefault();
			float totalLength = TotalLength;
			List<IntVector2> gridPath = _gridPath;
			TotalLength = totalLength + point.DistanceTo((Vector2)gridPath[gridPath.Count - 1]);
			RemainingLength = TotalLength;
		}
	}

	/// <summary>
	/// Should be called ONLY BY THE PATH MANAGER when this CrewPath is released.
	/// </summary>
	void PathManager.ICrewPathMembers.OnReleased()
	{
		_gridPath.Clear();
		_finalPoint = null;
		_nextIndex = 0;
		Crew = null;
		TotalLength = 0f;
		ObjectPool<CrewPath>.Recycle(this);
	}
}
