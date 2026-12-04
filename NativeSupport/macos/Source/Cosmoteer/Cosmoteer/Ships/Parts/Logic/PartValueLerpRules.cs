using Cosmoteer.Data;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a value lerp part component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ValueLerp")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartValueLerpRules : PartComponentRules
{
	[Serialize]
	public ID<PartComponentRules> InputValue;

	[Serialize(Optional = true)]
	public Range<ModifiableFloat> InputRange = new Range<ModifiableFloat>(0f, 1f);

	[Serialize(Optional = true)]
	public Range<ModifiableFloat> OutputRange = new Range<ModifiableFloat>(0f, 1f);

	[Serialize(Optional = true)]
	public bool ClampInput = true;

	[Serialize(Optional = true)]
	public bool ClampOutput = true;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartValueLerp(this);
	}
}
