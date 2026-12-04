using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Statuses;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "Constant")]
internal class ConstantValueModulatorRules : ValueModulatorRules
{
	[Serialize]
	[PortableHash]
	public float Value;

	[Serialize]
	[PortableHash]
	public override Range<float> AffectedValueRange { get; set; }

	protected override float GetModifierValue(in ValueModulationData data)
	{
		return Value;
	}
}
