using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a part multi trigger component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "MultiTrigger")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartMultiTriggerRules : OperationalPartComponentRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public ComponentTriggerReferenceRules[]? Triggers;

	[Serialize(Optional = true)]
	[PortableHash]
	public BuffMultiProxyRules? ViaBuffs;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartMultiTrigger(this);
	}
}
