using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Roles;

/// <summary>
/// A key that allows lookup of a specific player-customizable job priority.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal readonly record struct PriorityKey(ID<PartRules> PartID, ID<PartComponentRules> ComponentID)
{
	[Serialize]
	[PortableHash]
	public readonly ID<PartRules> PartID = PartID;

	[Serialize]
	[PortableHash]
	public readonly ID<PartComponentRules> ComponentID = ComponentID;

	[CompilerGenerated]
	public void Deconstruct(out ID<PartRules> PartID, out ID<PartComponentRules> ComponentID)
	{
		PartID = this.PartID;
		ComponentID = this.ComponentID;
	}
}
