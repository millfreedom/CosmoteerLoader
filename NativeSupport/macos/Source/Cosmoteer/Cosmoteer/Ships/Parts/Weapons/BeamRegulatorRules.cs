using Cosmoteer.Data;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// Stores rules for beam regular components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "BeamRegulator")]
[ReflectivePortableHashing(Explicit = true)]
internal class BeamRegulatorRules : PartComponentRules
{
	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> Emitter;

	[Serialize]
	[PortableHash]
	public Range<ModifiableFloat> BeamLengthRange;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool RelativeToInitHitLength;

	[Serialize]
	[PortableHash]
	public Range<ModifiableFloat> OutputValueRange;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? AutoClearTargetOf;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new BeamRegulator(this);
	}
}
