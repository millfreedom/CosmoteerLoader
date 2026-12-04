using System;

namespace Cosmoteer.Ships.Networks;

internal interface IPartNetworkResourceSource : IPartNetworkResourceComponent, IPartNetworkFilterable, IPartNetworkSearchable<IPartNetworkResourceSource>
{
	/// <summary>
	/// Whether this source supports providing resources.
	/// </summary>
	bool IsProvidingSupported { get; }

	/// <summary>
	/// The quantity of resources available to be taken from this source.
	/// </summary>
	int AvailableResources { get; }

	int MaxResources { get; }

	bool IPartNetworkSearchable<IPartNetworkResourceSource>.IsValidResult => IsProvidingSupported;

	event EventHandler<EventArgs> AvailableResourcesChanged;

	/// <summary>
	/// Removes an <paramref name="amount" /> of resources from this source.
	/// </summary>
	void RemoveResources(int amount);
}
