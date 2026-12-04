using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Works with a parts manager to handle the status of a ship's contiguity.
/// Groups of contiguous parts are divided into "sets" for quicker searching.
/// </summary>
internal abstract class CommonBaseContiguityManager<TPart> : PermanentShipComponent, IEnumerable<ContiguousPartsSet<TPart>>, IEnumerable where TPart : CommonBasePart
{
	/// <summary>
	/// Contains methods of ContiguousPartsSet that should only be called by CommonBaseContiguityManager.
	/// </summary>
	public interface IContiguousPartsSetMembers
	{
		void AddPart(TPart part);

		void ClearParts();

		void AddAdjacentSet(ContiguousPartsSet<TPart> set);

		void RemoveAdjacentSet(ContiguousPartsSet<TPart> set);

		void SetContiguityNumber(int num);

		void SetIsContiguous(bool contiguous, CommonBasePartsManager<TPart> partsManager);

		void ResetIsContiguousToUnknown();
	}

	private const int IDEAL_SET_WIDTH = 10;

	private const int IDEAL_SET_HEIGHT = 10;

	private readonly CommonBasePartsManager<TPart> _partsManager;

	private readonly List<TPart> _partsNeedingSets = new List<TPart>();

	private readonly List<ContiguousPartsSet<TPart>> _contiguitySets = new List<ContiguousPartsSet<TPart>>();

	private readonly Dictionary<TPart, ContiguousPartsSet<TPart>> _setsByPart = new Dictionary<TPart, ContiguousPartsSet<TPart>>();

	private Dictionary<IntVector2, TPart>? _simulatedAddedParts;

	private HashSet<TPart>? _simulatedRemovedParts;

	private bool _checkContiguity;

	/// <summary>
	/// Gets the number of contiguity sets.
	/// </summary>
	public int SetCount => _contiguitySets.Count;

	/// <summary>
	/// Gets whether the ship is currently contiguous.
	/// </summary>
	public bool IsContiguous { get; private set; } = true;

	/// <summary>
	/// Gets all of the parts that are not contiguous with the rest of the ship.
	/// </summary>
	public IEnumerable<TPart> DiscontiguousParts
	{
		get
		{
			foreach (ContiguousPartsSet<TPart> set in _contiguitySets.Where((ContiguousPartsSet<TPart> s) => s.ContiguityNumber != OriginContiguityNumber))
			{
				foreach (TPart item in set)
				{
					yield return item;
				}
			}
		}
	}

	/// <summary>
	/// Gets the contiguity number of the sets that should remain part of the "original" ship when the ship splits.
	/// </summary>
	public int OriginContiguityNumber { get; private set; }

	/// <summary>
	/// Initializes a new CommonBaseContiguityManager.
	/// </summary>
	protected CommonBaseContiguityManager(Ship ship, CommonBasePartsManager<TPart> partsManager)
		: base(ship)
	{
		if (partsManager == null)
		{
			throw new ArgumentNullException("partsManager");
		}
		_partsManager = partsManager;
		_partsManager.PartAdded += OnPartAdded;
		_partsManager.PartRemoving += OnPartRemoving;
	}

	/// <summary>
	/// Returns the contiguity set that contains the specified part, or null if the specified part is not contained in a set.
	/// </summary>
	public ContiguousPartsSet<TPart>? GetSet(TPart part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		_setsByPart.TryGetValue(part, out ContiguousPartsSet<TPart> set);
		return set;
	}

	/// <summary>
	/// Returns all of the current sets.
	/// </summary>
	public IEnumerable<ContiguousPartsSet<TPart>> GetAllSets()
	{
		foreach (ContiguousPartsSet<TPart> contiguitySet in _contiguitySets)
		{
			yield return contiguitySet;
		}
	}

	/// <summary>
	/// Returns whether the specified part is contiguous with the rest of the ship.
	/// This will return true for any untracked parts.
	/// </summary>
	public bool IsPartContiguous(TPart part)
	{
		if (_setsByPart.TryGetValue(part, out ContiguousPartsSet<TPart> set))
		{
			return set.IsContiguous ?? true;
		}
		return true;
	}

	/// <summary>
	/// Identifies the sets of parts that are contiguous. Every group of contiguous sets on the same
	/// ship will have the same contiguity number.
	/// </summary>
	public void UpdateContiguity()
	{
		if (!_checkContiguity)
		{
			return;
		}
		_checkContiguity = false;
		ProcessPartsNeedingSets();
		IsContiguous = true;
		using TempQueue<ContiguousPartsSet<TPart>> remainingSets = TempQueue<ContiguousPartsSet<TPart>>.Alloc();
		using TempQueue<ContiguousPartsSet<TPart>> queue = TempQueue<ContiguousPartsSet<TPart>>.Alloc();
		using TempHashSet<ContiguousPartsSet<TPart>> marked = TempHashSet<ContiguousPartsSet<TPart>>.Alloc();
		foreach (ContiguousPartsSet<TPart> set in _contiguitySets)
		{
			remainingSets.Enqueue(set);
		}
		int contiguityNum = 0;
		while (remainingSets.Count > 0)
		{
			ContiguousPartsSet<TPart> initSet = remainingSets.Dequeue();
			while (initSet != null && marked.Contains(initSet))
			{
				initSet = ((remainingSets.Count > 0) ? remainingSets.Dequeue() : null);
			}
			if (initSet != null)
			{
				queue.Enqueue(initSet);
				if (contiguityNum > 0)
				{
					IsContiguous = false;
				}
			}
			while (queue.Count > 0)
			{
				ContiguousPartsSet<TPart> set2 = queue.Dequeue();
				if (!marked.Add(set2))
				{
					continue;
				}
				((IContiguousPartsSetMembers)set2).SetContiguityNumber(contiguityNum);
				foreach (ContiguousPartsSet<TPart> adjSet in set2.AdjacentSets)
				{
					ContiguousPartsSet<TPart> set3 = adjSet;
					queue.Enqueue(set3);
				}
			}
			contiguityNum++;
		}
		if (!IsContiguous)
		{
			int highestOriginPriority = 0;
			using TempDictionary<int, (int, int)> contiguitySizes = TempDictionary<int, (int, int)>.Alloc();
			foreach (ContiguousPartsSet<TPart> set4 in _contiguitySets)
			{
				contiguitySizes.TryGetValue(set4.ContiguityNumber, out var info);
				info.Item1 += set4.TotalArea;
				info.Item2 = Mathx.Max(info.Item2, set4.ContiguityOriginPriority);
				highestOriginPriority = Mathx.Max(highestOriginPriority, set4.ContiguityOriginPriority);
				contiguitySizes[set4.ContiguityNumber] = info;
			}
			int bestContiguityNum = -1;
			int bestContiguityArea = int.MinValue;
			foreach (KeyValuePair<int, (int, int)> item in contiguitySizes)
			{
				item.Deconstruct(out var key, out var value);
				(int, int) tuple = value;
				int contiguityNum2 = key;
				var (area, originPriority) = tuple;
				if (originPriority >= highestOriginPriority && (area > bestContiguityArea || (area == bestContiguityArea && contiguityNum2 < bestContiguityNum)))
				{
					bestContiguityNum = contiguityNum2;
					bestContiguityArea = area;
				}
			}
			OriginContiguityNumber = bestContiguityNum;
		}
		else
		{
			OriginContiguityNumber = 0;
		}
		for (int i = 0; i < _contiguitySets.Count; i++)
		{
			ContiguousPartsSet<TPart> set5 = _contiguitySets[i];
			((IContiguousPartsSetMembers)set5).SetIsContiguous(set5.ContiguityNumber == OriginContiguityNumber, _partsManager);
		}
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the ContiguousPartsSets.
	/// </summary>
	public IEnumerator<ContiguousPartsSet<TPart>> GetEnumerator()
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
	/// Returns all contiguous parts starting with those approximately closest to searchOrigin.
	/// </summary>
	public IEnumerable<TPart> SearchPartsFrom(IntVector2 searchOrigin, int maxSearchIterations = int.MaxValue)
	{
		TPart part = _partsManager[searchOrigin, PartRectType.Physical];
		if (part == null)
		{
			return Enumerable.Empty<TPart>();
		}
		return SearchPartsFrom(part, maxSearchIterations);
	}

	/// <summary>
	/// Returns all contiguous parts starting with those approximately closest to searchOrigin.
	/// </summary>
	public IEnumerable<TPart> SearchPartsFrom(TPart searchOrigin, int maxSearchIterations = int.MaxValue)
	{
		if (searchOrigin == null)
		{
			throw new ArgumentNullException("searchOrigin");
		}
		if (!_setsByPart.TryGetValue(searchOrigin, out ContiguousPartsSet<TPart> set))
		{
			return Enumerable.Empty<TPart>();
		}
		return SearchPartsFrom(set, maxSearchIterations);
	}

	/// <summary>
	/// Returns all contiguous parts starting with those approximately closest to searchOrigin.
	/// </summary>
	public IEnumerable<TPart> SearchPartsFrom(ContiguousPartsSet<TPart> searchOrigin, int maxSearchIterations = int.MaxValue)
	{
		foreach (ContiguousPartsSet<TPart> set in SearchSetsFrom(searchOrigin, maxSearchIterations))
		{
			foreach (TPart item in set)
			{
				yield return item;
			}
		}
	}

	/// <summary>
	/// Returns all contiguous sets starting with those approximately closest to searchOrigin.
	/// </summary>
	public IEnumerable<ContiguousPartsSet<TPart>> SearchSetsFrom(IntVector2 searchOrigin, int maxSearchIterations = int.MaxValue)
	{
		TPart part = _partsManager[searchOrigin, PartRectType.Physical];
		if (part == null)
		{
			return Enumerable.Empty<ContiguousPartsSet<TPart>>();
		}
		return SearchSetsFrom(part, maxSearchIterations);
	}

	/// <summary>
	/// Returns all contiguous sets starting with those approximately closest to searchOrigin.
	/// </summary>
	public IEnumerable<ContiguousPartsSet<TPart>> SearchSetsFrom(TPart searchOrigin, int maxSearchIterations = int.MaxValue)
	{
		if (searchOrigin == null)
		{
			throw new ArgumentNullException("searchOrigin");
		}
		if (!_setsByPart.TryGetValue(searchOrigin, out ContiguousPartsSet<TPart> set))
		{
			return Enumerable.Empty<ContiguousPartsSet<TPart>>();
		}
		return SearchSetsFrom(set, maxSearchIterations);
	}

	/// <summary>
	/// Returns all contiguous sets starting with those approximately closest to searchOrigin.
	/// </summary>
	public IEnumerable<ContiguousPartsSet<TPart>> SearchSetsFrom(ContiguousPartsSet<TPart> searchOrigin, int maxSearchIterations = int.MaxValue)
	{
		if (searchOrigin == null)
		{
			throw new ArgumentNullException("searchOrigin");
		}
		HashSet<ContiguousPartsSet<TPart>> tempSetsHash = new HashSet<ContiguousPartsSet<TPart>> { searchOrigin };
		Queue<ContiguousPartsSet<TPart>> tempSetsQueue = new Queue<ContiguousPartsSet<TPart>>();
		tempSetsQueue.Enqueue(searchOrigin);
		while (tempSetsQueue.Count > 0 && maxSearchIterations > 0)
		{
			ContiguousPartsSet<TPart> set = tempSetsQueue.Dequeue();
			yield return set;
			foreach (ContiguousPartsSet<TPart> adjSet in set.AdjacentSets)
			{
				if (!tempSetsHash.Contains(adjSet))
				{
					tempSetsHash.Add(adjSet);
					tempSetsQueue.Enqueue(adjSet);
				}
			}
			maxSearchIterations--;
		}
	}

	/// <summary>
	/// Can be called to simulate the addition of a part for contiguity checking purposes.
	/// Should be undone with a call to UndoSimulateAddPart().
	/// </summary>
	public void SimulateAddPart(TPart part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (_simulatedAddedParts == null)
		{
			_simulatedAddedParts = new Dictionary<IntVector2, TPart>();
		}
		IntRect r = part.PhysicalRect;
		for (int y = r.Top; y < r.Bottom; y++)
		{
			for (int x = r.Left; x < r.Right; x++)
			{
				_simulatedAddedParts.Add(new IntVector2(x, y), part);
			}
		}
		OnPartAdded(part);
	}

	/// <summary>
	/// Undoes a call to SimulateAddPart().
	/// </summary>
	public void UndoSimulateAddPart(TPart part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		IntRect r = part.PhysicalRect;
		for (int y = r.Top; y < r.Bottom; y++)
		{
			for (int x = r.Left; x < r.Right; x++)
			{
				IntVector2 key = new IntVector2(x, y);
				_simulatedAddedParts.Remove(key);
			}
		}
		OnPartRemoving(null, new PartRemovalArgs<TPart>(part));
	}

	/// <summary>
	/// Can be called to simulate the removal of a part for contiguity checking purposes.
	/// Should be undone with a call to UndoSimulateRemovePart().
	/// </summary>
	public void SimulateRemovePart(TPart part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (_simulatedRemovedParts == null)
		{
			_simulatedRemovedParts = new HashSet<TPart>();
		}
		_simulatedRemovedParts.Add(part);
		OnPartRemoving(null, new PartRemovalArgs<TPart>(part));
	}

	/// <summary>
	/// Undoes a call to SimulateRemovePart().
	/// </summary>
	public void UndoSimulateRemovePart(TPart part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		_simulatedRemovedParts.Remove(part);
		OnPartAdded(part);
	}

	/// <summary>
	/// Returns whether the ship will remain contiguous if the specified part is removed.
	/// </summary>
	public bool WillRemainContiguousIfRemoved(TPart part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (_TestNearby())
		{
			return true;
		}
		SimulateRemovePart(part);
		UpdateContiguity();
		bool ret = IsContiguous;
		UndoSimulateRemovePart(part);
		return ret;
		bool _TestNearby()
		{
			IntRect removedRect = part.PhysicalRect;
			IntRect wantedRect = removedRect.Inflate(1);
			IntRect validRect = removedRect.Inflate(2);
			using TempMinQueue<Part> queue = TempMinQueue<Part>.Alloc(Comparer<Part>.Create((Part part2, Part part3) =>
			{
				int num = part2.PhysicalRect.ManhattanDistanceTo(in wantedRect);
				int value = part3.PhysicalRect.ManhattanDistanceTo(in wantedRect);
				return num.CompareTo(value);
			}));
			using TempHashSet<Part> wanted = TempHashSet<Part>.Alloc();
			using TempHashSet<Part> found = TempHashSet<Part>.Alloc();
			foreach (IntVector2 item in wantedRect)
			{
				IntVector2 cell = item;
				if (!removedRect.Contains(in cell))
				{
					Part p = Ship.Parts[cell, PartRectType.Physical];
					if (p != null)
					{
						if (found.Count == 0)
						{
							found.Add(p);
							queue.Enqueue(p);
						}
						else if (!found.Contains(p))
						{
							wanted.Add(p);
						}
					}
				}
			}
			if (wanted.Count == 0)
			{
				return true;
			}
			while (queue.Count > 0)
			{
				Part p2 = queue.Dequeue();
				AdjacencyFlags allowedAdj = p2.Rules.GetAllowedContiguity(p2.Rotation, p2.FlipX);
				foreach (var item2 in p2.PhysicalRect.GetAdjacentCellsWithAdjacency(allowedAdj))
				{
					var (cell2, adj) = item2;
					if (!removedRect.Contains(in cell2) && validRect.Contains(in cell2))
					{
						Part adjPart = Ship.Parts[cell2, PartRectType.Physical];
						if (adjPart != null)
						{
							AdjacencyFlags oppositeAdj = adjPart.Rules.GetAllowedContiguity(Mathx.Wrap(adjPart.Rotation + 2, 4), adjPart.FlipX);
							if ((adj & oppositeAdj) != 0 && found.Add(adjPart))
							{
								if (wanted.Remove(adjPart) && wanted.Count == 0)
								{
									return true;
								}
								queue.Enqueue(adjPart);
							}
						}
					}
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Called when a part is added to the ship.
	/// </summary>
	protected virtual void OnPartAdded(TPart part)
	{
		_partsNeedingSets.Add(part);
		_checkContiguity = true;
	}

	/// <summary>
	/// Called when a part is about to be removed from the ship.
	/// </summary>
	protected virtual void OnPartRemoving(object? _, PartRemovalArgs<TPart> args)
	{
		if (_setsByPart.TryGetValue(args.Part, out ContiguousPartsSet<TPart> set))
		{
			foreach (TPart p in set)
			{
				_setsByPart.Remove(p);
				if (p != args.Part)
				{
					_partsNeedingSets.Add(p);
				}
			}
			foreach (ContiguousPartsSet<TPart> adjSet in set.AdjacentSets)
			{
				((IContiguousPartsSetMembers)adjSet).RemoveAdjacentSet(set);
			}
			_contiguitySets.Remove(set);
			((IContiguousPartsSetMembers)set).ClearParts();
		}
		else
		{
			_partsNeedingSets.Remove(args.Part);
		}
		_checkContiguity = true;
	}

	/// <summary>
	/// Should be called by the subclass if the parts are known to be contiguous. Prevents another contiguity check from being performed.
	/// </summary>
	protected void MarkAsContiguous()
	{
		IsContiguous = true;
		_checkContiguity = false;
	}

	/// <summary>
	/// Puts all parts needing sets into sets.
	/// </summary>
	private void ProcessPartsNeedingSets()
	{
		foreach (TPart part in _partsNeedingSets)
		{
			using TempHashSet<ContiguousPartsSet<TPart>> sets = TempHashSet<ContiguousPartsSet<TPart>>.Alloc();
			AdjacencyFlags allowedAdj = part.Rules.GetAllowedContiguity(part.Rotation, part.FlipX);
			foreach (var item in part.GetAdjacentCellsWithAdjacency(PartRectType.Physical, allowedAdj))
			{
				IntVector2 cell = item.Cell;
				AdjacencyFlags adj = item.Adjacency;
				TPart adjPart = _partsManager[cell, PartRectType.Physical];
				if (adjPart != null && _simulatedRemovedParts != null && _simulatedRemovedParts.Contains(adjPart))
				{
					adjPart = null;
				}
				if (adjPart != null || (_simulatedAddedParts != null && _simulatedAddedParts.TryGetValue(cell, out adjPart)))
				{
					AdjacencyFlags oppositeAdj = adjPart.Rules.GetAllowedContiguity(Mathx.Wrap(adjPart.Rotation + 2, 4), adjPart.FlipX);
					if ((adj & oppositeAdj) != 0 && _setsByPart.TryGetValue(adjPart, out ContiguousPartsSet<TPart> adjSet))
					{
						sets.Add(adjSet);
					}
				}
			}
			ContiguousPartsSet<TPart> bestSet = null;
			foreach (ContiguousPartsSet<TPart> adjSet2 in sets)
			{
				IntRect partPhysicalRect = part.PhysicalRect;
				if ((adjSet2.Bounds.Width < 10 || (partPhysicalRect.Left >= adjSet2.Bounds.Left && partPhysicalRect.Right <= adjSet2.Bounds.Right)) && (adjSet2.Bounds.Height < 10 || (partPhysicalRect.Top >= adjSet2.Bounds.Top && partPhysicalRect.Bottom <= adjSet2.Bounds.Bottom)) && (bestSet == null || adjSet2.Count < bestSet.Count))
				{
					bestSet = adjSet2;
				}
			}
			if (bestSet == null)
			{
				bestSet = CreateSet(0, part);
				_contiguitySets.Add(bestSet);
			}
			else
			{
				((IContiguousPartsSetMembers)bestSet).AddPart(part);
			}
			_setsByPart.Add(part, bestSet);
			foreach (ContiguousPartsSet<TPart> adjSet3 in sets)
			{
				if (adjSet3 != bestSet)
				{
					IntRect combinedBounds = IntRect.BoundRects(bestSet.Bounds, adjSet3.Bounds);
					if (combinedBounds.Width <= 10 && combinedBounds.Height <= 10)
					{
						CombineSets(bestSet, adjSet3);
						continue;
					}
					((IContiguousPartsSetMembers)adjSet3).AddAdjacentSet(bestSet);
					((IContiguousPartsSetMembers)bestSet).AddAdjacentSet(adjSet3);
				}
			}
		}
		_partsNeedingSets.Clear();
	}

	/// <summary>
	/// Combines the specified sets, keeping set1 but entirely removing set2.
	/// </summary>
	private void CombineSets(ContiguousPartsSet<TPart> set1, ContiguousPartsSet<TPart> set2)
	{
		foreach (TPart part in set2)
		{
			((IContiguousPartsSetMembers)set1).AddPart(part);
			_setsByPart[part] = set1;
		}
		((IContiguousPartsSetMembers)set2).ClearParts();
		foreach (ContiguousPartsSet<TPart> adjSet in set2.AdjacentSets)
		{
			((IContiguousPartsSetMembers)set1).AddAdjacentSet(adjSet);
			((IContiguousPartsSetMembers)adjSet).AddAdjacentSet(set1);
			((IContiguousPartsSetMembers)adjSet).RemoveAdjacentSet(set2);
		}
		_contiguitySets.Remove(set2);
		((IContiguousPartsSetMembers)set1).ResetIsContiguousToUnknown();
	}

	/// <summary>
	/// Creates a new ContiguousPartsSet object.
	/// </summary>
	protected virtual ContiguousPartsSet<TPart> CreateSet(int contiguityNum, TPart firstPart)
	{
		return new ContiguousPartsSet<TPart>(contiguityNum, firstPart);
	}
}
