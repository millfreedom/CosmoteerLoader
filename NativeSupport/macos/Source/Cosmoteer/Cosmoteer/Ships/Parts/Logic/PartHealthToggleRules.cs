using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a part health toggle component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "HealthToggle")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartHealthToggleRules : PartComponentRules
{
	[Serialize]
	[PortableHash]
	public float MinHealthFraction;

	[Serialize]
	[PortableHash]
	public float MaxHealthFraction;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartHealthToggle(this);
	}
}
