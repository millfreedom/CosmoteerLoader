namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// Specifies how resources should be added to or removed from a MultiResourceStorage component.
/// </summary>
internal enum MultiResourceStorageMode
{
	/// <summary>
	/// When adding: Resources will be added to the resource storages in the order listed until each in turn is full.
	/// When removing: Resources will be removed from the resource storages in the order listed until each in turn is empty.
	/// </summary>
	InOrder,
	/// <summary>
	/// When adding: Resources will be added to the resource storages in the reverse of the order listed until each in turn is full.
	/// When removing: Resources will be added to the resource storages in the reverse of the order listed until each in turn is empty.
	/// </summary>
	InReverseOrder,
	/// <summary>
	/// When adding: Resources will be added to the resource storages in the order of most remaining capacity first until all storages have the same remaining capacity, after which the resources will be distributed evenly across all storages.
	/// When removing: Resources will be removed from the resource storages in the order of most remaining capacity first until each in turn is empty.
	/// </summary>
	PrioritizeMostEmptyCapacity,
	/// <summary>
	/// When adding: Resources will be added to the resource storages in the order of least remaining capacity first until each in turn is full.
	/// When removing: Resources will be removed from the resource storages in the order of least remaining capacity first until all storages have the same remaining capacity, after which the resources will be removed evenly across all storages.
	/// </summary>
	PrioritizeLeastEmptyCapacity,
	/// <summary>
	/// When adding: Resources will be added to the resource storages in the order of most resources first until each in turn is full.
	/// When removing: Resources will be removed from the resource storages in the order of most resources first until all storages have the same amount of resources, after which the resources will be removed evenly across all storages.
	/// </summary>
	PrioritizeMostResources,
	/// <summary>
	/// When adding: Resources will be added to the resource storages in the order of least resources first until all storages have the same amount of resources, after which the resources will be distributed evenly across all storages.
	/// When removing: Resources will be removed from the resource storages in the order of least resources first until each in turn is empty.
	/// </summary>
	PrioritizeLeastResources,
	/// <summary>
	/// When adding: Resources will be added to the resource storages in as equally-sized portions as possible. Any units of resources that can't be evenly divided will be added to storages in the order listed.
	/// When removing: Resources will be removed from the resource storages in as equally-sized portions as possible. Any units of resources that can't be evenly divided will be removed from the storages in the reverse of the order listed.
	/// </summary>
	DistributeEvenly,
	/// <summary>
	/// When adding: Resources will be added to the resource storages in random order until each in turn is full.
	/// When removing: Resources will be removed from the resource storages in random order until each in turn is empty.
	/// </summary>
	DistributeRandomly,
	/// <summary>
	/// When adding: Resources will be added proportionally, weighted by each storage's remaining capacity.
	/// When removing: Resources will be removed proportionally, weighted by each storage's available resources.
	/// </summary>
	DistributeProportionallyByAvailable,
	/// <summary>
	/// When adding: Resources will be added proportionally, weighted by each storage's maximum capacity.
	/// When removing: Resources will be removed proportionally, weighted by each storage's maximum capacity.
	/// </summary>
	DistributeProportionallyByCapacity
}
