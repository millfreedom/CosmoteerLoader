using System;

namespace Cosmoteer.Ships.Networks;

internal interface IPartNetworkResourceSink : IPartNetworkResourceComponent, IPartNetworkFilterable, IPartNetworkSearchable<IPartNetworkResourceSink>
{
	/// <summary>
	/// Whether this sink supports receiving resources.
	/// </summary>
	bool IsReceivingSupported { get; }

	/// <summary>
	/// The additional quantity of resources that this sink is able to accept.
	/// </summary>
	int AvailableCapacity { get; }

	/// <summary>
	/// The maximum total quantity of resources this sink is able to store.
	/// </summary>
	int TotalCapacity { get; }

	/// <summary>
	/// The quantity of resources this sink is storing.
	/// </summary>
	int Resources { get; }

	bool IPartNetworkSearchable<IPartNetworkResourceSink>.IsValidResult => IsReceivingSupported;

	event EventHandler<EventArgs> AvailableCapacityChanged;

	event EventHandler<EventArgs> TotalCapacityChanged;

	/// <summary>
	/// Adds an <paramref name="amount" /> of resources to this sink.
	/// </summary>
	/// <param name="amount"></param>
	void AddResources(int amount);
}
