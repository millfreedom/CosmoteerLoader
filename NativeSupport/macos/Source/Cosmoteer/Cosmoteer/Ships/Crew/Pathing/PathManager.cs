using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using Cosmoteer.Crew;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Geometry;
using Halfling.Logging;
using Halfling.Pathfinding;
using Halfling.Performance;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Crew.Pathing;

/// <summary>
/// Searches and manages all of the crew travel paths.
/// </summary>
internal class PathManager : SimpleShipComponent, IDisposable
{
	/// <summary>
	/// Contains methods of CrewPath that should only be called by PathManager.
	/// </summary>
	public interface ICrewPathMembers
	{
		/// <summary>
		/// Returns the list into which the grid path should be stored.
		/// </summary>
		List<IntVector2> GetGridPathList();

		/// <summary>
		/// Sets the length of the path.
		/// </summary>
		void SetLength(float length);

		/// <summary>
		/// Sets the final non-grid-aligned point to which the crew should travel when done traversing the grid path.
		/// This will also update the length of the path.
		/// </summary>
		void SetFinalPoint(Vector2? finalPoint);

		/// <summary>
		/// Should be called ONLY BY THE PATH MANAGER when this CrewPath is released.
		/// </summary>
		void OnReleased();
	}

	private const int EXTEND_EDGE_BY = 5;

	private readonly Dictionary<IntVector2, TempList<CrewPath>> _pathsByCell = new Dictionary<IntVector2, TempList<CrewPath>>();

	private ThreadLocal<AStarGridPathfinder>? _pathfinders;

	private IntRect _bounds;

	private Fast3DArray<float>? _baseCosts;

	private Fast3DArray<float>? _baseCostsWithTraffic;

	private Fast3DArray<float>? _trafficCosts;

	private Fast3DArray<float>? _traffic;

	/// <summary>
	/// Returns the pathfinding rules.
	/// </summary>
	public CrewRules Rules => GameApp.Rules.Crew;

	/// <summary>
	/// Gets whether the last Search* call on this thread reached the maximum number of iterations allowed before finding the end cell
	/// or exhausting the map.
	/// </summary>
	public bool DidReachMaxIterations
	{
		get
		{
			if (_pathfinders != null)
			{
				return _pathfinders.Value.DidReachMaxIterations;
			}
			return true;
		}
	}

	/// <summary>
	/// Creates the path manager component.
	/// </summary>
	public PathManager(Ship ship)
		: base(ship)
	{
		ship.Parts.PartAdded += OnPartAdded;
		ship.Parts.PartRemoving += OnPartRemoving;
		ship.Doors.DoorAdded += OnDoorModified;
		ship.Doors.DoorRemoved += OnDoorModified;
	}

	/// <summary>
	/// Releases the unmanaged resources allocated by this PathManager.
	/// </summary>
	public void Dispose()
	{
		_pathfinders?.Dispose();
	}

	/// <summary>
	/// Returns the path from the specified starting cell to the specified ending cell.
	/// The returned path will be registered and managed by this path manager, and it should
	/// be released when no longer in use. It will be released automatically if the path
	/// becomes invalid.
	/// </summary>
	/// <param name="useTraffic">If true, crew traffic congestion will be taken into consideration when calculating the best path.</param>
	/// <returns>Null if a path could not be found.</returns>
	public CrewPath? FindPath(IntVector2 start, IntVector2 end, bool useTraffic)
	{
		IntRect startRect = new IntRect(start.X, start.Y, 1, 1);
		IntRect endRect = new IntRect(end.X, end.Y, 1, 1);
		return FindPath(startRect, endRect, useTraffic);
	}

	/// <summary>
	/// Returns the path from the specified starting cell to the specified ending Destination.
	/// The returned path will be registered and managed by this path manager, and it should
	/// be released when no longer in use. It will be released automatically if the path
	/// becomes invalid.
	/// </summary>
	/// <param name="useTraffic">If true, crew traffic congestion will be taken into consideration when calculating the best path.</param>
	/// <returns>Null if a path could not be found.</returns>
	public CrewPath? FindPath(IntVector2 start, Destination end, bool useTraffic)
	{
		Vector2? specificPoint = end.SpecificPoint;
		CrewPath path;
		if (specificPoint.HasValue)
		{
			Vector2 finalPoint = specificPoint.GetValueOrDefault();
			IntVector2 cell = Cosmoteer.Ships.Ship.GetCellFromShipLoc(finalPoint);
			path = ((!end.Part.Rules.ForceManhattanPathInPart) ? FindPath(start, end.Part.PhysicalRect, useTraffic) : FindPath(start, cell, useTraffic));
		}
		else
		{
			path = FindPath(start, end.Part.PhysicalRect, useTraffic);
		}
		((ICrewPathMembers)path)?.SetFinalPoint(end.SpecificPoint);
		return path;
	}

	/// <summary>
	/// Returns the path from the specified starting zone to the specified ending cell.
	/// The returned path will be registered and managed by this path manager, and it should
	/// be released when no longer in use. It will be released automatically if the path
	/// becomes invalid.
	/// </summary>
	/// <param name="useTraffic">If true, crew traffic congestion will be taken into consideration when calculating the best path.</param>
	/// <returns>Null if a path could not be found.</returns>
	public CrewPath? FindPath(IntRect start, IntVector2 end, bool useTraffic)
	{
		IntRect endRect = new IntRect(end.X, end.Y, 1, 1);
		return FindPath(start, endRect, useTraffic);
	}

	/// <summary>
	/// Returns the path from the specified starting cell to the specified ending zone.
	/// The returned path will be registered and managed by this path manager, and it should
	/// be released when no longer in use. It will be released automatically if the path
	/// becomes invalid.
	/// </summary>
	/// <returns>Null if a path could not be found.</returns>
	public CrewPath? FindPath(IntVector2 start, IntRect end, bool useTraffic)
	{
		IntRect startRect = new IntRect(start.X, start.Y, 1, 1);
		return FindPath(startRect, end, useTraffic);
	}

	/// <summary>
	/// Returns the path from the specified starting zone to the specified ending zone.
	/// The returned path will be registered and managed by this path manager, and it should
	/// be released when no longer in use. It will be released automatically if the path
	/// becomes invalid.
	/// </summary>
	/// <param name="useTraffic">If true, crew traffic congestion will be taken into consideration when calculating the best path.</param>
	/// <returns>Null if a path could not be found.</returns>
	public CrewPath? FindPath(IntRect start, IntRect end, bool useTraffic)
	{
		if (_pathfinders == null)
		{
			return null;
		}
		Part startPart = Ship.Parts[start.Location, PartRectType.Physical];
		Part endPart = Ship.Parts[end.Location, PartRectType.Physical];
		if (startPart == null || endPart == null)
		{
			return null;
		}
		if (start.Size == IntVector2.One)
		{
			if (end.Size == IntVector2.One)
			{
				if (!startPart.HasPathTo(start.Location, endPart, end.Location))
				{
					return null;
				}
			}
			else if (!startPart.HasPathTo(start.Location, endPart))
			{
				return null;
			}
		}
		else if (end.Size == IntVector2.One)
		{
			if (!startPart.HasPathTo(endPart, end.Location))
			{
				return null;
			}
		}
		else if (!startPart.HasPathTo(endPart))
		{
			return null;
		}
		AStarGridPathfinder pathfinder = _pathfinders.Value;
		pathfinder.Reset(useTraffic ? _trafficCosts : _baseCosts);
		CrewPath path = CrewPath.Alloc();
		float length = pathfinder.FindShortestPath(start, end, ((ICrewPathMembers)path).GetGridPathList());
		if (float.IsPositiveInfinity(length))
		{
			Logger.Log($"Starting part: {startPart}");
			Logger.Log($"Starting rect: {start}");
			Logger.Log($"Ending part: {endPart}");
			Logger.Log($"Ending rect: {end}");
			throw new InvalidOperationException("Pathfind operation failed!");
		}
		((ICrewPathMembers)path).SetLength(length);
		return path;
	}

	/// <summary>
	/// Registers the specified path as being associated with the specified crew, adding the appropriate traffic along the path.
	/// </summary>
	public void RegisterPath(CrewPath path)
	{
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		List<IntVector2> pathList = ((ICrewPathMembers)path).GetGridPathList();
		int count = pathList.Count;
		for (int i = 0; i < count; i++)
		{
			IntVector2 cell = pathList[i];
			if (!_pathsByCell.TryGetValue(cell, out TempList<CrewPath> paths))
			{
				_pathsByCell.Add(cell, paths = TempList<CrewPath>.Alloc());
			}
			paths.Add(path);
		}
		AddPathTraffic(path, Rules.TotalPathTrafficIncrease);
	}

	/// <summary>
	/// Releases the specified path such that it is no longer managed by this path manager.
	/// </summary>
	public void ReleasePath(CrewPath path, bool releaseLists)
	{
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		AddPathTraffic(path, 0f - Rules.TotalPathTrafficIncrease);
		List<IntVector2> pathList = ((ICrewPathMembers)path).GetGridPathList();
		int count = pathList.Count;
		for (int i = 0; i < count; i++)
		{
			IntVector2 cell = pathList[i];
			TempList<CrewPath> paths = _pathsByCell[cell];
			bool removed = paths.Remove(path);
			if (releaseLists && paths.Count == 0)
			{
				_pathsByCell.Remove(cell);
				paths.Dispose();
			}
		}
		((ICrewPathMembers)path).OnReleased();
	}

	/// <summary>
	/// Returns all crew starting with those closest to searchOrigin.
	/// </summary>
	/// <param name="useTraffic">If true, crew traffic congestion will be taken into consideration when calculating the best path.</param>
	public IEnumerable<(ShipCrew crew, float Dist)> SearchCrewFrom(IntRect searchOrigin, bool useTraffic, int maxSearchIterations = int.MaxValue)
	{
		if (_pathfinders == null)
		{
			yield break;
		}
		AStarGridPathfinder pathfinder = _pathfinders.Value;
		pathfinder.Reset(useTraffic ? _trafficCosts : _baseCosts);
		foreach (var cellDistPair in pathfinder.FindAllShortestPaths(searchOrigin, null, maxSearchIterations, reverse: true))
		{
			IReadOnlyList<ShipCrew> crewList = Ship.Crew.GetCrewAt(cellDistPair.End);
			int count = crewList.Count;
			for (int i = 0; i < count; i++)
			{
				yield return (crew: crewList[i], Dist: cellDistPair.Distance);
			}
		}
	}

	/// <summary>
	/// Returns all tile cells starting with those closest to searchOrigin.
	/// </summary>
	/// <param name="useTraffic">If true, crew traffic congestion will be taken into consideration when calculating the best path.</param>
	public IEnumerable<(IntVector2 Cell, float Dist)> SearchCellsFrom(IntRect searchOrigin, bool useTraffic, int maxSearchIterations = int.MaxValue)
	{
		if (_pathfinders == null)
		{
			return Enumerable.Empty<(IntVector2, float)>();
		}
		AStarGridPathfinder pathfinder = _pathfinders.Value;
		pathfinder.Reset(useTraffic ? _trafficCosts : _baseCosts);
		return pathfinder.FindAllShortestPaths(searchOrigin, null, maxSearchIterations, reverse: true);
	}

	/// <summary>
	/// Returns all tile cells starting with those closest to searchOrigin.
	/// </summary>
	/// <param name="useTraffic">If true, crew traffic congestion will be taken into consideration when calculating the best path.</param>
	public IEnumerable<(IntVector2 Cell, float Dist)> SearchCellsFrom(IntVector2 searchOrigin, bool useTraffic, int maxSearchIterations = int.MaxValue)
	{
		return SearchCellsFrom(new IntRect(in searchOrigin, in IntVector2.One), useTraffic, maxSearchIterations);
	}

	/// <summary>
	/// Returns all parts starting with those closest to searchOrigin.
	/// </summary>
	/// <param name="useTraffic">If true, crew traffic congestion will be taken into consideration when calculating the best path.</param>
	public IEnumerable<(Part Part, float Dist, IntVector2 ClosestCell)> SearchPartsFrom(IntRect searchOrigin, bool useTraffic, int maxSearchIterations = int.MaxValue)
	{
		if (_pathfinders == null)
		{
			yield break;
		}
		using TempHashSet<Part> foundParts = TempHashSet<Part>.Alloc();
		AStarGridPathfinder pathfinder = _pathfinders.Value;
		pathfinder.Reset(useTraffic ? _trafficCosts : _baseCosts);
		foreach (var cellDistPair in pathfinder.FindAllShortestPaths(searchOrigin, null, maxSearchIterations, reverse: true))
		{
			Part part = Ship.Parts[cellDistPair.End, PartRectType.Physical];
			if (foundParts.Add(part))
			{
				yield return (Part: part, Dist: cellDistPair.Distance, ClosestCell: cellDistPair.End);
			}
		}
	}

	/// <summary>
	/// Returns all parts starting with those closest to searchOrigin.
	/// </summary>
	/// <param name="useTraffic">If true, crew traffic congestion will be taken into consideration when calculating the best path.</param>
	public IEnumerable<(Part Part, float Dist, IntVector2 ClosestCell)> SearchPartsFrom(IntVector2 searchOrigin, bool useTraffic, int maxSearchIterations = int.MaxValue)
	{
		return SearchPartsFrom(new IntRect(in searchOrigin, in IntVector2.One), useTraffic, maxSearchIterations);
	}

	/// <summary>
	/// Performs a breadth-first passability search up to the specified number of breadth expansions.
	/// </summary>
	/// <param name="allowCell">If not null, will be called for every cell to determine whether that cell should be included in the search.</param>
	public IEnumerable<(IntVector2 Cell, int Distance)> BreadthFirstPassabilitySearch(IntVector2 searchOrigin, int maxBreadthExpansions = int.MaxValue, Predicate<IntVector2>? allowCell = null, PartRules? overrideOriginType = null)
	{
		return BreadthFirstPassabilitySearch(new IntRect(in searchOrigin, in IntVector2.One), maxBreadthExpansions, allowCell, overrideOriginType);
	}

	/// <summary>
	/// Performs a breadth-first passability search up to the specified number of breadth expansions.
	/// </summary>
	/// <param name="allowCell">If not null, will be called for every cell to determine whether that cell should be included in the search.</param>
	public IEnumerable<(IntVector2 Cell, int Distance)> BreadthFirstPassabilitySearch(IntRect searchOrigin, int maxBreadthExpansions = int.MaxValue, Predicate<IntVector2>? allowCell = null, PartRules? overrideOriginType = null)
	{
		HashSet<IntVector2> foundCells = new HashSet<IntVector2>();
		Queue<IntVector2> cellsToProcess = new Queue<IntVector2>();
		Queue<IntVector2> newCellsToProcess = new Queue<IntVector2>();
		foreach (IntVector2 originCell in searchOrigin)
		{
			cellsToProcess.Enqueue(originCell);
			foundCells.Add(originCell);
		}
		for (int i = 0; i <= maxBreadthExpansions; i++)
		{
			if (cellsToProcess.Count <= 0)
			{
				break;
			}
			while (cellsToProcess.Count > 0)
			{
				IntVector2 cell = cellsToProcess.Dequeue();
				yield return (Cell: cell, Distance: i);
				foreach (IntVector2 adjCell in GetAdjacentPassableCells(cell, searchOrigin.Contains(in cell) ? overrideOriginType : null))
				{
					if (!foundCells.Contains(adjCell) && (allowCell == null || allowCell(adjCell)))
					{
						foundCells.Add(adjCell);
						newCellsToProcess.Enqueue(adjCell);
					}
				}
			}
			Util.Swap(ref cellsToProcess, ref newCellsToProcess);
		}
	}

	/// <summary>
	/// Returns whether the specified cell is currently passable.
	/// </summary>
	public bool IsPassable(IntVector2 cell)
	{
		Part p = Ship.Parts[cell, PartRectType.Physical];
		if (p != null && p.Rules.CrewSpeedFactor.IsNonZero)
		{
			return !p.Rules.IsTravelBlocked(cell, TravelDirection.None, p.Location, p.Rotation, p.FlipX);
		}
		return false;
	}

	/// <summary>
	/// Logs the current passability state.
	/// </summary>
	public void LogPassabilityState()
	{
		Logger.Log("XOffset: " + -_bounds.X);
		Logger.Log("YOffset: " + -_bounds.Y);
		Logger.Log("Array width: " + _baseCosts.Height);
		Logger.Log("Array height: " + _baseCosts.Depth);
		StringBuilder sb = new StringBuilder();
		for (int y = 0; y < _baseCosts.Depth; y++)
		{
			for (int x = 0; x < _baseCosts.Height; x++)
			{
				int flags = 0;
				if (!float.IsPositiveInfinity(_baseCosts[0, x, y]))
				{
					flags |= 1;
				}
				if (!float.IsPositiveInfinity(_baseCosts[1, x, y]))
				{
					flags |= 2;
				}
				if (!float.IsPositiveInfinity(_baseCosts[2, x, y]))
				{
					flags |= 4;
				}
				if (!float.IsPositiveInfinity(_baseCosts[3, x, y]))
				{
					flags |= 8;
				}
				Part part = Ship.Parts[x + _bounds.X, y + _bounds.Y, PartRectType.Physical];
				if (part == null || part.Rules.CrewSpeedFactor.IsZero)
				{
					flags |= 0x10;
				}
				switch (flags)
				{
				case 0:
					sb.Append('X');
					break;
				case 1:
					sb.Append('╹');
					break;
				case 2:
					sb.Append('╸');
					break;
				case 3:
					sb.Append('┛');
					break;
				case 4:
					sb.Append('╺');
					break;
				case 5:
					sb.Append('┗');
					break;
				case 6:
					sb.Append('━');
					break;
				case 7:
					sb.Append('┻');
					break;
				case 8:
					sb.Append('╻');
					break;
				case 9:
					sb.Append('┃');
					break;
				case 10:
					sb.Append('┓');
					break;
				case 11:
					sb.Append('┫');
					break;
				case 12:
					sb.Append('┏');
					break;
				case 13:
					sb.Append('┣');
					break;
				case 14:
					sb.Append('┳');
					break;
				case 15:
					sb.Append('╋');
					break;
				case 16:
					sb.Append('x');
					break;
				case 17:
					sb.Append('╵');
					break;
				case 18:
					sb.Append('╴');
					break;
				case 19:
					sb.Append('┘');
					break;
				case 20:
					sb.Append('╶');
					break;
				case 21:
					sb.Append('└');
					break;
				case 22:
					sb.Append('─');
					break;
				case 23:
					sb.Append('┴');
					break;
				case 24:
					sb.Append('╷');
					break;
				case 25:
					sb.Append('│');
					break;
				case 26:
					sb.Append('┐');
					break;
				case 27:
					sb.Append('┤');
					break;
				case 28:
					sb.Append('┌');
					break;
				case 29:
					sb.Append('├');
					break;
				case 30:
					sb.Append('┬');
					break;
				case 31:
					sb.Append('┼');
					break;
				default:
					sb.Append('?');
					break;
				}
			}
			sb.AppendLine();
		}
		Logger.Log(sb.ToString());
	}

	/// <summary>
	/// Called when a part is added to the ship.
	/// </summary>
	private void OnPartAdded(Part part)
	{
		if (part.Rules.CrewSpeedFactor.IsNonZero)
		{
			UpdateCosts(part, part.PhysicalRect);
		}
	}

	/// <summary>
	/// Called when a part is about to be removed from the ship.
	/// </summary>
	private void OnPartRemoving(object? _, PartRemovalArgs<Part> args)
	{
		if (args.Part.Rules.CrewSpeedFactor.IsNonZero)
		{
			RemovePaths(args.Part.PhysicalRect, releaseLists: true);
			RemoveCosts(args.Part.PhysicalRect);
		}
	}

	/// <summary>
	/// Called when a door is added.
	/// </summary>
	private void OnDoorModified(Door door)
	{
		if (!door.IsUnderConstruction)
		{
			Part part1 = Ship.Parts[door.Location.Cell];
			Part part2 = Ship.Parts[door.Location.OppositeCell];
			if (part1 != null && part2 != null)
			{
				DoorLocation location = door.Location;
				IntRect r1 = new IntRect(in location.Cell, in IntVector2.One);
				IntRect r2 = new IntRect(door.Location.OppositeCell, in IntVector2.One);
				RemovePaths(r1, releaseLists: true);
				RemovePaths(r2, releaseLists: true);
				UpdateCosts(part1, r1);
				UpdateCosts(part2, r2);
			}
		}
	}

	/// <summary>
	/// Enlarges the existing grid to fit the specified rect.
	/// </summary>
	[MemberNotNull("_baseCosts")]
	[MemberNotNull("_baseCostsWithTraffic")]
	[MemberNotNull("_trafficCosts")]
	[MemberNotNull("_traffic")]
	private void EnlargeToFit(IntRect rect)
	{
		if (_pathfinders == null || _baseCosts == null)
		{
			_bounds = IntRect.FromEdges(rect.Left - 5, rect.Top - 5, rect.Right + 5, rect.Bottom + 5);
			_baseCosts = new Fast3DArray<float>(4, _bounds.Width, _bounds.Height);
			_baseCostsWithTraffic = new Fast3DArray<float>(4, _bounds.Width, _bounds.Height);
			_trafficCosts = new Fast3DArray<float>(4, _bounds.Width, _bounds.Height);
			_traffic = new Fast3DArray<float>(4, _bounds.Width, _bounds.Height);
			_pathfinders = new ThreadLocal<AStarGridPathfinder>(CreatePathfinder, trackAllValues: true);
			return;
		}
		IntRect oldBounds;
		IntRect intRect = (oldBounds = _bounds);
		if (intRect.Contains(in rect))
		{
			return;
		}
		_bounds = ExtendRect(oldBounds, rect);
		int boundsShiftLeft = oldBounds.X - _bounds.X;
		int boundsShiftUp = oldBounds.Y - _bounds.Y;
		Fast3DArray<float> newBaseCosts = new Fast3DArray<float>(4, _bounds.Width, _bounds.Height);
		Fast3DArray<float> newBaseCostsWithTraffic = new Fast3DArray<float>(4, _bounds.Width, _bounds.Height);
		Fast3DArray<float> newTrafficCosts = new Fast3DArray<float>(4, _bounds.Width, _bounds.Height);
		Fast3DArray<float> newTraffic = new Fast3DArray<float>(4, _bounds.Width, _bounds.Height);
		for (int y = 0; y < oldBounds.Height; y++)
		{
			int newY = y + boundsShiftUp;
			for (int x = 0; x < oldBounds.Width; x++)
			{
				int newX = x + boundsShiftLeft;
				newBaseCosts[0, newX, newY] = _baseCosts[0, x, y];
				newBaseCosts[1, newX, newY] = _baseCosts[1, x, y];
				newBaseCosts[2, newX, newY] = _baseCosts[2, x, y];
				newBaseCosts[3, newX, newY] = _baseCosts[3, x, y];
				newBaseCostsWithTraffic[0, newX, newY] = _baseCostsWithTraffic[0, x, y];
				newBaseCostsWithTraffic[1, newX, newY] = _baseCostsWithTraffic[1, x, y];
				newBaseCostsWithTraffic[2, newX, newY] = _baseCostsWithTraffic[2, x, y];
				newBaseCostsWithTraffic[3, newX, newY] = _baseCostsWithTraffic[3, x, y];
				newTrafficCosts[0, newX, newY] = _trafficCosts[0, x, y];
				newTrafficCosts[1, newX, newY] = _trafficCosts[1, x, y];
				newTrafficCosts[2, newX, newY] = _trafficCosts[2, x, y];
				newTrafficCosts[3, newX, newY] = _trafficCosts[3, x, y];
				newTraffic[0, newX, newY] = _traffic[0, x, y];
				newTraffic[1, newX, newY] = _traffic[1, x, y];
				newTraffic[2, newX, newY] = _traffic[2, x, y];
				newTraffic[3, newX, newY] = _traffic[3, x, y];
			}
		}
		_baseCosts = newBaseCosts;
		_baseCostsWithTraffic = newBaseCostsWithTraffic;
		_trafficCosts = newTrafficCosts;
		_traffic = newTraffic;
		_pathfinders.Dispose();
		_pathfinders = new ThreadLocal<AStarGridPathfinder>(CreatePathfinder, trackAllValues: true);
	}

	/// <summary>
	/// Extends the specified rect to fit the new rect, with additional padding.
	/// </summary>
	private static IntRect ExtendRect(IntRect curRect, IntRect newRect)
	{
		if (newRect.Left < curRect.Left)
		{
			curRect.Left = newRect.Left - 5;
		}
		if (newRect.Top < curRect.Top)
		{
			curRect.Top = newRect.Top - 5;
		}
		if (newRect.Right > curRect.Right)
		{
			curRect.Right = newRect.Right + 5;
		}
		if (newRect.Bottom > curRect.Bottom)
		{
			curRect.Bottom = newRect.Bottom + 5;
		}
		return curRect;
	}

	/// <summary>
	/// Creates the pathfinder object. Assumes that the _baseCosts array has been created.
	/// </summary>
	private AStarGridPathfinder CreatePathfinder()
	{
		return new AStarGridPathfinder(_baseCosts)
		{
			XOffset = -_bounds.X,
			YOffset = -_bounds.Y,
			CrossFactor = 0f,
			StraightCost = 1f / Ship.Rules.FastestCrewSpeedFactor,
			EnableCaching = false
		};
	}

	/// <summary>
	/// Should be called when a part is added to update pathfinding costs.
	/// </summary>
	private void UpdateCosts(Part part, IntRect rect)
	{
		EnlargeToFit(rect.Inflate(1, 1));
		for (int y = rect.Top; y < rect.Bottom; y++)
		{
			int costsY = y - _bounds.Y;
			for (int x = rect.Left; x < rect.Right; x++)
			{
				int costsX = x - _bounds.X;
				_baseCosts[0, costsX, costsY] = GetTravelCost(part, x, y, TravelDirection.Up, 0f);
				_baseCosts[1, costsX, costsY] = GetTravelCost(part, x, y, TravelDirection.Left, 0f);
				_baseCosts[2, costsX, costsY] = GetTravelCost(part, x, y, TravelDirection.Right, 0f);
				_baseCosts[3, costsX, costsY] = GetTravelCost(part, x, y, TravelDirection.Down, 0f);
				_baseCostsWithTraffic[0, costsX, costsY] = GetTravelCost(part, x, y, TravelDirection.Up, 1f);
				_baseCostsWithTraffic[1, costsX, costsY] = GetTravelCost(part, x, y, TravelDirection.Left, 1f);
				_baseCostsWithTraffic[2, costsX, costsY] = GetTravelCost(part, x, y, TravelDirection.Right, 1f);
				_baseCostsWithTraffic[3, costsX, costsY] = GetTravelCost(part, x, y, TravelDirection.Down, 1f);
				UpdateTrafficCost(costsX, costsY, TravelDirection.Up);
				UpdateTrafficCost(costsX, costsY, TravelDirection.Left);
				UpdateTrafficCost(costsX, costsY, TravelDirection.Right);
				UpdateTrafficCost(costsX, costsY, TravelDirection.Down);
			}
		}
		int y2 = rect.Top;
		int y3 = rect.Bottom - 1;
		int costsYAbove = y2 - 1 - _bounds.Y;
		int costsYBelow = y3 + 1 - _bounds.Y;
		for (int i = rect.Left; i < rect.Right; i++)
		{
			int costsX2 = i - _bounds.X;
			_baseCosts[3, costsX2, costsYAbove] = GetReverseTravelCost(part, i, y2, TravelDirection.Up, 0f);
			_baseCosts[0, costsX2, costsYBelow] = GetReverseTravelCost(part, i, y3, TravelDirection.Down, 0f);
			_baseCostsWithTraffic[3, costsX2, costsYAbove] = GetReverseTravelCost(part, i, y2, TravelDirection.Up, 1f);
			_baseCostsWithTraffic[0, costsX2, costsYBelow] = GetReverseTravelCost(part, i, y3, TravelDirection.Down, 1f);
			UpdateTrafficCost(costsX2, costsYAbove, TravelDirection.Up);
			UpdateTrafficCost(costsX2, costsYBelow, TravelDirection.Down);
		}
		int x2 = rect.Left;
		int x3 = rect.Right - 1;
		int costsXLeft = x2 - 1 - _bounds.X;
		int costsXRight = x3 + 1 - _bounds.X;
		for (int j = rect.Top; j < rect.Bottom; j++)
		{
			int costsY2 = j - _bounds.Y;
			_baseCosts[2, costsXLeft, costsY2] = GetReverseTravelCost(part, x2, j, TravelDirection.Left, 0f);
			_baseCosts[1, costsXRight, costsY2] = GetReverseTravelCost(part, x3, j, TravelDirection.Right, 0f);
			_baseCostsWithTraffic[2, costsXLeft, costsY2] = GetReverseTravelCost(part, x2, j, TravelDirection.Left, 1f);
			_baseCostsWithTraffic[1, costsXRight, costsY2] = GetReverseTravelCost(part, x3, j, TravelDirection.Right, 1f);
			UpdateTrafficCost(costsXLeft, costsY2, TravelDirection.Left);
			UpdateTrafficCost(costsXRight, costsY2, TravelDirection.Right);
		}
	}

	/// <summary>
	/// Returns the full travel cost for moving from the specified cell in the specified part in the specified direction.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private float GetTravelCost(Part fromPart, int fromX, int fromY, TravelDirection dir, float traffic)
	{
		return GetTravelCost(fromPart, new IntVector2(fromX, fromY), dir, traffic);
	}

	/// <summary>
	/// Returns the full travel cost for moving from the specified cell in the specified part in the specified direction.
	/// </summary>
	private float GetTravelCost(Part fromPart, IntVector2 fromCell, TravelDirection dir, float traffic)
	{
		if (fromPart.IsTravelBlocked(fromCell, dir))
		{
			return float.PositiveInfinity;
		}
		IntVector2 toCell = fromCell.AtDirection(dir);
		Part toPart = Ship.Parts[toCell, PartRectType.Physical];
		if (toPart != null && !toPart.IsTravelBlocked(toCell, dir.Opposite()) && !fromPart.IsWalledAgainst(toPart, toCell))
		{
			float fromCost = 1f / fromPart.GetCrewSpeedFactor(traffic, dir, fromCell);
			float toCost = 1f / toPart.GetCrewSpeedFactor(traffic, dir, toCell);
			return (fromCost + toCost) / 2f;
		}
		return float.PositiveInfinity;
	}

	/// <summary>
	/// Returns the full travel cost for moving to the specified cell in the specified part in the specified direction.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private float GetReverseTravelCost(Part toPart, int toX, int toY, TravelDirection oppositeDir, float traffic)
	{
		return GetReverseTravelCost(toPart, new IntVector2(toX, toY), oppositeDir, traffic);
	}

	/// <summary>
	/// Returns the full travel cost for moving to the specified cell in the specified part in the specified direction.
	/// </summary>
	private float GetReverseTravelCost(Part toPart, IntVector2 toCell, TravelDirection oppositeDir, float traffic)
	{
		if (toPart.IsTravelBlocked(toCell, oppositeDir))
		{
			return float.PositiveInfinity;
		}
		IntVector2 fromCell = toCell.AtDirection(oppositeDir);
		Part fromPart = Ship.Parts[fromCell, PartRectType.Physical];
		if (fromPart != null && !fromPart.IsTravelBlocked(fromCell, oppositeDir.Opposite()) && !toPart.IsWalledAgainst(fromPart, fromCell))
		{
			float fromCost = 1f / fromPart.GetCrewSpeedFactor(traffic, oppositeDir.Opposite(), fromCell);
			float toCost = 1f / toPart.GetCrewSpeedFactor(traffic, oppositeDir.Opposite(), toCell);
			return (fromCost + toCost) / 2f;
		}
		return float.PositiveInfinity;
	}

	/// <summary>
	/// Should be called when a part is removed to update pathfinding costs.
	/// </summary>
	private void RemoveCosts(IntRect rect)
	{
		for (int y = rect.Top; y < rect.Bottom; y++)
		{
			int costsY = y - _bounds.Y;
			for (int x = rect.Left; x < rect.Right; x++)
			{
				int costsX = x - _bounds.X;
				_baseCosts[0, costsX, costsY] = float.PositiveInfinity;
				_baseCosts[1, costsX, costsY] = float.PositiveInfinity;
				_baseCosts[2, costsX, costsY] = float.PositiveInfinity;
				_baseCosts[3, costsX, costsY] = float.PositiveInfinity;
				_baseCostsWithTraffic[0, costsX, costsY] = float.PositiveInfinity;
				_baseCostsWithTraffic[1, costsX, costsY] = float.PositiveInfinity;
				_baseCostsWithTraffic[2, costsX, costsY] = float.PositiveInfinity;
				_baseCostsWithTraffic[3, costsX, costsY] = float.PositiveInfinity;
				_trafficCosts[0, costsX, costsY] = float.PositiveInfinity;
				_trafficCosts[1, costsX, costsY] = float.PositiveInfinity;
				_trafficCosts[2, costsX, costsY] = float.PositiveInfinity;
				_trafficCosts[3, costsX, costsY] = float.PositiveInfinity;
			}
		}
		int yAbove = rect.Top - 1;
		int yBelow = rect.Bottom;
		int costsYAbove = yAbove - _bounds.Y;
		int costsYBelow = yBelow - _bounds.Y;
		for (int i = rect.Left; i < rect.Right; i++)
		{
			int costsX2 = i - _bounds.X;
			_baseCosts[3, costsX2, costsYAbove] = float.PositiveInfinity;
			_baseCosts[0, costsX2, costsYBelow] = float.PositiveInfinity;
			_baseCostsWithTraffic[3, costsX2, costsYAbove] = float.PositiveInfinity;
			_baseCostsWithTraffic[0, costsX2, costsYBelow] = float.PositiveInfinity;
			_trafficCosts[3, costsX2, costsYAbove] = float.PositiveInfinity;
			_trafficCosts[0, costsX2, costsYBelow] = float.PositiveInfinity;
		}
		int xLeft = rect.Left - 1;
		int xRight = rect.Right;
		int costsXLeft = xLeft - _bounds.X;
		int costsXRight = xRight - _bounds.X;
		for (int j = rect.Top; j < rect.Bottom; j++)
		{
			int costsY2 = j - _bounds.Y;
			_baseCosts[2, costsXLeft, costsY2] = float.PositiveInfinity;
			_baseCosts[1, costsXRight, costsY2] = float.PositiveInfinity;
			_baseCostsWithTraffic[2, costsXLeft, costsY2] = float.PositiveInfinity;
			_baseCostsWithTraffic[1, costsXRight, costsY2] = float.PositiveInfinity;
			_trafficCosts[2, costsXLeft, costsY2] = float.PositiveInfinity;
			_trafficCosts[1, costsXRight, costsY2] = float.PositiveInfinity;
		}
	}

	/// <summary>
	/// Removes all of the paths that go through the specified part.
	/// </summary>
	private void RemovePaths(IntRect rect, bool releaseLists)
	{
		using TempList<CrewPath> paths = TempList<CrewPath>.Alloc();
		foreach (IntVector2 cell in rect)
		{
			if (!_pathsByCell.TryGetValue(cell, out TempList<CrewPath> paths2))
			{
				continue;
			}
			paths.AddRange(paths2);
			foreach (CrewPath cp in paths)
			{
				ReleasePath(cp, releaseLists);
			}
			paths.Clear();
		}
	}

	/// <summary>
	/// Increases the cost of each cell along the specified path by a small amount.
	/// </summary>
	/// <param name="trafficDelta">The factor by which the added traffic will be multiplied. Can specify a negative number to "undo" traffic previously added.</param>
	private void AddPathTraffic(CrewPath path, float trafficDelta)
	{
		List<IntVector2> gridPath = ((ICrewPathMembers)path).GetGridPathList();
		if (gridPath.Count <= 1)
		{
			return;
		}
		trafficDelta /= (float)((gridPath.Count - 1) * 2);
		IntVector2 offset = -_bounds.Location;
		IntVector2 fromCell = gridPath[0] + offset;
		TravelDirection prevDir = ShipCrew.DirectionFromVector(gridPath[gridPath.Count - 1] + offset - fromCell);
		for (int i = 1; i < gridPath.Count; i++)
		{
			IntVector2 toCell = gridPath[i] + offset;
			TravelDirection dir = ShipCrew.DirectionFromVector(toCell - fromCell);
			int d = (int)dir;
			_traffic[d, fromCell.X, fromCell.Y] += trafficDelta;
			_traffic[d, toCell.X, toCell.Y] += trafficDelta;
			UpdateTrafficCost(fromCell.X, fromCell.Y, dir);
			if (dir != prevDir)
			{
				UpdateTrafficCost(fromCell.X, fromCell.Y, prevDir);
				prevDir = dir;
			}
			fromCell = toCell;
		}
		UpdateTrafficCost(fromCell.X, fromCell.Y, prevDir);
	}

	/// <summary>
	/// Updates the traffic travel cost of the specified cell (in ray array coordinates).
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private void UpdateTrafficCost(int rawX, int rawY, TravelDirection dir)
	{
		int opposite = (int)dir.Opposite();
		float cost = Mathx.Lerp(_baseCosts[opposite, rawX, rawY], _baseCostsWithTraffic[opposite, rawX, rawY], _traffic[(int)dir, rawX, rawY]);
		_trafficCosts[opposite, rawX, rawY] = (float.IsNaN(cost) ? float.PositiveInfinity : cost);
	}

	/// <summary>
	/// Returns all of the adjacent cells that can be reached from the specified cell.
	/// </summary>
	private IEnumerable<IntVector2> GetAdjacentPassableCells(IntVector2 cell, PartRules? overrideCellType = null)
	{
		if (overrideCellType != null)
		{
			IntVector2 left = new IntVector2(cell.X - 1, cell.Y);
			IntVector2 right = new IntVector2(cell.X + 1, cell.Y);
			IntVector2 up = new IntVector2(cell.X, cell.Y - 1);
			IntVector2 down = new IntVector2(cell.X, cell.Y + 1);
			Part leftPart = Ship.Parts[left, PartRectType.Physical];
			Part rightPart = Ship.Parts[right, PartRectType.Physical];
			Part upPart = Ship.Parts[up, PartRectType.Physical];
			Part downPart = Ship.Parts[down, PartRectType.Physical];
			if (leftPart != null && !leftPart.IsWalledAgainst(overrideCellType, cell))
			{
				yield return left;
			}
			if (rightPart != null && !rightPart.IsWalledAgainst(overrideCellType, cell))
			{
				yield return right;
			}
			if (upPart != null && !upPart.IsWalledAgainst(overrideCellType, cell))
			{
				yield return up;
			}
			if (downPart != null && !downPart.IsWalledAgainst(overrideCellType, cell))
			{
				yield return down;
			}
		}
		else
		{
			int x = cell.X - _bounds.X;
			int y = cell.Y - _bounds.Y;
			float upCost = _baseCosts[0, x, y];
			float leftCost = _baseCosts[1, x, y];
			float rightCost = _baseCosts[2, x, y];
			float downCost = _baseCosts[3, x, y];
			if (!float.IsPositiveInfinity(upCost))
			{
				yield return new IntVector2(cell.X, cell.Y - 1);
			}
			if (!float.IsPositiveInfinity(leftCost))
			{
				yield return new IntVector2(cell.X - 1, cell.Y);
			}
			if (!float.IsPositiveInfinity(rightCost))
			{
				yield return new IntVector2(cell.X + 1, cell.Y);
			}
			if (!float.IsPositiveInfinity(downCost))
			{
				yield return new IntVector2(cell.X, cell.Y + 1);
			}
		}
	}
}
