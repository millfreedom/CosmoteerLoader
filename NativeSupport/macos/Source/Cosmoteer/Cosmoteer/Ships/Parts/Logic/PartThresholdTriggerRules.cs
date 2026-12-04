using Cosmoteer.Data;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a PartThresholdTrigger component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ThresholdTrigger")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartThresholdTriggerRules : PartComponentRules
{
	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> AmountFrom;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MinAmount = float.MinValue;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MaxAmount = float.MaxValue;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Invert;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartThresholdTrigger(this);
	}
}
