using System;
using System.Collections.Generic;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Statuses.Subhandlers;

/// <summary>
/// Stores the status creation and modification actions taken to apply status diffusion values.
/// </summary>
internal class StatusDiffusionArgs : EventArgs
{
	public readonly record struct ModifiedStatus(StatusList<IntVector2> statusList, Status<IntVector2> Status, float OldValue);

	/// <param name="ListCreated">Whether the containing <see cref="P:Cosmoteer.Ships.Statuses.Subhandlers.StatusDiffusionArgs.CreatedStatus.StatusList" /> was created by the diffusion operation.</param>
	public readonly record struct CreatedStatus(StatusList<IntVector2> StatusList, Status<IntVector2> Status, bool ListCreated);

	/// <summary>
	/// Data for existing statuses that had their values modified.
	/// </summary>
	public readonly IReadOnlyList<ModifiedStatus> ModifiedValues;

	/// <summary>
	/// Data for newly created statuses.
	/// </summary>
	public readonly IReadOnlyList<CreatedStatus> CreatedStatuses;

	public StatusDiffusionArgs(IReadOnlyList<ModifiedStatus> modifiedValues, IReadOnlyList<CreatedStatus> createdStatuses)
	{
		ModifiedValues = modifiedValues;
		CreatedStatuses = createdStatuses;
	}
}
