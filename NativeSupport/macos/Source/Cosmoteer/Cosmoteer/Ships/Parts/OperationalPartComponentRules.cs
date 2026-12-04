using Cosmoteer.Data;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Stores rules for an operational part component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class OperationalPartComponentRules : PartComponentRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? OperationalToggle;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool InvertOperationalToggle;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool DisableWhenDeconstructing;
}
