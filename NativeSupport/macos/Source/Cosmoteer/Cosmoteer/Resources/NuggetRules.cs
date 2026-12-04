using System.Collections.Generic;
using Cosmoteer.Data;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Resources;

/// <summary>
/// Stores global resource nugget rules.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class NuggetRules
{
	[Serialize]
	[PortableHash]
	public float LinearDamping;

	[Serialize]
	[PortableHash]
	public float AngularDamping;

	[Serialize]
	[PortableHash]
	public Range<float> DropLinearVelocity;

	[Serialize]
	[PortableHash]
	public Range<Angle> DropAngularVelocity;

	[Serialize]
	[PortableHash]
	public float SelectionRadius;

	[Serialize]
	[PortableHash]
	public Dictionary<ID<ResourceRarity>, ResourceRarityRules> Rarities;
}
