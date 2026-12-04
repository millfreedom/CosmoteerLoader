using Cosmoteer.Data;
using Cosmoteer.Resources;

namespace Cosmoteer.Ships.Networks.Queries;

internal readonly record struct PartNetworkResourceQuery(ID<ResourceRules> ResourceType, PartNetworkFilter Filter);
