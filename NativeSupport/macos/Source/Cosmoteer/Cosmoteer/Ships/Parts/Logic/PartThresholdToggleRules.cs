using Cosmoteer.Data;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a PartThresholdToggle component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ThresholdToggle")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartThresholdToggleRules : PartComponentRules
{
	[Serialize(AlternateAliases = new string[] { "AmountFrom" })]
	[PortableHash]
	public ID<PartComponentRules> ValueFrom;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat MinAmount = float.NegativeInfinity;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat MaxAmount = float.PositiveInfinity;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Invert;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartThresholdToggle(this);
	}
}
