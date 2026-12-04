using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a part damage trigger component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DamageTrigger")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartDamageTriggerRules : OperationalPartComponentRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableInt MinDamage = -2.1474836E+09f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableInt MaxDamage = 2.1474836E+09f;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartDamageTrigger(this);
	}
}
