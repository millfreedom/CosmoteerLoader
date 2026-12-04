using Cosmoteer.Data;
using Cosmoteer.Resources;

namespace Cosmoteer.Ships.Resources;

internal interface ITypedResourceComponent
{
	ID<ResourceRules>? ResourceType { get; }

	ID<ResourceRules>? PreferredResourceType { get; }

	ResourceRules? ResourceTypeRules => ResourceType?.GetResourceRules();
}
