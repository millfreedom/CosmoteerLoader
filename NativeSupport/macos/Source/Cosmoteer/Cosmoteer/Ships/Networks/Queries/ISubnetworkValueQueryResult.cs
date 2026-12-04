using System.Collections.Generic;
using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Networks.Queries;

internal interface ISubnetworkValueQueryResult : IPartNetworkValue, IPartComponentValue, IComponentValueProvider, IPartNetworkSearchable<IPartNetworkValue>, IPartNetworkFilterable
{
	float TotalValue { get; }

	int ValueCount { get; }

	IEnumerable<NetworkValueData> Data { get; }
}
