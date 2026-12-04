using System;
using Cosmoteer.Ships.Resources;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// The base interface for components that can provide resources to other components.
/// </summary>
internal interface IResourceStorage : ISimpleResourceStorage, ITypedResourceComponent, IAnticipatedResourceSource
{
	/// <summary>
	/// Gets the amount of resources currently stored, including any additional resources
	/// in the anticipated resource supplies.
	/// </summary>
	int AnticipatedResources { get; }

	/// <summary>
	/// Gets the amount of resources that are currently ready to use.
	/// </summary>
	int ResourcesReadyToUse { get; }

	/// <summary>
	/// Gets whether this storage is an "intermediate" storage that can both consume and supply resources.
	/// </summary>
	bool IsIntermediateStorage { get; }

	/// <summary>
	/// Invoked when the amount of resources stored in this component has changed.
	/// </summary>
	event EventHandler<EventArgs> ResourcesChanged;

	/// <summary>
	/// Invoked when the maximum amount of storable resources in this component has changed.
	/// </summary>
	event EventHandler<EventArgs> MaxResourcesChanged;

	/// <summary>
	/// Adds the specified IAnticipatedResourceSource as one from which more resources should be anticipated.
	/// </summary>
	void AddAnticipatedResourceSource(IAnticipatedResourceSource source);

	/// <summary>
	/// Removes the specified IAnticipatedResourceSource as one from which more resources should be anticipated.
	/// </summary>
	void RemoveAnticipatedResourceSource(IAnticipatedResourceSource source);
}
