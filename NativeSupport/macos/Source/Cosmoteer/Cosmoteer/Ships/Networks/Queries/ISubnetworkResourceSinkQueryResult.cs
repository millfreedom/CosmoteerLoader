using System;
using Cosmoteer.Ships.Parts.Resources;
using Halfling.Random;

namespace Cosmoteer.Ships.Networks.Queries;

internal interface ISubnetworkResourceSinkQueryResult : IPartNetworkResourceSink, IPartNetworkResourceComponent, IPartNetworkFilterable, IPartNetworkSearchable<IPartNetworkResourceSink>
{
	bool IPartNetworkResourceSink.IsReceivingSupported => true;

	int IPartNetworkResourceSink.Resources => TotalCapacity - AvailableCapacity;

	void IPartNetworkResourceSink.AddResources(int amount)
	{
		throw new InvalidOperationException();
	}

	int PushResources(int amount, MultiResourceStorageMode mode, Rand rand);
}
