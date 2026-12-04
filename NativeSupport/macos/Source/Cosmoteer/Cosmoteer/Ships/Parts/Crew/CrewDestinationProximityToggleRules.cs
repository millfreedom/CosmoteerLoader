using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Crew;

/// <summary>
/// Stores rules for CrewDestinationProximityToggle components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "CrewDestinationProximityToggle")]
[ReflectivePortableHashing(Explicit = true)]
internal class CrewDestinationProximityToggleRules : PartComponentRules
{
	[Serialize]
	[PortableHash]
	public float Distance;

	/// <summary>
	/// Creates a new component using these rules.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new CrewDestinationProximityToggle(this);
	}
}
