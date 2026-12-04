using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// The rules for IonEnergyStorage components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "IonEnergyStorage")]
[ReflectivePortableHashing(Explicit = true)]
internal class IonEnergyStorageRules : BaseResourceStorageRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public float ReductionFactorPerBeam = 1f;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new IonEnergyStorage(this);
	}
}
