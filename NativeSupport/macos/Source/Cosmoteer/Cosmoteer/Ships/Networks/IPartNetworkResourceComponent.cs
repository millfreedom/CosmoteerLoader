using Cosmoteer.Data;
using Cosmoteer.Resources;

namespace Cosmoteer.Ships.Networks;

internal interface IPartNetworkResourceComponent : IPartNetworkFilterable
{
	ID<ResourceRules> ResourceType { get; }
}
