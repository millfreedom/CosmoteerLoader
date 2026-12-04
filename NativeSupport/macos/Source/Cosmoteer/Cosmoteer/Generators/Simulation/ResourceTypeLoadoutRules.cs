using Cosmoteer.Data;
using Cosmoteer.Resources;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Simulation;

/// <summary>
/// Stores rules controlling how a spawned ship's resource loadout will be determined for a particular type of resource.
/// </summary>
internal class ResourceTypeLoadoutRules
{
	[Serialize]
	[PortableHash]
	public ID<ResourceRules> ResourceType;

	[Serialize(Optional = true)]
	[PortableHash]
	public float RandomWeight = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<int> Quantity = int.MaxValue;
}
