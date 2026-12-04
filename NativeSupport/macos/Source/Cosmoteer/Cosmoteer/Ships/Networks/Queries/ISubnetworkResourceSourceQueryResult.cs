using System;
using Cosmoteer.Ships.Parts.Resources;
using Halfling.Random;

namespace Cosmoteer.Ships.Networks.Queries;

internal interface ISubnetworkResourceSourceQueryResult : IPartNetworkResourceSource, IPartNetworkResourceComponent, IPartNetworkFilterable, IPartNetworkSearchable<IPartNetworkResourceSource>
{
	bool IPartNetworkResourceSource.IsProvidingSupported => true;

	void IPartNetworkResourceSource.RemoveResources(int amount)
	{
		throw new InvalidOperationException();
	}

	int PullResources(int amount, MultiResourceStorageMode mode, Rand rand);
}
