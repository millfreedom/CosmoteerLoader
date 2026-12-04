using System;
using System.Collections;
using System.Collections.Generic;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Crew.Pathing;

/// <summary>
/// Contains a collection of sub-parts known to be contiguous via their crew paths.
/// </summary>
internal class ContiguousPathSet : IEnumerable<(Part, IntRect)>, IEnumerable, PathContiguityManager.IContiguousPathSetMembers
{
	private readonly List<(Part, IntRect)> _subParts = new List<(Part, IntRect)>();

	private readonly List<ContiguousPathSet> _adjacent = new List<ContiguousPathSet>();

	private readonly List<ShipCrew> _crewPresent = new List<ShipCrew>();

	/// <summary>
	/// Gets the number of sub-parts in this set.
	/// </summary>
	public int Count => _subParts.Count;

	/// <summary>
	/// Gets the ContiguousPartsSets that are adjacent to this set.
	/// </summary>
	public IReadOnlyList<ContiguousPathSet> AdjacentSets => _adjacent;

	/// <summary>
	/// Gets the integer that identifies a set as being contiguous with another set.
	/// If two sets have the same ContiguityNumber, then they are contiguous.
	/// </summary>
	public int ContiguityNumber { get; private set; }

	/// <summary>
	/// Gets the boundaries of this set.
	/// </summary>
	public IntRect Bounds { get; private set; }

	/// <summary>
	/// Gets a collection containing all of the crew currently present in parts in this set.
	/// </summary>
	public IReadOnlyList<ShipCrew> CrewPresent => _crewPresent;

	/// <summary>
	/// Initializes a new ContiguousPathSet.
	/// </summary>
	public ContiguousPathSet(int contiguityNum, Part firstPart, IntRect firstPartSubRect)
	{
		ContiguityNumber = contiguityNum;
		Bounds = firstPartSubRect;
		((PathContiguityManager.IContiguousPathSetMembers)this).AddSubPart(firstPart, firstPartSubRect);
	}

	/// <summary>
	/// Returns an enumerator that iterates through all the sub-parts in this set.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all the sub-parts in this set.
	/// </summary>
	public IEnumerator<(Part, IntRect)> GetEnumerator()
	{
		return _subParts.GetEnumerator();
	}

	/// <summary>
	/// Adds the specified sub-part to this set.
	/// </summary>
	void PathContiguityManager.IContiguousPathSetMembers.AddSubPart(Part part, IntRect subRect)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		_subParts.Add((part, subRect));
		Bounds = IntRect.BoundRects(Bounds, in subRect);
		if (part.CrewPresent != null)
		{
			for (int i = 0; i < part.CrewPresent.Count; i++)
			{
				ShipCrew c = part.CrewPresent[i];
				if (subRect.Contains(c.CurrentCell))
				{
					_crewPresent.Add(c);
				}
			}
		}
		part.CrewEntered += OnCrewEntered;
		part.CrewLeft += OnCrewLeft;
	}

	/// <summary>
	/// Removes all sub-parts from this set.
	/// </summary>
	void PathContiguityManager.IContiguousPathSetMembers.ClearSubParts()
	{
		using (IEnumerator<(Part, IntRect)> enumerator = GetEnumerator())
		{
			while (enumerator.MoveNext())
			{
				Part part = enumerator.Current.Item1;
				part.CrewEntered -= OnCrewEntered;
				part.CrewLeft -= OnCrewLeft;
			}
		}
		_crewPresent.Clear();
		_subParts.Clear();
	}

	/// <summary>
	/// Adds the specified set to the collection of sets adjacent to this set.
	/// </summary>
	bool PathContiguityManager.IContiguousPathSetMembers.AddAdjacentSet(ContiguousPathSet set)
	{
		if (set == null)
		{
			throw new ArgumentNullException("set");
		}
		if (!_adjacent.Contains(set))
		{
			_adjacent.Add(set);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes the specified set from the collection of sets adjacent to this set.
	/// </summary>
	void PathContiguityManager.IContiguousPathSetMembers.RemoveAdjacentSet(ContiguousPathSet set)
	{
		if (set == null)
		{
			throw new ArgumentNullException("set");
		}
		_adjacent.Remove(set);
	}

	/// <summary>
	/// Sets the contiguity number of this set.
	/// </summary>
	void PathContiguityManager.IContiguousPathSetMembers.SetContiguityNumber(int num)
	{
		ContiguityNumber = num;
	}

	/// <summary>
	/// Called when a crew has entered a part in this set.
	/// </summary>
	private void OnCrewEntered(ShipCrew c)
	{
		IReadOnlyList<(ContiguousPathSet, IntRect)> contPathSets = c.CurrentPart.ContiguousPathSets;
		for (int i = 0; i < contPathSets.Count; i++)
		{
			var (set, subRect) = contPathSets[i];
			if (set == this && subRect.Contains(c.CurrentCell))
			{
				_crewPresent.Add(c);
				break;
			}
		}
	}

	/// <summary>
	/// Called when a crew has left a part in this set.
	/// </summary>
	private void OnCrewLeft(ShipCrew c)
	{
		_crewPresent.Remove(c);
	}
}
