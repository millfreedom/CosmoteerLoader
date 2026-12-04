using System.Collections.Generic;
using Cosmoteer.Data;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a part mode trigger component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ModeTrigger")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartModeTriggerRules : OperationalPartComponentRules
{
	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> Mode;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<int>? TriggerInModes;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartModeTrigger(this);
	}
}
