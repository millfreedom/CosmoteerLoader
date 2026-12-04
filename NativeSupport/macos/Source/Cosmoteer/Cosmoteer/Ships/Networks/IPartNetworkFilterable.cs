using System.Collections.Generic;
using Cosmoteer.Data;

namespace Cosmoteer.Ships.Networks;

internal interface IPartNetworkFilterable
{
	IEnumerable<ID<PartNetworkCategory>>? Categories { get; }
}
