using System;
using System.Collections.Generic;

namespace Cosmoteer.Ships.Parts;

internal interface IRepairablePartsTracker
{
	/// <summary>
	/// Gets all the parts that are currently not at full operational and structural health.
	/// This does not include parts that have been completely destroyed.
	/// </summary>
	IReadOnlySet<Part> DamagedRepairableParts { get; }

	/// <summary>
	/// Gets all the parts that currently have soft-repairs, whether damaged or not.
	/// </summary>
	IReadOnlySet<Part> SoftRepairableParts { get; }

	/// <summary>
	/// The <see cref="P:Cosmoteer.Ships.Parts.IRepairablePartsTracker.PartsManager" /> that the tracker is attached to.
	/// </summary>
	PartsManager PartsManager { get; }

	/// <summary>
	/// The <see cref="P:Cosmoteer.Ships.Parts.IRepairablePartsTracker.Ship" /> that the tracker is attached to.
	/// </summary>
	Ship Ship { get; }

	/// <summary>
	/// Invoked when a physical part goes from 100% health to damaged or an already-damaged part is added to the ship.
	/// </summary>
	event Action<Part>? DamagedPartAdded;

	/// <summary>
	/// Invoked when a physical part goes from damaged to 100% health or a damaged part is removed from the ship.
	/// </summary>
	event Action<Part>? DamagedPartRemoved;

	/// <summary>
	/// Invoked when a physical part gains a soft-repair when it previously had none, or when a part with an existing soft-repair is added to the ship.
	/// </summary>
	event Action<Part>? SoftRepairablePartAdded;

	/// <summary>
	/// Invoked when a physical part loses all of its soft-repairs, or when a part with existing soft-repairs is removed from the ship.
	/// </summary>
	event Action<Part>? SoftRepairablePartRemoved;

	/// <summary>
	/// Repairs all existing parts to their maximum operational and structural healths, and completes all existing soft-repairs.
	/// </summary>
	void RepairAllParts();

	/// <summary>
	/// Returns the total cost to repair all damaged parts. This does *not* include parts that have been entirely destroyed.
	/// </summary>
	int GetTotalCostToRepairDamagedParts();
}
