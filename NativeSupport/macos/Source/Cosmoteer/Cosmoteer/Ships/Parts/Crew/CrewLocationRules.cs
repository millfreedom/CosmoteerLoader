using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Crew;

/// <summary>
/// Stores rules for a crew location part component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "CrewLocation")]
[ReflectivePortableHashing(Explicit = true)]
internal class CrewLocationRules : ChainablePartComponentRules
{
	[Serialize(Optional = true, DefaultValue = true)]
	[PortableHash]
	public bool EnforceRotation;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new CrewLocation(this);
	}
}
