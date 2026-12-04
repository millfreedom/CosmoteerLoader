using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Parts.Construction;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Parts;

internal class RepairablePartsTracker : IRepairablePartsTracker
{
	private readonly HashSet<Part> _damagedRepairableParts = new HashSet<Part>();

	private readonly HashSet<Part> _softRepairableParts = new HashSet<Part>();

	public PartsManager PartsManager { get; }

	public Ship Ship => PartsManager.Ship;

	public IReadOnlySet<Part> DamagedRepairableParts => _damagedRepairableParts;

	public IReadOnlySet<Part> SoftRepairableParts => _softRepairableParts;

	public event Action<Part>? DamagedPartAdded;

	public event Action<Part>? DamagedPartRemoved;

	public event Action<Part>? SoftRepairablePartAdded;

	public event Action<Part>? SoftRepairablePartRemoved;

	public RepairablePartsTracker(PartsManager partsManager)
	{
		PartsManager = partsManager;
		PartRepairTracker.AddSoftRepairsChangedListener(Ship, OnPartSoftRepairsChanged);
	}

	public void RepairAllParts()
	{
		while (_damagedRepairableParts.Count > 0)
		{
			Part part = _damagedRepairableParts.First();
			PartRepairTracker.CompleteRepair(part);
		}
		while (_softRepairableParts.Count > 0)
		{
			Part part2 = _softRepairableParts.First();
			PartRepairTracker.CompleteRepair(part2);
		}
	}

	public int GetTotalCostToRepairDamagedParts()
	{
		int total = 0;
		if (_damagedRepairableParts.Count > 0)
		{
			foreach (Part part in _damagedRepairableParts)
			{
				if ((part.Flags & PartFlags.SpawnedFromDestroyed) == 0)
				{
					total += part.CreditCostToRepair;
				}
			}
		}
		return total;
	}

	/// <summary>
	/// Called by the attached <see cref="P:Cosmoteer.Ships.Parts.RepairablePartsTracker.PartsManager" /> on creation of the <see cref="T:Cosmoteer.Ships.Construction.ConstructionManager" /> for the ship.
	/// </summary>
	public void OnConstructionManagerCreated(ConstructionManager cm)
	{
		cm.PartConstructionQueued += OnPartConstructionQueued;
		cm.PartConstructionUnqueued += OnPartConstructionUnqueued;
		cm.PartRepairQueued += OnPartRepairQueued;
		cm.PartRepairUnqueued += OnPartRepairUnqueued;
	}

	/// <summary>
	/// Called by the attached <see cref="P:Cosmoteer.Ships.Parts.RepairablePartsTracker.PartsManager" /> when a part is added, before the normal event calls.
	/// </summary>
	public void OnPartAddedBeforeEvents(Part part)
	{
		TryAddRepairable(part);
		part.HealthChanged += OnPartHealthChanged;
	}

	/// <summary>
	/// Called by the attached <see cref="P:Cosmoteer.Ships.Parts.RepairablePartsTracker.PartsManager" /> when a part is removed, before the normal event calls.
	/// </summary>
	public void OnPartRemovedBeforeEvents(Part part)
	{
		part.HealthChanged -= OnPartHealthChanged;
		TryRemoveRepairable(part);
	}

	/// <summary>
	/// Called by the attached <see cref="P:Cosmoteer.Ships.Parts.RepairablePartsTracker.PartsManager" /> when a part's <see cref="F:Cosmoteer.Ships.Parts.PartFlags.SpawnedFromDestroyed" /> flag has been cleared.
	/// Re-raises the added events for the part so that listeners that ignore spawned-from-destroyed parts can pick it up.
	/// </summary>
	public void OnPartSpawnedFromDestroyedCleared(Part part)
	{
		if (_damagedRepairableParts.Contains(part))
		{
			DamagedPartAdded?.Invoke(part);
		}
		if (_softRepairableParts.Contains(part))
		{
			SoftRepairablePartAdded?.Invoke(part);
		}
	}

	private void AddSoftRepairablePart(Part part)
	{
		_softRepairableParts.Add(part);
		SoftRepairablePartAdded?.Invoke(part);
	}

	private void RemoveSoftRepairablePart(Part part)
	{
		if (_softRepairableParts.Remove(part))
		{
			SoftRepairablePartRemoved?.Invoke(part);
		}
	}

	private void TryAddRepairable(Part? part)
	{
		if (part?.Ship == Ship && !IsInConstructionManager(part))
		{
			if (part.NeedsHealthRepair && _damagedRepairableParts.Add(part))
			{
				DamagedPartAdded?.Invoke(part);
			}
			if (part.NeedsSoftRepair && _softRepairableParts.Add(part))
			{
				SoftRepairablePartAdded?.Invoke(part);
			}
		}
	}

	private void TryRemoveRepairable(Part? part)
	{
		if (part != null)
		{
			if (_damagedRepairableParts.Remove(part))
			{
				DamagedPartRemoved?.Invoke(part);
			}
			if (_softRepairableParts.Remove(part))
			{
				SoftRepairablePartRemoved?.Invoke(part);
			}
		}
	}

	private void OnPartSoftRepairsChanged(object? sender, PartRepairTracker.SoftRepairChangeEventArgs e)
	{
		if (e.NeedsSoftRepairs && !IsInConstructionManager(e.Part))
		{
			AddSoftRepairablePart(e.Part);
		}
		else
		{
			RemoveSoftRepairablePart(e.Part);
		}
	}

	/// <summary>
	/// Called when a part's health has changed.
	/// </summary>
	private void OnPartHealthChanged(Part part, int oldHealth, int newHealth, int oldSalvageDamage, int newSalvageDamage)
	{
		if (part.NeedsHealthRepair && !IsInConstructionManager(part))
		{
			if (_damagedRepairableParts.Add(part))
			{
				DamagedPartAdded?.Invoke(part);
			}
		}
		else if (_damagedRepairableParts.Remove(part))
		{
			DamagedPartRemoved?.Invoke(part);
		}
	}

	/// <summary>
	/// Called when repairs for a part have been queued in the ConstructionManager.
	/// </summary>
	private void OnPartRepairQueued(QueuedPartRepair qpr)
	{
		TryRemoveRepairable(qpr.Part);
	}

	/// <summary>
	/// Called when repairs for a part have been removed from the ConstructionManager.
	/// </summary>
	private void OnPartRepairUnqueued(QueuedPartRepair qpr)
	{
		TryAddRepairable(qpr.Part);
	}

	/// <summary>
	/// Called when construction of a part has been queued in the ConstructionManager.
	/// </summary>
	private void OnPartConstructionQueued(QueuedPartConstruction qpc)
	{
		Part part = PartsManager.GetExactPart(qpc.Part);
		TryRemoveRepairable(part);
		foreach (IntVector2 cell in qpc.Part.Rect)
		{
			part = PartsManager[cell];
			if (part != null)
			{
				TryRemoveRepairable(part);
			}
		}
	}

	/// <summary>
	/// Called when construction of a part has been removed from the ConstructionManager.
	/// </summary>
	private void OnPartConstructionUnqueued(QueuedPartConstruction qpc)
	{
		Part part = PartsManager.GetExactPart(qpc.Part);
		TryAddRepairable(part);
		foreach (IntVector2 cell in qpc.Part.Rect)
		{
			part = PartsManager[cell];
			if (part != null)
			{
				TryAddRepairable(part);
			}
		}
	}

	/// <summary>
	/// Returns whether the specified part is currently queued for either construction or deconstruction in the ConstructionManager.
	/// </summary>
	private bool IsInConstructionManager(Part part)
	{
		ConstructionManager cm = Ship.OptionalConstructionManager;
		if (cm == null)
		{
			return false;
		}
		if (!cm.IsConstructionQueued(part) && !cm.IsDeconstructionQueued(part, includeUnderlying: true))
		{
			return cm.IsRepairQueued(part);
		}
		return true;
	}
}
