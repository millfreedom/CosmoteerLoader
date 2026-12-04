using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Ships.Crew.Pathing;

/// <summary>
/// Works with the parts manager to handle the status of a ship's pathing contiguity.
/// Groups of path-contiguous parts are divided into "sets" for quicker searching.
/// </summary>
internal class PathContiguityManager : PermanentShipComponent, IEnumerable<ContiguousPathSet>, IEnumerable
{
	/// <summary>
	/// Contains methods of ContiguousPathSet that should only be called by PathContiguityManager.
	/// </summary>
	public interface IContiguousPathSetMembers
	{
		void AddSubPart(Part part, IntRect subRect);

		void ClearSubParts();

		bool AddAdjacentSet(ContiguousPathSet set);

		void RemoveAdjacentSet(ContiguousPathSet set);

		void SetContiguityNumber(int num);
	}

	/// <summary>
	/// Contains methods of Part that should only be called by PathContiguityManager.
	/// </summary>
	public interface IPartMembers
	{
		/// <summary>
		/// Adds the specified ContiguousPathSet as a set that this part belongs to.
		/// </summary>
		void AddContiguousPathSet(ContiguousPathSet set, IntRect subPart);

		/// <summary>
		/// Removes the specified ContiguousPathSet as a set that this part belongs to.
		/// </summary>
		void RemoveContiguousPathSet(ContiguousPathSet set, IntRect subPart);
	}

	public const int IDEAL_SET_WIDTH_HEIGHT = 10;

	private readonly HashSet<(Part, IntRect)> _subPartsNeedingSets = new HashSet<(Part, IntRect)>();

	private readonly HashSet<ContiguousPathSet> _contiguitySets = new HashSet<ContiguousPathSet>();

	private int _contiguityNum = int.MinValue;

	/// <summary>
	/// Gets the number of contiguity sets.
	/// </summary>
	public int SetCount => _contiguitySets.Count;

	/// <summary>
	/// Creates the contiguity manager.
	/// </summary>
	public PathContiguityManager(Ship ship)
		: base(ship)
	{
		FixedUpdateBucket = -18;
		FixedUpdatingEnabled = false;
		ship.Parts.PartAdded += OnPartAdded;
		ship.Parts.PartRemoving += OnPartRemoving;
		ship.Doors.DoorAdded += OnDoorModified;
		ship.Doors.DoorRemoved += OnDoorModified;
		ship.Components.Add(this);
	}

	/// <summary>
	/// Increases the ContiguityNumber by one and then sets each contiguous part's ContiguityNumber to match,
	/// but only if the set is contiguous with the rest of the ship.
	/// </summary>
	public void UpdateContiguity()
	{
		if (!FixedUpdatingEnabled)
		{
			return;
		}
		ProcessPartsNeedingSets();
		using TempHashSet<ContiguousPathSet> sets = TempHashSet<ContiguousPathSet>.Alloc();
		using TempQueue<ContiguousPathSet> queue = TempQueue<ContiguousPathSet>.Alloc();
		foreach (ContiguousPathSet set in _contiguitySets)
		{
			sets.Add(set);
		}
		while (sets.Count > 0)
		{
			_contiguityNum++;
			queue.Enqueue(sets.First());
			while (queue.Count > 0)
			{
				ContiguousPathSet set2 = queue.Dequeue();
				if (set2.ContiguityNumber == _contiguityNum)
				{
					continue;
				}
				sets.Remove(set2);
				((IContiguousPathSetMembers)set2).SetContiguityNumber(_contiguityNum);
				foreach (ContiguousPathSet set3 in set2.AdjacentSets)
				{
					queue.Enqueue(set3);
				}
			}
		}
		FixedUpdatingEnabled = false;
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the ContiguousPartsSets.
	/// </summary>
	public IEnumerator<ContiguousPathSet> GetEnumerator()
	{
		return _contiguitySets.GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the ContiguousPartsSets.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns all contiguous crew starting with those approximately closest to searchOrigin.
	/// </summary>
	public IEnumerable<(ShipCrew crew, int Iters)> SearchCrewFrom(IntVector2 searchOrigin)
	{
		Part part = Ship.Parts[searchOrigin];
		if (part == null)
		{
			return Enumerable.Empty<(ShipCrew, int)>();
		}
		return SearchCrewFrom(part);
	}

	/// <summary>
	/// Returns all contiguous crew starting with those approximately closest to searchOrigin.
	/// </summary>
	public IEnumerable<(ShipCrew crew, int Iters)> SearchCrewFrom(Part searchOrigin, IntRect? fromRect = null)
	{
		if (searchOrigin == null)
		{
			throw new ArgumentNullException("searchOrigin");
		}
		int? num = searchOrigin.ContiguousPathSets?.Count;
		if ((!num.HasValue || num.GetValueOrDefault() == 0) ? true : false)
		{
			return Enumerable.Empty<(ShipCrew, int)>();
		}
		return SearchCrewFrom(searchOrigin.ContiguousPathSets, fromRect);
	}

	/// <summary>
	/// Returns all contiguous crew starting with those approximately closest to searchOrigin.
	/// </summary>
	public IEnumerable<(ShipCrew crew, int Iters)> SearchCrewFrom(ContiguousPathSet searchOrigin)
	{
		foreach (var item in SearchSetsFrom(searchOrigin))
		{
			ContiguousPathSet set = item.Set;
			int iters = item.Iters;
			for (int i = 0; i < set.CrewPresent.Count; i++)
			{
				yield return (crew: set.CrewPresent[i], Iters: iters);
			}
		}
	}

	/// <summary>
	/// Returns all contiguous crew starting with those approximately closest to searchOrigins.
	/// </summary>
	public IEnumerable<(ShipCrew crew, int Iters)> SearchCrewFrom(IReadOnlyList<(ContiguousPathSet Set, IntRect)> searchOrigins, IntRect? fromRect = null)
	{
		foreach (var item in SearchSetsFrom(searchOrigins, fromRect))
		{
			ContiguousPathSet set = item.Set;
			int iters = item.Iters;
			for (int i = 0; i < set.CrewPresent.Count; i++)
			{
				yield return (crew: set.CrewPresent[i], Iters: iters);
			}
		}
	}

	/// <summary>
	/// Returns all contiguous parts starting with those approximately closest to searchOrigin.
	/// </summary>
	public IEnumerable<(Part Part, int Iters)> SearchPartsFrom(IntVector2 searchOrigin)
	{
		Part part = Ship.Parts[searchOrigin];
		if (part == null)
		{
			return Enumerable.Empty<(Part, int)>();
		}
		return SearchPartsFrom(part);
	}

	/// <summary>
	/// Returns all contiguous parts starting with those approximately closest to searchOrigin.
	/// </summary>
	public IEnumerable<(Part Part, int Iters)> SearchPartsFrom(Part searchOrigin, IntRect? fromRect = null)
	{
		if (searchOrigin == null)
		{
			throw new ArgumentNullException("searchOrigin");
		}
		int? num = searchOrigin.ContiguousPathSets?.Count;
		if ((!num.HasValue || num.GetValueOrDefault() == 0) ? true : false)
		{
			return Enumerable.Empty<(Part, int)>();
		}
		return SearchPartsFrom(searchOrigin.ContiguousPathSets, fromRect);
	}

	/// <summary>
	/// Returns all contiguous parts starting with those approximately closest to searchOrigin.
	/// </summary>
	public IEnumerable<(Part Part, int Iters)> SearchPartsFrom(ContiguousPathSet searchOrigin)
	{
		foreach (var (set, iters) in SearchSetsFrom(searchOrigin))
		{
			foreach (var item in set)
			{
				Part part = item.Item1;
				yield return (Part: part, Iters: iters);
			}
		}
	}

	/// <summary>
	/// Returns all contiguous parts starting with those approximately closest to searchOrigins.
	/// </summary>
	public IEnumerable<(Part Part, int Iters)> SearchPartsFrom(IReadOnlyList<(ContiguousPathSet Set, IntRect)> searchOrigins, IntRect? fromRect = null)
	{
		foreach (var (set, iters) in SearchSetsFrom(searchOrigins, fromRect))
		{
			foreach (var item in set)
			{
				Part part = item.Item1;
				yield return (Part: part, Iters: iters);
			}
		}
	}

	/// <summary>
	/// Returns all contiguous sets starting with those approximately closest to searchOrigin.
	/// </summary>
	public IEnumerable<(ContiguousPathSet Set, int Iters)> SearchSetsFrom(IntVector2 searchOrigin)
	{
		Part part = Ship.Parts[searchOrigin];
		if (part?.ContiguousPathSets == null)
		{
			return Enumerable.Empty<(ContiguousPathSet, int)>();
		}
		for (int i = 0; i < part.ContiguousPathSets.Count; i++)
		{
			var (set, subPart) = part.ContiguousPathSets[i];
			if (subPart.Contains(in searchOrigin))
			{
				return SearchSetsFrom(set);
			}
		}
		return Enumerable.Empty<(ContiguousPathSet, int)>();
	}

	/// <summary>
	/// Returns all contiguous sets starting with those approximately closest to searchOrigin.
	/// </summary>
	public IEnumerable<(ContiguousPathSet Set, int Iters)> SearchSetsFrom(Part searchOrigin, IntRect? fromRect = null)
	{
		if (searchOrigin == null)
		{
			throw new ArgumentNullException("searchOrigin");
		}
		int? num = searchOrigin.ContiguousPathSets?.Count;
		if ((!num.HasValue || num.GetValueOrDefault() == 0) ? true : false)
		{
			return Enumerable.Empty<(ContiguousPathSet, int)>();
		}
		return SearchSetsFrom(searchOrigin.ContiguousPathSets, fromRect);
	}

	/// <summary>
	/// Returns all contiguous sets starting with those approximately closest to searchOrigin.
	/// </summary>
	public IEnumerable<(ContiguousPathSet Set, int Iters)> SearchSetsFrom(ContiguousPathSet searchOrigin)
	{
		if (searchOrigin == null)
		{
			throw new ArgumentNullException("searchOrigin");
		}
		using TempList<(ContiguousPathSet, IntRect)> searchOrigins = TempList<(ContiguousPathSet, IntRect)>.Alloc();
		searchOrigins.Add((searchOrigin, default));
		foreach (var item in SearchSetsFrom(searchOrigins))
		{
			yield return item;
		}
	}

	/// <summary>
	/// Returns all contiguous sets starting with those approximately closest to searchOrigins.
	/// </summary>
	public IEnumerable<(ContiguousPathSet Set, int Iters)> SearchSetsFrom(IReadOnlyList<(ContiguousPathSet Set, IntRect)> searchOrigins, IntRect? fromRect = null)
	{
		if (searchOrigins == null)
		{
			throw new ArgumentNullException("searchOrigins");
		}
		if (searchOrigins.Count == 0)
		{
			throw new ArgumentException("Must specify at least one search origin.", "searchOrigins");
		}
		using TempHashSet<ContiguousPathSet> sets = TempHashSet<ContiguousPathSet>.Alloc();
		using TempQueue<(ContiguousPathSet Set, int Iters)> queue = TempQueue<(ContiguousPathSet, int)>.Alloc();
		for (int i = 0; i < searchOrigins.Count; i++)
		{
			var (set, subRect) = searchOrigins[i];
			if (!fromRect.HasValue || fromRect.Value.IntersectsWith(in subRect))
			{
				sets.Add(set);
				queue.Enqueue((set, 0));
			}
		}
		while (queue.Count > 0)
		{
			var (set2, iters) = queue.Dequeue();
			yield return (Set: set2, Iters: iters);
			for (int j = 0; j < set2.AdjacentSets.Count; j++)
			{
				ContiguousPathSet adjSet = set2.AdjacentSets[j];
				if (!sets.Contains(adjSet))
				{
					sets.Add(adjSet);
					queue.Enqueue((adjSet, iters + 1));
				}
			}
		}
	}

	/// <summary>
	/// Called when a part is added to the ship.
	/// </summary>
	private void OnPartAdded(Part part)
	{
		if (!part.Rules.CrewSpeedFactor.IsNonZero)
		{
			return;
		}
		using TempList<IntRect> subParts = TempList<IntRect>.Alloc();
		GetSubParts(part, subParts);
		for (int i = 0; i < subParts.Count; i++)
		{
			_subPartsNeedingSets.Add((part, subParts[i]));
		}
		FixedUpdatingEnabled = true;
	}

	/// <summary>
	/// Called when a part is about to be removed from the ship.
	/// </summary>
	private void OnPartRemoving(object? _, PartRemovalArgs<Part> args)
	{
		OnPartRemoving(args.Part);
	}

	/// <inheritdoc cref="M:Cosmoteer.Ships.Crew.Pathing.PathContiguityManager.OnPartRemoving(System.Object,Cosmoteer.Ships.Parts.PartRemovalArgs{Cosmoteer.Ships.Parts.Part})" />
	private void OnPartRemoving(Part part)
	{
		IReadOnlyList<(ContiguousPathSet Set, IntRect SubPart)>? contiguousPathSets = part.ContiguousPathSets;
		if (contiguousPathSets != null && contiguousPathSets.Count > 0)
		{
			using TempList<ContiguousPathSet> contiguousPathSets2 = TempList<ContiguousPathSet>.Alloc();
			foreach (var contiguousPathSet in part.ContiguousPathSets)
			{
				ContiguousPathSet set = contiguousPathSet.Set;
				contiguousPathSets2.Add(set);
			}
			foreach (ContiguousPathSet set2 in contiguousPathSets2)
			{
				foreach (var (p, pSubPart) in set2)
				{
					((IPartMembers)p).RemoveContiguousPathSet(set2, pSubPart);
					if (p != part)
					{
						_subPartsNeedingSets.Add((p, pSubPart));
					}
				}
				foreach (ContiguousPathSet adjSet in set2.AdjacentSets)
				{
					((IContiguousPathSetMembers)adjSet).RemoveAdjacentSet(set2);
				}
				_contiguitySets.Remove(set2);
				((IContiguousPathSetMembers)set2).ClearSubParts();
			}
			FixedUpdatingEnabled = true;
		}
		using TempList<IntRect> subParts = TempList<IntRect>.Alloc();
		GetSubParts(part, subParts);
		for (int i = 0; i < subParts.Count; i++)
		{
			_subPartsNeedingSets.Remove((part, subParts[i]));
		}
	}

	/// <summary>
	/// Fills the specified list with the sub-part regions of the specified part.
	/// </summary>
	private static void GetSubParts(Part part, List<IntRect> subParts)
	{
		if (part.Rules.HasNonContiguousPathing)
		{
			IntRect r = part.PhysicalRect;
			for (int y = r.Top; y < r.Bottom; y++)
			{
				for (int x = r.Left; x < r.Right; x++)
				{
					IntVector2 cell = new IntVector2(x, y);
					if (!part.IsTravelBlocked(cell, TravelDirection.None))
					{
						subParts.Add(new IntRect(in cell, in IntVector2.One));
					}
				}
			}
		}
		else
		{
			subParts.Add(part.PhysicalRect);
		}
	}

	/// <summary>
	/// Called when a door is added or removed.
	/// </summary>
	private void OnDoorModified(Door door)
	{
		Part part1 = Ship.Parts[door.Location.Cell];
		Part part2 = Ship.Parts[door.Location.OppositeCell];
		if (part1 != null)
		{
			OnPartRemoving(part1);
		}
		if (part2 != null)
		{
			OnPartRemoving(part2);
		}
		if (part1 != null)
		{
			OnPartAdded(part1);
		}
		if (part2 != null)
		{
			OnPartAdded(part2);
		}
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		UpdateContiguity();
	}

	/// <summary>
	/// Puts all parts needing sets into sets.
	/// </summary>
	private void ProcessPartsNeedingSets()
	{
		if (_subPartsNeedingSets.Count == 0)
		{
			return;
		}
		foreach (var subPartsNeedingSet in _subPartsNeedingSets)
		{
			var (part, subPart) = subPartsNeedingSet;
			using TempHashSet<ContiguousPathSet> sets = TempHashSet<ContiguousPathSet>.Alloc();
			foreach (IntVector2 adjacentCell in subPart.GetAdjacentCells())
			{
				IntVector2 adjCell = adjacentCell;
				Part adjPart = Ship.Parts[adjCell];
				if (adjPart?.ContiguousPathSets == null || part.IsWalledAgainst(adjPart, adjCell) || adjPart.IsTravelBlocked(adjCell, _GetTravelDirection()))
				{
					continue;
				}
				foreach (var (adjSet, adjSubPart) in adjPart.ContiguousPathSets)
				{
					if (adjSubPart.Contains(in adjCell))
					{
						sets.Add(adjSet);
					}
				}
				TravelDirection _GetTravelDirection()
				{
					if (adjCell.X < subPart.Left)
					{
						return TravelDirection.Right;
					}
					if (adjCell.X >= subPart.Right)
					{
						return TravelDirection.Left;
					}
					if (adjCell.Y < subPart.Top)
					{
						return TravelDirection.Down;
					}
					return TravelDirection.Up;
				}
			}
			ContiguousPathSet bestSet = null;
			foreach (ContiguousPathSet adjSet2 in sets)
			{
				if ((adjSet2.Bounds.Width < 10 || (subPart.Left >= adjSet2.Bounds.Left && subPart.Right <= adjSet2.Bounds.Right)) && (adjSet2.Bounds.Height < 10 || (subPart.Top >= adjSet2.Bounds.Top && subPart.Bottom <= adjSet2.Bounds.Bottom)) && (bestSet == null || adjSet2.Count < bestSet.Count))
				{
					bestSet = adjSet2;
				}
			}
			if (bestSet == null)
			{
				bestSet = new ContiguousPathSet(_contiguityNum, part, subPart);
				_contiguitySets.Add(bestSet);
				((IPartMembers)part).AddContiguousPathSet(bestSet, subPart);
			}
			else
			{
				((IContiguousPathSetMembers)bestSet).AddSubPart(part, subPart);
				if (part.ContiguousPathSets == null || !part.ContiguousPathSets.Contains((bestSet, subPart)))
				{
					((IPartMembers)part).AddContiguousPathSet(bestSet, subPart);
				}
			}
			sets.Remove(bestSet);
			while (sets.Count > 0)
			{
				ContiguousPathSet adjSet3 = sets.GetAnyItem();
				sets.Remove(adjSet3);
				IntRect combinedBounds = IntRect.BoundRects(bestSet.Bounds, adjSet3.Bounds);
				if (combinedBounds.Width <= 10 && combinedBounds.Height <= 10)
				{
					CombineSets(bestSet, adjSet3, sets);
					continue;
				}
				((IContiguousPathSetMembers)adjSet3).AddAdjacentSet(bestSet);
				((IContiguousPathSetMembers)bestSet).AddAdjacentSet(adjSet3);
			}
		}
		_subPartsNeedingSets.Clear();
	}

	/// <summary>
	/// Combines the specified sets, keeping set1 but entirely removing set2.
	/// </summary>
	private void CombineSets(ContiguousPathSet set1, ContiguousPathSet set2, HashSet<ContiguousPathSet> newAdjacentSets)
	{
		foreach (var (part, subPart) in set2)
		{
			((IContiguousPathSetMembers)set1).AddSubPart(part, subPart);
			((IPartMembers)part).RemoveContiguousPathSet(set2, subPart);
			((IPartMembers)part).AddContiguousPathSet(set1, subPart);
		}
		((IContiguousPathSetMembers)set2).ClearSubParts();
		foreach (ContiguousPathSet adjSet in set2.AdjacentSets)
		{
			if (adjSet != set1)
			{
				if (((IContiguousPathSetMembers)set1).AddAdjacentSet(adjSet))
				{
					newAdjacentSets.Add(adjSet);
				}
				((IContiguousPathSetMembers)adjSet).AddAdjacentSet(set1);
			}
			((IContiguousPathSetMembers)adjSet).RemoveAdjacentSet(set2);
		}
		_contiguitySets.Remove(set2);
	}
}
