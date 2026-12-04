using System;
using System.Collections;
using System.Collections.Generic;
using Halfling;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Contains a collection of parts known to be contiguous via their structure.
/// </summary>
internal class ContiguousPartsSet<TPart> : IEnumerable<TPart>, IEnumerable, CommonBaseContiguityManager<TPart>.IContiguousPartsSetMembers where TPart : CommonBasePart
{
	private readonly List<TPart> _parts = new List<TPart>();

	private readonly HashSet<ContiguousPartsSet<TPart>> _adjacent = new HashSet<ContiguousPartsSet<TPart>>();

	private bool? _isContiguous;

	/// <summary>
	/// Gets the number of parts in this set.
	/// </summary>
	public int Count => _parts.Count;

	/// <summary>
	/// Gets the part at the specified index in this set.
	/// </summary>
	public TPart this[int index] => _parts[index];

	/// <summary>
	/// Gets the ContiguousPartsSets that are adjacent to this set.
	/// </summary>
	public IEnumerable<ContiguousPartsSet<TPart>> AdjacentSets
	{
		get
		{
			foreach (ContiguousPartsSet<TPart> item in _adjacent)
			{
				yield return item;
			}
		}
	}

	/// <summary>
	/// Gets the integer that identifies a set as being contiguous with another set.
	/// If two sets have the same ContiguityNumber, then they are contiguous.
	/// </summary>
	public int ContiguityNumber { get; private set; }

	/// <summary>
	/// Gets whether this set is contiguous with the rest of the ship, or null if that is not known yet.
	/// </summary>
	public bool? IsContiguous => _isContiguous;

	/// <summary>
	/// Gets the contiguity origin priority of the highest-priority part in this set.
	/// </summary>
	public int ContiguityOriginPriority { get; private set; }

	/// <summary>
	/// Gets the total area occupied by parts in this set.
	/// </summary>
	public int TotalArea { get; private set; }

	/// <summary>
	/// Gets the boundaries of this set.
	/// </summary>
	public IntRect Bounds { get; private set; }

	/// <summary>
	/// Creates a new ContiguousPartsSet.
	/// </summary>
	public ContiguousPartsSet(int contiguityNum, TPart firstPart)
	{
		ContiguityNumber = contiguityNum;
		Bounds = firstPart.PhysicalRect;
		((CommonBaseContiguityManager<TPart>.IContiguousPartsSetMembers)this).AddPart(firstPart);
	}

	/// <summary>
	/// Returns an enumerator that iterates through all the parts in this set.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all the parts in this set.
	/// </summary>
	public IEnumerator<TPart> GetEnumerator()
	{
		return _parts.GetEnumerator();
	}

	/// <summary>
	/// Adds the specified part to this set.
	/// </summary>
	void CommonBaseContiguityManager<TPart>.IContiguousPartsSetMembers.AddPart(TPart part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		_parts.Add(part);
		Bounds = IntRect.BoundRects(Bounds, part.PhysicalRect);
		ContiguityOriginPriority = Mathx.Max(ContiguityOriginPriority, part.Rules.ContiguityOriginPriority);
		IntVector2 physicalSize = part.PhysicalSize;
		TotalArea += physicalSize.X * physicalSize.Y;
	}

	/// <summary>
	/// Removes all parts from this set.
	/// </summary>
	void CommonBaseContiguityManager<TPart>.IContiguousPartsSetMembers.ClearParts()
	{
		_parts.Clear();
		ContiguityOriginPriority = 0;
		TotalArea = 0;
	}

	/// <summary>
	/// Adds the specified set to the collection of sets adjacent to this set.
	/// </summary>
	void CommonBaseContiguityManager<TPart>.IContiguousPartsSetMembers.AddAdjacentSet(ContiguousPartsSet<TPart> set)
	{
		if (set == null)
		{
			throw new ArgumentNullException("set");
		}
		_adjacent.Add(set);
	}

	/// <summary>
	/// Removes the specified set from the collection of sets adjacent to this set.
	/// </summary>
	void CommonBaseContiguityManager<TPart>.IContiguousPartsSetMembers.RemoveAdjacentSet(ContiguousPartsSet<TPart> set)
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
	void CommonBaseContiguityManager<TPart>.IContiguousPartsSetMembers.SetContiguityNumber(int num)
	{
		ContiguityNumber = num;
	}

	/// <summary>
	/// Sets whether this set is contiguous.
	/// </summary>
	void CommonBaseContiguityManager<TPart>.IContiguousPartsSetMembers.SetIsContiguous(bool contiguous, CommonBasePartsManager<TPart> partsManager)
	{
		if (contiguous != _isContiguous)
		{
			_isContiguous = contiguous;
			OnContiguousChanged(partsManager);
		}
	}

	/// <summary>
	/// Resets the contiguity state of this set to unknown.
	/// </summary>
	void CommonBaseContiguityManager<TPart>.IContiguousPartsSetMembers.ResetIsContiguousToUnknown()
	{
		_isContiguous = null;
	}

	/// <summary>
	/// Called when the contiguous status of this set has changed.
	/// </summary>
	protected virtual void OnContiguousChanged(CommonBasePartsManager<TPart> partsManager)
	{
	}
}
